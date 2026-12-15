package race

import (
	"context"
	"crypto/rand"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"errors"
	"io"
	"log"
	"net/http"
	"strconv"
	"strings"
	"time"
	"unicode"
	"unicode/utf8"

	"github.com/google/uuid"
	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
)

type API struct {
	DB  *pgxpool.Pool
	Now func() time.Time
}

type problem struct {
	status  int
	message string
}

func (p problem) Error() string    { return p.message }
func invalid(message string) error { return problem{400, message} }

type endpoint func(*http.Request) (any, error)

func handle(fn endpoint) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		ctx, cancel := context.WithTimeout(r.Context(), 8*time.Second)
		defer cancel()
		r.Body = http.MaxBytesReader(w, r.Body, 32*1024)
		w.Header().Set("Cache-Control", "no-store")
		body, err := fn(r.WithContext(ctx))
		if m, ok := body.(download); ok && err == nil {
			w.Header().Set("Content-Type", "application/json")
			w.Header().Set("X-Map-Hash", m.hash)
			w.Header().Set("X-Week", m.week)
			w.Header().Set("X-Ends-At", m.end.UTC().Format(time.RFC3339))
			w.Write(m.payload)
			return
		}
		w.Header().Set("Content-Type", "application/json")
		if err != nil {
			var p problem
			if !errors.As(err, &p) {
				log.Printf("%s: %v", r.Pattern, err)
				p = problem{503, "Weekly service unavailable. Offline runs still work."}
			}
			w.WriteHeader(p.status)
			body = map[string]string{"error": p.message}
		}
		json.NewEncoder(w).Encode(body)
	}
}

func (a API) Handler() http.Handler {
	mux := http.NewServeMux()
	mux.HandleFunc("GET /healthz", handle(func(r *http.Request) (any, error) {
		return map[string]bool{"ok": true}, a.DB.Ping(r.Context())
	}))
	mux.HandleFunc("POST /v1/guests", handle(a.guest))
	mux.HandleFunc("PATCH /v1/me", handle(a.rename))
	mux.HandleFunc("GET /v1/weekly", handle(a.weekly))
	mux.HandleFunc("POST /v1/attempts", handle(a.start))
	mux.HandleFunc("POST /v1/attempts/{id}/finish", handle(a.finish))
	mux.HandleFunc("GET /v1/leaderboard", handle(a.leaderboard))
	return mux
}

func decode(r *http.Request, dst any) error {
	d := json.NewDecoder(r.Body)
	d.DisallowUnknownFields()
	if d.Decode(dst) != nil || d.Decode(new(any)) != io.EOF {
		return invalid("Expected one valid JSON request.")
	}
	return nil
}

func (a API) player(r *http.Request) (string, error) {
	token, ok := strings.CutPrefix(r.Header.Get("Authorization"), "Bearer ")
	denied := problem{401, "Invalid guest credentials."}
	if !ok || len(token) != 43 {
		return "", denied
	}
	hash := sha256.Sum256([]byte(token))
	var id string
	err := a.DB.QueryRow(r.Context(), "SELECT id::text FROM guests WHERE token_hash=$1", hash[:]).Scan(&id)
	if errors.Is(err, pgx.ErrNoRows) {
		return "", denied
	}
	return id, err
}

func displayName(r *http.Request) (string, error) {
	var req struct{ Name string }
	if err := decode(r, &req); err != nil {
		return "", err
	}
	name := strings.TrimSpace(req.Name)
	if name == "" || utf8.RuneCountInString(name) > 24 ||
		strings.IndexFunc(name, func(c rune) bool { return !unicode.IsPrint(c) || c == '<' || c == '>' }) >= 0 {
		return "", invalid("Choose 1–24 visible characters without angle brackets.")
	}
	return name, nil
}

func (a API) guest(r *http.Request) (any, error) {
	name, err := displayName(r)
	if err != nil {
		return nil, err
	}
	secret := make([]byte, 32)
	rand.Read(secret)
	token := base64.RawURLEncoding.EncodeToString(secret)
	hash := sha256.Sum256([]byte(token))
	id := uuid.NewString()
	_, err = a.DB.Exec(r.Context(), "INSERT INTO guests(id,display_name,token_hash) VALUES($1,$2,$3)", id, name, hash[:])
	return map[string]string{"id": id, "name": name, "token": token}, err
}
func (a API) rename(r *http.Request) (any, error) {
	id, err := a.player(r)
	if err != nil {
		return nil, err
	}
	name, err := displayName(r)
	if err != nil {
		return nil, err
	}
	_, err = a.DB.Exec(r.Context(), "UPDATE guests SET display_name=$2 WHERE id=$1", id, name)
	return map[string]string{"id": id, "name": name}, err
}

type download struct {
	hash, week string
	payload    []byte
	end        time.Time
}

var unavailable = problem{404, "No challenge published for this week. Try an offline run."}

func (a API) weekly(r *http.Request) (any, error) {
	now := a.Now().UTC()
	m := download{week: Monday(now).Format(time.DateOnly)}
	err := a.DB.QueryRow(r.Context(), `SELECT payload,map_hash,ends_at FROM challenges
        WHERE starts_at <= $1 AND ends_at > $1`, now).Scan(&m.payload, &m.hash, &m.end)
	if errors.Is(err, pgx.ErrNoRows) {
		return nil, unavailable
	}
	return m, err
}

func (a API) start(r *http.Request) (any, error) {
	id, err := a.player(r)
	if err != nil {
		return nil, err
	}
	var req struct{ Week, Hash, RulesVersion string }
	if err = decode(r, &req); err != nil {
		return nil, err
	}
	now := a.Now().UTC().Truncate(time.Microsecond)
	week := Monday(now)
	mismatch := problem{409, "Challenge changed. Reload the weekly map or update the game."}
	if req.Week != week.Format(time.DateOnly) || req.RulesVersion != Rules {
		return nil, mismatch
	}
	attempt := uuid.NewString()
	var expires time.Time
	err = a.DB.QueryRow(r.Context(), `INSERT INTO attempts
        (id,player,week,map_hash,rules_version,started_at,expires_at)
        SELECT $1,$2,week,map_hash,rules_version,$3,LEAST(ends_at,$4)
        FROM challenges WHERE week=$5 AND map_hash=$6 AND rules_version=$7
        AND schema_version=$8 AND content_version=$9
        RETURNING expires_at`, attempt, id, now, now.Add(Lifetime), week, req.Hash, req.RulesVersion, Schema, Content).Scan(&expires)
	if errors.Is(err, pgx.ErrNoRows) {
		return nil, mismatch
	}
	return map[string]string{"id": attempt, "expiresAt": expires.UTC().Format(time.RFC3339Nano)}, err
}

type receipt struct {
	Accepted bool  `json:"accepted"`
	Best     int64 `json:"bestMs"`
	Rank     int64 `json:"rank"`
}

func (a API) finish(r *http.Request) (any, error) {
	id, err := a.player(r)
	if err != nil {
		return nil, err
	}
	attempt, err := uuid.Parse(r.PathValue("id"))
	if err != nil {
		return nil, invalid("Invalid attempt ID.")
	}
	var f Finish
	if err = decode(r, &f); err != nil {
		return nil, err
	}
	proof, err := json.Marshal(f)
	if err != nil {
		return nil, err
	}
	ctx := r.Context()
	var result receipt
	err = pgx.BeginFunc(ctx, a.DB, func(tx pgx.Tx) error {
		var raw, ack []byte
		var started, expires, week time.Time
		var same bool
		err := tx.QueryRow(ctx, `SELECT c.payload,a.started_at,a.expires_at,a.week,a.receipt,
            COALESCE(a.proof=$3::jsonb,false)
            FROM attempts a JOIN challenges c USING(week,map_hash,rules_version)
            WHERE a.id=$1 AND a.player=$2 FOR UPDATE OF a`, attempt, id, proof).
			Scan(&raw, &started, &expires, &week, &ack, &same)
		if errors.Is(err, pgx.ErrNoRows) {
			return problem{404, "Attempt not found."}
		}
		if err != nil {
			return err
		}
		if ack != nil {
			// Returning an old receipt never changes a score, even after cutoff.
			if !same {
				return problem{409, "This attempt has already finished."}
			}
			return json.Unmarshal(ack, &result)
		}
		now := a.Now().UTC()
		if !now.Before(expires) {
			return problem{410, "Attempt expired. Start another run."}
		}
		var m Map
		if err = json.Unmarshal(raw, &m); err != nil {
			return err
		}
		if err = m.Validate(); err != nil {
			return err
		}
		if err = m.Verify(f, now.Sub(started)); err != nil {
			return problem{422, err.Error()}
		}

		// ON CONFLICT acquires the player's best row before reading their
		// final rank, including when a slower concurrent run loses.
		_, err = tx.Exec(ctx, `INSERT INTO bests(week,player,elapsed_ms,attempt) VALUES($1,$2,$3,$4)
            ON CONFLICT(week,player) DO UPDATE SET elapsed_ms=EXCLUDED.elapsed_ms,attempt=EXCLUDED.attempt
            WHERE bests.elapsed_ms>EXCLUDED.elapsed_ms`, week, id, f.Elapsed, attempt)
		if err != nil {
			return err
		}
		result.Accepted = true
		err = tx.QueryRow(ctx, `SELECT elapsed_ms,1+(SELECT count(*) FROM bests b
            WHERE b.week=p.week AND b.elapsed_ms<p.elapsed_ms)
            FROM bests p WHERE p.week=$1 AND p.player=$2`, week, id).Scan(&result.Best, &result.Rank)
		if err != nil {
			return err
		}
		_, err = tx.Exec(ctx, "UPDATE attempts SET elapsed_ms=$2,proof=$3,receipt=$4 WHERE id=$1",
			attempt, f.Elapsed, proof, result)
		return err
	})
	return result, err
}

func (a API) leaderboard(r *http.Request) (any, error) {
	var id any
	if r.Header.Get("Authorization") != "" {
		player, err := a.player(r)
		if err != nil {
			return nil, err
		}
		id = player
	}
	q := r.URL.Query()
	week := Monday(a.Now())
	if param := q.Get("week"); param != "" {
		parsed, err := time.Parse(time.DateOnly, param)
		if err != nil || parsed.Weekday() != time.Monday || parsed.After(week) {
			return nil, invalid("Expected a current or past Monday (YYYY-MM-DD).")
		}
		week = parsed
	}
	offset, limit := 0, 20
	var err error
	if q.Has("offset") {
		offset, err = strconv.Atoi(q.Get("offset"))
	}
	if err != nil || offset < 0 {
		return nil, invalid("Invalid offset.")
	}
	if q.Has("limit") {
		limit, err = strconv.Atoi(q.Get("limit"))
	}
	if err != nil || limit < 1 || limit > 100 {
		return nil, invalid("Choose a limit from 1 to 100.")
	}
	// A single snapshot keeps the page, player's rank and total consistent.
	var board json.RawMessage
	err = a.DB.QueryRow(r.Context(), `WITH standings AS (
            SELECT b.player AS id, g.display_name AS name, b.elapsed_ms AS "bestMs",
                rank() OVER (ORDER BY b.elapsed_ms) AS rank
            FROM bests b JOIN guests g ON g.id=b.player WHERE b.week=$1
        ), page AS (SELECT * FROM standings ORDER BY "bestMs",id LIMIT $2 OFFSET $3)
        SELECT jsonb_strip_nulls(jsonb_build_object(
            'provisional', true,
            'entries', COALESCE((SELECT jsonb_agg(page ORDER BY "bestMs",id) FROM page),'[]'::jsonb),
            'personal',(SELECT to_jsonb(s) FROM standings s WHERE id=$4),
            'total',(SELECT count(*) FROM standings)))
        FROM challenges WHERE week=$1`, week, limit, offset, id).Scan(&board)
	if errors.Is(err, pgx.ErrNoRows) {
		return nil, unavailable
	}
	return board, err
}

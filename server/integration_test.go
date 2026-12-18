package race_test

import (
	"bytes"
	"context"
	"crypto/sha256"
	"encoding/json"
	"fmt"
	"io"
	"net/http"
	"net/http/httptest"
	"os"
	"path/filepath"
	"reflect"
	"strconv"
	"strings"
	"sync"
	"sync/atomic"
	"testing"
	"time"

	"github.com/google/uuid"
	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
	"starfall/race"
	"starfall/race/internal/weekly"
)

// Each test owns a disposable schema and never changes the caller's tables.
func isolated(t *testing.T) *pgxpool.Config {
	t.Helper()
	dsn := os.Getenv("TEST_DATABASE_URL")
	if dsn == "" {
		t.Skip("set TEST_DATABASE_URL to exercise PostgreSQL and HTTP")
	}
	ctx := context.Background()
	cfg, err := pgxpool.ParseConfig(dsn)
	if err != nil {
		t.Fatal(err)
	}
	admin, err := pgx.Connect(ctx, dsn)
	if err != nil {
		t.Fatal(err)
	}
	schema := "test_" + strings.ReplaceAll(uuid.NewString(), "-", "")
	if _, err := admin.Exec(ctx, "CREATE SCHEMA "+schema); err != nil {
		t.Fatal(err)
	}
	t.Cleanup(func() {
		if _, err := admin.Exec(ctx, "DROP SCHEMA "+schema+" CASCADE"); err != nil {
			t.Error(err)
		}
		admin.Close(ctx)
	})
	cfg.ConnConfig.RuntimeParams["search_path"] = schema
	return cfg
}

type fixture struct {
	api   *httptest.Server
	db    *pgxpool.Pool
	cfg   *pgxpool.Config
	clock atomic.Int64
	t     *testing.T
}

func (f *fixture) run() {
	ctx := context.Background()
	db, err := pgxpool.NewWithConfig(ctx, f.cfg.Copy())
	if err != nil {
		f.t.Fatal(err)
	}
	if err = race.Migrate(ctx, db); err != nil {
		f.t.Fatal(err)
	}
	f.db = db
	f.api = httptest.NewServer(race.API{
		DB: db, Now: func() time.Time { return time.UnixMilli(f.clock.Load()) },
	}.Handler())
}
func (f *fixture) close() { f.api.Close(); f.db.Close() }
func (f *fixture) request(method, path, token, body string) (int, http.Header, []byte, error) {
	r, err := http.NewRequest(method, f.api.URL+path, strings.NewReader(body))
	if err != nil {
		return 0, nil, nil, err
	}
	if token != "" {
		r.Header.Set("Authorization", "Bearer "+token)
	}
	if body != "" {
		r.Header.Set("Content-Type", "application/json")
	}
	resp, err := f.api.Client().Do(r)
	if err != nil {
		return 0, nil, nil, err
	}
	defer resp.Body.Close()
	data, err := io.ReadAll(resp.Body)
	return resp.StatusCode, resp.Header, data, err
}
func (f *fixture) send(method, path, token, body string, status int, out any) []byte {
	f.t.Helper()
	code, _, raw, err := f.request(method, path, token, body)
	if err != nil || code != status {
		f.t.Fatalf("%s %s: got %d %s (%v), want %d", method, path, code, raw, err, status)
	}
	if out != nil {
		if err = json.Unmarshal(raw, out); err != nil {
			f.t.Fatal(err)
		}
	}
	return raw
}
func (f *fixture) guest(name string) string {
	var g struct{ Token string }
	f.send("POST", "/v1/guests", "", fmt.Sprintf(`{"name":%q}`, name), 200, &g)
	if g.Token == "" {
		f.t.Fatal("empty token")
	}
	return g.Token
}
func (f *fixture) attempt(token, start string) string {
	var a struct {
		ID        string
		ExpiresAt time.Time
	}
	f.send("POST", "/v1/attempts", token, start, 200, &a)
	if a.ID == "" || a.ExpiresAt.IsZero() {
		f.t.Fatal("missing start fields")
	}
	return "/v1/attempts/" + a.ID + "/finish"
}
func (f *fixture) download(hash, week string) []byte {
	code, h, raw, err := f.request("GET", "/v1/weekly", "", "")
	if err != nil || code != 200 || h.Get("X-Week") != week || h.Get("X-Map-Hash") != hash || fmt.Sprintf("%x", sha256.Sum256(raw)) != hash {
		f.t.Fatalf("bad download: %d %v %v", code, h, err)
	}
	return raw
}

type entry struct {
	ID, Name     string
	BestMs, Rank int
}
type standings struct {
	Provisional bool
	Total       int
	Personal    *entry
	Entries     []entry
}

func TestPostgresWeekly(t *testing.T) {
	ctx := context.Background()
	f := fixture{cfg: isolated(t), t: t}
	start := time.Date(2026, 12, 14, 0, 0, 0, 0, time.UTC)
	next := start.Add(race.Week)
	f.clock.Store(start.UnixMilli())
	f.run()
	defer f.close()
	f.send("GET", "/healthz", "", "", 200, nil)
	f.send("GET", "/v1/weekly", "", "", 404, nil)

	// The default fixture deliberately preserves trailing whitespace. Set
	// STARFALL_GENERATOR to run the actual weekly generator.
	sample, err := os.ReadFile("../shared/seed-42.json")
	if err != nil {
		t.Fatal(err)
	}
	job := weekly.Job{Binary: os.Getenv("STARFALL_GENERATOR"), Catalog: "../shared/catalog.json", Schema: "../shared/map.schema.json", Timeout: 15 * time.Second}
	if job.Binary == "" {
		job.Binary = filepath.Join(t.TempDir(), "fixture")
		script := `#!/bin/sh
sed "s/\"seed\":42/\"seed\":$2/" ../shared/seed-42.json
printf ' \n'
`
		if err = os.WriteFile(job.Binary, []byte(script), 0700); err != nil {
			t.Fatal(err)
		}
		sample = append(sample, ' ', '\n')
	}
	hash := fmt.Sprintf("%x", sha256.Sum256(sample))
	var group sync.WaitGroup
	for range 4 {
		group.Go(func() {
			got, err := job.Publish(ctx, f.db, start, 42)
			if err != nil || got != hash {
				t.Errorf("publication: %s %v, want %s", got, err, hash)
			}
		})
	}
	group.Wait()
	if t.Failed() {
		return
	}
	bad := job
	bad.Binary = "/does-not-exist"
	if _, err := bad.Publish(ctx, f.db, next, 43); err == nil {
		t.Fatal("failed generator published")
	}
	if got, err := bad.Publish(ctx, f.db, start, 99); err != nil || got != hash {
		t.Fatal("retry changed prior map")
	}
	if _, err = f.db.Exec(ctx, "UPDATE challenges SET seed=1"); err == nil {
		t.Fatal("mutation allowed")
	}
	if !bytes.Equal(f.download(hash, "2026-12-14"), sample) || !bytes.Equal(f.download(hash, "2026-12-14"), sample) {
		t.Fatal("altered map bytes")
	}
	hash2, err := job.Publish(ctx, f.db, next, 43)
	if err != nil || hash2 == hash {
		t.Fatalf("next week: %s %v", hash2, err)
	}

	f.send("POST", "/v1/guests", "", `{"name":"<b>bad</b>"}`, 400, nil)
	f.send("POST", "/v1/guests", "", `{"name":"Iris"}{}`, 400, nil)
	iris, fern, sol := f.guest("Iris"), f.guest("Fern"), f.guest("Sol")
	f.send("PATCH", "/v1/me", iris, `{"name":"Juniper"}`, 200, nil)
	begin := fmt.Sprintf(`{"week":"2026-12-14","hash":"%s","rulesVersion":"1"}`, hash)
	f.send("POST", "/v1/attempts", "", begin, 401, nil)
	for _, wrong := range []string{
		strings.Replace(begin, hash, hash2, 1),
		strings.Replace(begin, "2026-12-14", "2026-12-21", 1),
		strings.Replace(begin, `"1"`, `"2"`, 1),
	} {
		f.send("POST", "/v1/attempts", iris, wrong, 409, nil)
	}

	var m race.Map
	if err = json.Unmarshal(sample, &m); err != nil {
		t.Fatal(err)
	}
	trace := func(ms int64, extra ...race.Event) string {
		finish := race.Finish{Elapsed: ms}
		for _, g := range m.Gates {
			for _, idx := range g.Switches {
				at := int64(len(finish.Events)+1) * 50000
				finish.Events = append(finish.Events, race.Event{Kind: "switch", ID: strconv.Itoa(idx), At: at})
			}
		}
		finish.Events = append(finish.Events, extra...)
		finish.Events = append(finish.Events, race.Event{Kind: "exit", ID: "exit", At: ms})
		body, err := json.Marshal(finish)
		if err != nil {
			t.Fatal(err)
		}
		return string(body)
	}
	path := f.attempt(iris, begin)
	proof := trace(200000)
	f.send("POST", path, fern, proof, 404, nil)
	f.send("POST", path, iris, proof, 422, nil) // before enough wall time
	f.clock.Add(202000)
	f.send("POST", path, iris, `{"elapsedMs":200000}`, 422, nil)
	f.send("POST", path, iris, strings.Replace(proof, "switch", "exit", 1), 422, nil)
	for range 3 {
		group.Go(func() {
			code, _, raw, err := f.request("POST", path, iris, proof)
			if code != 200 || err != nil || !bytes.Contains(raw, []byte(`"accepted":true`)) {
				t.Errorf("duplicate finish %d %s %v", code, raw, err)
			}
		})
	}
	group.Wait()
	f.send("POST", path, iris, trace(200001), 409, nil)
	complete := func(token string, ms int64, wantBest, wantRank int) {
		path := f.attempt(token, begin)
		f.clock.Add(ms + 2000)
		var ack struct {
			Accepted     bool
			BestMs, Rank int
		}
		f.send("POST", path, token, trace(ms), 200, &ack)
		if !ack.Accepted || ack.BestMs != wantBest || ack.Rank != wantRank {
			t.Fatalf("receipt: %+v", ack)
		}
	}
	complete(fern, 200000, 200000, 1)
	complete(iris, 230000, 200000, 1)
	// 215 s of play, 2 s of countdown and a 5 s respawn penalty. The
	// receipt, retries and best score must all use the full 220 s.
	respawn := f.attempt(sol, begin)
	f.clock.Add(217000)
	penalized := trace(220000, race.Event{Kind: "respawn", ID: "1", At: 175000})
	for range 2 {
		var ack struct{ BestMs int }
		f.send("POST", respawn, sol, penalized, 200, &ack)
		if ack.BestMs != 220000 {
			t.Fatalf("penalized score: %d", ack.BestMs)
		}
	}
	complete(sol, 220000, 220000, 3)

	// Recreate both HTTP server and DB pool. No job or map file is needed.
	f.close()
	f.run()
	f.download(hash, "2026-12-14")
	f.send("POST", path, iris, proof, 200, nil)
	var a, b standings
	const board = "/v1/leaderboard"
	raw := f.send("GET", board, iris, "", 200, &a)
	f.send("GET", board, fern, "", 200, &b)
	if !a.Provisional || a.Total != 3 || len(a.Entries) != 3 || !reflect.DeepEqual(a.Entries, b.Entries) ||
		a.Personal == nil || a.Personal.Name != "Juniper" || a.Personal.BestMs != 200000 ||
		b.Personal == nil || b.Personal.Name != "Fern" || b.Personal.Rank != 1 ||
		a.Entries[2].Rank != 3 || bytes.Contains(raw, []byte(iris)) {
		t.Fatalf("wrong board %s", raw)
	}
	var page standings
	f.send("GET", board+"?limit=1&offset=2", iris, "", 200, &page)
	if page.Total != 3 || len(page.Entries) != 1 || page.Entries[0].Name != "Sol" || page.Personal == nil || page.Personal.Rank != 1 {
		t.Fatal("wrong page")
	}
	f.send("GET", board+"?limit=101", "", "", 400, nil)
	f.send("GET", board+"?week=2026-12-21", "", "", 400, nil)
	complete(fern, 190000, 190000, 1)
	expiring := f.attempt(iris, begin)
	f.clock.Add(race.Lifetime.Milliseconds())
	f.send("POST", expiring, iris, proof, 410, nil)

	f.clock.Store(next.Add(-202 * time.Second).UnixMilli())
	late := f.attempt(sol, begin)
	f.clock.Store(next.UnixMilli())
	f.send("POST", late, sol, proof, 410, nil)
	f.send("POST", "/v1/attempts", iris, begin, 409, nil)
	f.download(hash2, "2026-12-21")
	var current, prior standings
	f.send("GET", board, iris, "", 200, &current)
	f.send("GET", board+"?week=2026-12-14", iris, "", 200, &prior)
	if current.Total != 0 || current.Personal != nil || prior.Total != 3 || prior.Personal == nil || prior.Personal.Rank != 2 {
		t.Fatal("weekly rollover failed")
	}
}

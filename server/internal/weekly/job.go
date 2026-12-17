// Package weekly is linked only into the scheduled one-shot job.
package weekly

import (
	"bytes"
	"context"
	"crypto/sha256"
	"encoding/json"
	"errors"
	"fmt"
	"log"
	"os/exec"
	"path/filepath"
	"strconv"
	"time"
	"unicode/utf8"

	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
	"github.com/santhosh-tekuri/jsonschema/v6"
	"starfall/race"
)

type Job struct {
	Binary, Catalog, Schema string
	Timeout                 time.Duration
}

const maxBytes = 1 << 20

type boundedOutput struct{ buf bytes.Buffer }

func (b *boundedOutput) Write(p []byte) (int, error) {
	if b.buf.Len()+len(p) > maxBytes {
		return 0, errors.New("generator output exceeds 1 MiB")
	}
	return b.buf.Write(p)
}

func (job Job) generate(ctx context.Context, seed int32) ([]byte, error) {
	ctx, cancel := context.WithTimeout(ctx, job.Timeout)
	defer cancel()
	binary := job.Binary
	args := []string{"--seed", strconv.Itoa(int(seed)), "--rules", race.Rules, "--catalog", job.Catalog}
	if filepath.Ext(binary) == ".mjs" {
		args = append([]string{"--", binary}, args...)
		binary = "node"
	}
	// Resolve the executable in the parent. Keep database credentials and
	// runtime overrides such as NODE_OPTIONS out of the generator process.
	cmd := exec.CommandContext(ctx, binary, args...)
	cmd.Env = []string{}
	var stdout, stderr boundedOutput
	cmd.Stdout, cmd.Stderr = &stdout, &stderr
	cmd.WaitDelay = time.Second
	err := cmd.Run()
	if stderr.buf.Len() > 0 {
		log.Printf("generator seed=%d: %s", seed, stderr.buf.String())
	}
	if ctx.Err() != nil {
		return nil, ctx.Err()
	}
	if err != nil {
		return nil, fmt.Errorf("generator: %w", err)
	}
	return stdout.buf.Bytes(), nil
}

func validate(path string, raw []byte, seed int32) error {
	if !utf8.Valid(raw) {
		return errors.New("map must be UTF-8")
	}
	schema, err := jsonschema.NewCompiler().Compile(path)
	if err != nil {
		return fmt.Errorf("compile schema: %w", err)
	}
	data, err := jsonschema.UnmarshalJSON(bytes.NewReader(raw))
	if err != nil {
		return err
	}
	if err = schema.Validate(data); err != nil {
		return err
	}
	var m race.Map
	if err = json.Unmarshal(raw, &m); err != nil {
		return err
	}
	if m.Seed != seed {
		return errors.New("wrong map seed")
	}
	return m.Validate()
}

// Publish holds a transaction-scoped per-week lock. A losing concurrent
// worker reads the winner's hash, even when its configured seed differs.
func (job Job) Publish(ctx context.Context, db *pgxpool.Pool, start time.Time, seed int32) (string, error) {
	if !start.Equal(race.Monday(start)) {
		return "", errors.New("expected Monday 00:00 UTC")
	}
	start = start.UTC()
	var hash string
	err := pgx.BeginFunc(ctx, db, func(tx pgx.Tx) error {
		if _, err := tx.Exec(ctx, "SELECT pg_advisory_xact_lock(72616365, $1)", int32(start.Unix()/86400)); err != nil {
			return err
		}
		err := tx.QueryRow(ctx, "SELECT map_hash FROM challenges WHERE week=$1", start).Scan(&hash)
		if !errors.Is(err, pgx.ErrNoRows) {
			return err
		}
		log.Printf("preparing %s seed=%d", start.Format(time.DateOnly), seed)
		raw, err := job.generate(ctx, seed)
		if err != nil {
			return err
		}
		if err = validate(job.Schema, raw, seed); err != nil {
			return fmt.Errorf("invalid map: %w", err)
		}
		hash = fmt.Sprintf("%x", sha256.Sum256(raw))
		_, err = tx.Exec(ctx, `INSERT INTO challenges
            (week,starts_at,ends_at,seed,schema_version,generator_version,content_version,rules_version,payload,map_hash)
            VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10)`,
			start, start, start.Add(race.Week), seed, race.Schema, race.Generator, race.Content, race.Rules, raw, hash)
		return err
	})
	if err != nil {
		return "", err
	}
	return hash, nil
}

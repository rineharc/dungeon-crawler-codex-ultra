package weekly

import (
	"bytes"
	"context"
	"errors"
	"os"
	"path/filepath"
	"runtime"
	"testing"
	"time"
)

func TestSchema(t *testing.T) {
	const schema = "../../../shared/map.schema.json"
	raw, err := os.ReadFile("../../../shared/tutorial.json")
	if err != nil {
		t.Fatal(err)
	}
	if err = validate(schema, raw, 0); err != nil {
		t.Fatal(err)
	}
	if validate(schema, raw, 1) == nil {
		t.Fatal("wrong seed accepted")
	}
	for before, after := range map[string]string{
		`"schema":1`:      `"schema":2`,
		`"rules":"1"`:     `"rules":"other"`,
		`"content":"1"`:   `"content":"old"`,
		`"generator":"1"`: `"generator":"other"`,
		`"rotation":0`:    `"rotation":4`,
		`"kind":"switch"`: `"kind":"unknown"`,
		`"join":4`:        `"join":7`,
		`"switches":[2]`:  `"switches":[1]`,
		`"seed":0`:        `"seed":0,"ignored":true`,
	} {
		changed := bytes.Replace(raw, []byte(before), []byte(after), 1)
		if bytes.Equal(changed, raw) || validate(schema, changed, 0) == nil {
			t.Fatalf("expected rejection for %s", after)
		}
	}
	if validate(schema, append(raw, []byte("{}")...), 0) == nil {
		t.Fatal("multiple maps accepted")
	}
}

func TestWorkerIsolation(t *testing.T) {
	if runtime.GOOS == "windows" {
		t.Skip("shell fixture")
	}
	t.Setenv("DATABASE_URL", "should-never-reach-worker")
	file := filepath.Join(t.TempDir(), "cli")
	run := func(body string) ([]byte, error) {
		if err := os.WriteFile(file, []byte("#!/bin/sh\n"+body+"\n"), 0700); err != nil {
			t.Fatal(err)
		}
		job := Job{Binary: file, Catalog: "space in path", Timeout: 200 * time.Millisecond}
		return job.generate(context.Background(), -12)
	}
	out, err := run(`[ -z "$DATABASE_URL" ] && [ "$#" = 6 ] && [ "$*" = "--seed -12 --rules 1 --catalog space in path" ] && printf 'ok'`)
	if err != nil || string(out) != "ok" {
		t.Fatalf("cli invocation: %q %v", out, err)
	}
	if _, err = run("exec sleep 5"); !errors.Is(err, context.DeadlineExceeded) {
		t.Fatalf("timeout: %v", err)
	}
	if _, err = run("exit 9"); err == nil {
		t.Fatal("nonzero exit accepted")
	}
	if _, err = run("head -c 1048577 /dev/zero"); err == nil {
		t.Fatal("oversized generator output accepted")
	}
}

package main

import (
	"context"
	"crypto/rand"
	"encoding/binary"
	"flag"
	"log"
	"os"
	"strconv"
	"time"

	"starfall/race"
	"starfall/race/internal/weekly"
)

func main() {
	var raw [4]byte
	rand.Read(raw[:])
	seed := int32(binary.LittleEndian.Uint32(raw[:]))
	flag.Func("seed", "override random signed 32-bit seed", func(s string) error {
		i, err := strconv.ParseInt(s, 10, 32)
		seed = int32(i)
		return err
	})
	current := flag.Bool("current", false, "prepare the current week instead of next week")
	var job weekly.Job
	flag.StringVar(&job.Binary, "generator", "./generator/generate.mjs", "Node.js generator module or executable")
	flag.StringVar(&job.Catalog, "catalog", "shared/catalog.json", "versioned room catalog")
	flag.StringVar(&job.Schema, "schema", "shared/map.schema.json", "map JSON schema")
	flag.DurationVar(&job.Timeout, "timeout", 15*time.Second, "generator time limit")
	flag.Parse()
	if flag.NArg() != 0 || job.Timeout <= 0 || job.Timeout > 5*time.Minute {
		flag.Usage()
		os.Exit(2)
	}
	ctx, cancel := context.WithTimeout(context.Background(), job.Timeout+30*time.Second)
	defer cancel()
	db, err := race.Connect(ctx, os.Getenv("DATABASE_URL"))
	if err != nil {
		log.Fatal(err)
	}
	defer db.Close()
	start := race.Monday(time.Now())
	if !*current {
		start = start.Add(race.Week)
	}
	hash, err := job.Publish(ctx, db, start, seed)
	if err != nil {
		log.Fatal(err)
	}
	log.Printf("ready week=%s sha256=%s", start.Format(time.DateOnly), hash)
}

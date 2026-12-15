package race

import (
	"testing"
	"time"
)

func TestMonday(t *testing.T) {
	for raw, expected := range map[string]string{
		"2026-12-14T00:00:00Z":      "2026-12-14",
		"2026-12-13T23:59:59Z":      "2026-12-07",
		"2026-12-14T00:59:59+01:00": "2026-12-07",
		"2026-12-13T19:00:00-05:00": "2026-12-14",
		"2027-01-01T00:00:00Z":      "2026-12-28",
	} {
		now, err := time.Parse(time.RFC3339, raw)
		if err != nil || Monday(now).Format(time.RFC3339) != expected+"T00:00:00Z" {
			t.Fatalf("bad week for %s", raw)
		}
	}
}

func TestProof(t *testing.T) {
	m := Map{Schema: Schema, Generator: Generator, Content: Content, Rules: Rules,
		Rooms:   []Room{{X: 0}, {X: 1}, {X: 2}, {X: 3}, {X: 4}},
		Joins:   []Join{{0, 1}, {1, 2}, {2, 3}, {3, 4}},
		Markers: []Marker{{Kind: "start"}, {Kind: "switch", Room: 1}, {Kind: "switch", Room: 2}, {Kind: "switch", Room: 3}, {Kind: "exit", Room: 4}},
		Gates:   []Gate{{1, []int{1}}, {3, []int{2, 3}}},
	}
	if err := m.Validate(); err != nil {
		t.Fatal(err)
	}
	good := func() Finish {
		return Finish{40000, []Event{{"switch", "1", 10000}, {"switch", "2", 20000}, {"switch", "3", 30000}, {"exit", "exit", 40000}}}
	}
	wall := 42 * time.Second
	if err := m.Verify(good(), wall); err != nil {
		t.Fatal(err)
	}
	swapped := good()
	swapped.Events[1].ID, swapped.Events[2].ID = "3", "2"
	if err := m.Verify(swapped, wall); err != nil {
		t.Fatal(err)
	}
	for name, mutate := range map[string]func(*Finish){
		"bare":          func(f *Finish) { f.Events = nil },
		"absent switch": func(f *Finish) { f.Events = f.Events[1:] },
		"repeat":        func(f *Finish) { f.Events[2].ID = "1" },
		"locked":        func(f *Finish) { f.Events[0].ID, f.Events[1].ID = "2", "1" },
		"bad id":        func(f *Finish) { f.Events[1].ID = "02" },
		"bad kind":      func(f *Finish) { f.Events[1].Kind = "exit" },
		"bad time":      func(f *Finish) { f.Events[2].At = 10000 },
		"teleport":      func(f *Finish) { f.Events[0].At = 1 },
		"exit time":     func(f *Finish) { f.Events[3].At = 39000 },
		"no exit":       func(f *Finish) { f.Events[3].Kind = "switch" },
		"negative":      func(f *Finish) { f.Elapsed = -1 },
		"overflow":      func(f *Finish) { f.Elapsed = 1 << 62 },
	} {
		t.Run(name, func(t *testing.T) {
			f := good()
			mutate(&f)
			if m.Verify(f, wall) == nil {
				t.Fatal("invalid proof accepted")
			}
		})
	}
	for _, elapsed := range []time.Duration{10 * time.Second, 61 * time.Second} {
		if m.Verify(good(), elapsed) == nil {
			t.Fatal("implausible time accepted")
		}
	}
	m.Gates[0].Switches = []int{2}
	if m.Validate() == nil {
		t.Fatal("circular dependency accepted")
	}
	m.Gates[0].Switches = []int{99}
	if m.Validate() == nil {
		t.Fatal("bad switch index accepted")
	}
}

func TestWalledDetour(t *testing.T) {
	// The switch is one cell north, across a closed wall. Four intermediate
	// rooms separate the player from it along the open route.
	m := Map{Schema: Schema, Generator: Generator, Content: Content, Rules: Rules,
		Rooms:   []Room{{}, {X: 1}, {X: 2}, {X: 2, Y: 1}, {X: 1, Y: 1}, {Y: 1}, {Y: 2}},
		Joins:   []Join{{0, 1}, {1, 2}, {2, 3}, {3, 4}, {4, 5}, {5, 6}},
		Markers: []Marker{{Kind: "start"}, {Kind: "switch", Room: 5}, {Kind: "exit", Room: 6}},
		Gates:   []Gate{{5, []int{1}}},
	}
	if err := m.Validate(); err != nil {
		t.Fatal(err)
	}
	f := Finish{40000, []Event{{"switch", "1", 1300}, {"exit", "exit", 40000}}}
	if m.Verify(f, 42*time.Second) == nil {
		t.Fatal("shortcut through wall accepted")
	}
	m.Joins = append(m.Joins, Join{0, 5})
	if err := m.Verify(f, 42*time.Second); err != nil {
		t.Fatal(err)
	}
	m.Joins = append(m.Joins, Join{5, 0})
	if m.Validate() == nil {
		t.Fatal("duplicate join bypass accepted")
	}
}

package race

import (
	"errors"
	"fmt"
	"math"
	"strconv"
	"time"
)

// Only the fields needed for publication and score checks are decoded.
// The job validates the full schema before these semantic checks.
type Map struct {
	Schema                    int
	Generator, Content, Rules string
	Seed                      int32
	Rooms                     []Room
	Joins                     []Join
	Markers                   []Marker
	Gates                     []Gate
}
type Room struct {
	ID   string
	X, Y int
}
type Join struct{ A, B int }
type Marker struct {
	Kind       string
	Room, X, Y int
}
type Gate struct {
	Join     int
	Switches []int
}

func (m Map) checkLinks() error {
	validRoom := func(i int) bool { return i >= 0 && i < len(m.Rooms) }
	occupied := make(map[[2]int]bool)
	for _, r := range m.Rooms {
		cell := [2]int{r.X, r.Y}
		if occupied[cell] {
			return errors.New("room overlap")
		}
		occupied[cell] = true
	}
	joins := make(map[Join]bool)
	for _, j := range m.Joins {
		if !validRoom(j.A) || !validRoom(j.B) || j.A == j.B {
			return errors.New("bad room link")
		}
		a, b := m.Rooms[j.A], m.Rooms[j.B]
		if math.Abs(float64(a.X-b.X))+math.Abs(float64(a.Y-b.Y)) != 1 ||
			joins[j] || joins[Join{j.B, j.A}] {
			return errors.New("nonadjacent or duplicate join")
		}
		joins[j] = true
	}
	gated := make(map[int]bool)
	for _, g := range m.Gates {
		if g.Join < 0 || g.Join >= len(m.Joins) || gated[g.Join] || len(g.Switches) == 0 {
			return errors.New("bad gate link")
		}
		gated[g.Join] = true
		for _, s := range g.Switches {
			if s < 0 || s >= len(m.Markers) || m.Markers[s].Kind != "switch" {
				return errors.New("gate references missing switch")
			}
		}
	}
	counts := make(map[string]int)
	for _, p := range m.Markers {
		if !validRoom(p.Room) {
			return errors.New("bad marker room")
		}
		counts[p.Kind]++
	}
	if counts["start"] != 1 || counts["exit"] != 1 || counts["switch"] == 0 {
		return errors.New("missing or ambiguous objectives")
	}
	return nil
}

// distances counts the fewest joins from a recorded position. Gated
// edges need every linked switch to have appeared earlier in the proof.
func (m Map) distances(room int, seen map[int]bool) map[int]int {
	locked := make(map[int]bool)
	for _, gate := range m.Gates {
		for _, s := range gate.Switches {
			if !seen[s] {
				locked[gate.Join] = true
			}
		}
	}
	reached := map[int]int{room: 0}
	queue := []int{room}
	for len(queue) > 0 {
		current := queue[0]
		queue = queue[1:]
		for i, j := range m.Joins {
			if locked[i] || (j.A != current && j.B != current) {
				continue
			}
			next := j.A
			if current == next {
				next = j.B
			}
			if _, ok := reached[next]; !ok {
				reached[next] = reached[current] + 1
				queue = append(queue, next)
			}
		}
	}
	return reached
}

func (m Map) Validate() error {
	if m.Schema != Schema || m.Generator != Generator || m.Content != Content || m.Rules != Rules {
		return errors.New("unsupported map versions")
	}
	if err := m.checkLinks(); err != nil {
		return err
	}
	var start, end int
	for _, p := range m.Markers {
		switch p.Kind {
		case "start":
			start = p.Room
		case "exit":
			end = p.Room
		}
	}
	seen := make(map[int]bool)
	for {
		reached := m.distances(start, seen)
		added, missing := false, false
		for i, p := range m.Markers {
			if p.Kind == "switch" && !seen[i] {
				if _, ok := reached[p.Room]; ok {
					seen[i] = true
					added = true
				} else {
					missing = true
				}
			}
		}
		if !added {
			if _, ok := reached[end]; missing || !ok {
				return errors.New("objectives unreachable")
			}
			return nil
		}
	}
}

type Event struct {
	Kind string `json:"kind"`
	ID   string `json:"id"`
	At   int64  `json:"atMs"`
}
type Finish struct {
	Elapsed int64   `json:"elapsedMs"`
	Events  []Event `json:"events"`
}

const (
	Lifetime         = 30 * time.Minute
	respawnPenaltyMs = 5000
	// Six hits require at least five 900 ms recovery periods. Leave
	// some slack for the client's frame clock and millisecond rounding.
	minLifeMs = 4000
)

// Gate midpoints are 13 world units from a room center, halfway between
// marker tiles. Use world coordinates for both kinds of travel origin.
type position struct{ room, x, y int }

func (m Map) point(p Marker) position {
	r := m.Rooms[p.Room]
	return position{p.Room, 26*r.X + 2*p.X, 26*r.Y + 2*p.Y}
}

func (m Map) checkpoint(id string, start position, seen map[int]bool) (position, error) {
	if id == "start" {
		return start, nil
	}
	i, err := strconv.Atoi(id)
	if err != nil || i < 0 || i >= len(m.Gates) || strconv.Itoa(i) != id {
		return position{}, errors.New("Invalid respawn point.")
	}
	g := m.Gates[i]
	for _, s := range g.Switches {
		if !seen[s] {
			return position{}, errors.New("Respawn gate is locked.")
		}
	}
	j := m.Joins[g.Join]
	if _, ok := m.distances(start.room, seen)[j.A]; !ok {
		return position{}, errors.New("Respawn gate is unreachable.")
	}
	a, b := m.Rooms[j.A], m.Rooms[j.B]
	return position{j.A, 13 * (a.X + b.X), 13 * (a.Y + b.Y)}, nil
}

// Verify checks a client trace against the stored map. It is deliberately a
// plausibility filter and cannot establish that the client really played.
func (m Map) Verify(f Finish, wall time.Duration) error {
	var start, exit position
	switches := map[string]int{}
	for i, p := range m.Markers {
		switch p.Kind {
		case "start":
			start = m.point(p)
		case "exit":
			exit = m.point(p)
		case "switch":
			switches[strconv.Itoa(i)] = i
		}
	}
	if len(f.Events) < len(switches)+1 {
		return errors.New("Complete every switch and the exit.")
	}
	seen := make(map[int]bool)
	from := start
	var prev, lastDeath, penalty int64
	for i, e := range f.Events {
		if e.At <= prev || e.At > f.Elapsed {
			return errors.New("Invalid event time.")
		}
		var target position
		idx := -1
		if i == len(f.Events)-1 {
			if e.Kind != "exit" || e.ID != "exit" || e.At != f.Elapsed {
				return errors.New("Missing final exit.")
			}
			target = exit
		} else if e.Kind == "respawn" {
			// The split includes the new penalty. Reset both travel origins
			// here so the teleport and penalty grant no movement credit.
			if e.At-prev < respawnPenaltyMs || e.At-lastDeath < respawnPenaltyMs+minLifeMs {
				return errors.New("Invalid respawn time.")
			}
			point, err := m.checkpoint(e.ID, start, seen)
			if err != nil {
				return err
			}
			from, prev, lastDeath = point, e.At, e.At
			penalty += respawnPenaltyMs
			continue
		} else {
			k, ok := switches[e.ID]
			if e.Kind != "switch" || !ok || seen[k] {
				return errors.New("Invalid or repeated switch.")
			}
			idx = k
			target = m.point(m.Markers[k])
		}
		steps, ok := m.distances(from.room, seen)[target.room]
		if !ok {
			return fmt.Errorf("Event %d is behind a locked gate.", i+1)
		}
		// Each complete intermediate room requires at least 14 units between
		// its 6-unit-wide doorways, even on the inside of a turn. Use this
		// bound when a wall separates otherwise close objectives.
		distance := max(math.Hypot(float64(from.x-target.x), float64(from.y-target.y)), float64(steps-1)*14)
		if distance > 12+15*float64(e.At-prev)/1000 {
			return errors.New("Objectives reached too quickly.")
		}
		if idx >= 0 {
			seen[idx] = true
		}
		from, prev = target, e.At
	}
	if len(seen) != len(switches) {
		return errors.New("Complete every switch and the exit.")
	}
	raw := f.Elapsed - penalty
	if raw < 1000 || raw > Lifetime.Milliseconds() ||
		raw > wall.Milliseconds()+300 || wall.Milliseconds()-raw > 20000 {
		return errors.New("Run time does not match server time. Please retry with a stable connection.")
	}
	return nil
}

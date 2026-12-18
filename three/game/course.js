// Planar simulation coordinates use the generator's axes, with +y pointing north.
// Vectors are values. Replacing them keeps warning origins and projectile spawns
// fixed even when their targets move.
import { walkable } from './dungeon.js';

export const zero = Object.freeze({ x: 0, y: 0 });
export const sq = (a, b = zero) => (a.x-b.x)**2 + (a.y-b.y)**2;
export const dot = (a, b) => a.x*b.x + a.y*b.y;
export const scale = (a, k) => ({ x: a.x*k, y: a.y*k });
export const offset = (a, b, k = 1) => ({ x: a.x + b.x*k, y: a.y + b.y*k });
export const diff = (a, b) => ({ x: a.x - b.x, y: a.y - b.y });
export const lerp = (a, b, k) => ({ x: a.x + (b.x-a.x)*k, y: a.y + (b.y-a.y)*k });
export const clamp = (n, max = 1) => Math.max(0, Math.min(n, max));
export function closestOnSegment(p, a, b) {
  const path=diff(b,a), lengthSq=sq(path);
  return lengthSq ? offset(a,path,clamp(dot(diff(p,a),path)/lengthSq)) : a;
}
export function unit(v) {
  const length = Math.sqrt(sq(v));
  return length > 1e-5 ? scale(v, 1/length) : zero;
}
export function turn(v, degrees) {
  const angle = degrees*Math.PI/180, c = Math.cos(angle), s = Math.sin(angle);
  return { x: c*v.x - s*v.y, y: s*v.x + c*v.y };
}

// Match Vector2Int.RoundToInt at cell and room boundaries, including negatives.
function round(n) {
  const i = Math.floor(n);
  return n-i === .5 ? i+(i&1) : Math.round(n) || 0;
}
const key = (x, y) => x + ',' + y;
export function cell(p) {
  return { x: round(p.x/2), y: round(p.y/2) };
}
export function roomAt(map, p) {
  const x = round(p.x/26), y = round(p.y/26);
  return map.rooms.findIndex(room => room.x === x && room.y === y);
}

export class Course {
  constructor(catalog, map) {
    this.map = map;
    this.used = map.markers.map(() => false);
    this.centers = map.rooms.map(room => scale(room, 26));
    this.points = map.markers.map(m => offset(this.center(m.room), m, 2));
    this.floor = new Set();
    for (const [i, room] of map.rooms.entries()) {
      for (let y=-6; y<=6; y++) {
        for (let x=-6; x<=6; x++) {
          if (walkable(catalog,map,i,x,y)) this.floor.add(key(13*room.x+x,13*room.y+y));
        }
      }
    }
    this.horizontal = [];
    this.gates = map.gates.map(({join}) => {
      const {a,b} = map.joins[join];
      this.horizontal.push(this.center(a).x === this.center(b).x);
      return lerp(this.center(a), this.center(b), .5);
    });
  }

  center(i) { return this.centers[i]; }
  point(i) { return this.points[i]; }
  open(i) { return this.map.gates[i].switches.every(id => this.used[id]); }
  lockFor(marker) { return this.map.gates.findIndex(g => g.switches.includes(marker)); }

  clear(p, radius = .43) {
    // Square footprint prevents diagonal corner cuts. Seals block the line
    // between rooms, even where both floor cells are open.
    const x1=round((p.x-radius)/2), x2=round((p.x+radius)/2);
    const y1=round((p.y-radius)/2), y2=round((p.y+radius)/2);
    const floor=this.floor;
    if (!floor.has(key(x1,y1)) || (x1!==x2 && !floor.has(key(x2,y1)))) return false;
    if (y1!==y2 && (!floor.has(key(x1,y2)) || (x1!==x2 && !floor.has(key(x2,y2))))) return false;
    for (let i=0; i<this.gates.length; i++) {
      const dx=Math.abs(p.x-this.gates[i].x), dy=Math.abs(p.y-this.gates[i].y);
      if ((this.horizontal[i] ? dx : dy) <= 3+radius &&
          (this.horizontal[i] ? dy : dx) <= .2+radius && !this.open(i)) return false;
    }
    return true;
  }

  move(pos, delta) {
    if (!delta.x && !delta.y) return pos;
    const steps = Math.max(1,Math.ceil(Math.sqrt(sq(delta))/.17));
    const dx=delta.x/steps, dy=delta.y/steps;
    const p={...pos};
    for (let i=0; i<steps; i++) {
      if (dx && this.clear({x:p.x+dx,y:p.y})) p.x+=dx;
      if (dy && this.clear({x:p.x,y:p.y+dy})) p.y+=dy;
    }
    return p;
  }

  visible(a, b) {
    const steps=Math.ceil(Math.sqrt(sq(a,b))/.25);
    for (let i=1; i<=steps; i++) if (!this.clear(lerp(a,b,i/steps),.12)) return false;
    return true;
  }
}

// Same north-first BFS for the gate pulse and automated playthroughs.
export function route(t, from, to) {
  const start=cell(from), end=cell(to);
  const queue=[start], seen=new Set([key(start.x,start.y)]);
  const directions=[[0,1],[1,0],[0,-1],[-1,0]];
  for (let i=0; i<queue.length; i++) {
    const p=queue[i];
    if (p.x===end.x && p.y===end.y) {
      const path=[];
      for (let cur=p; cur!==start; cur=cur.prev) path.push(scale(cur,2));
      return path.reverse();
    }
    for (const [dx,dy] of directions) {
      const x=p.x+dx, y=p.y+dy, id=key(x,y);
      if (seen.has(id) || !t.floor.has(id) || !t.clear({x:x+p.x, y:y+p.y})) continue;
      queue.push({x,y,prev:p});
      seen.add(id);
    }
  }
  return null;
}

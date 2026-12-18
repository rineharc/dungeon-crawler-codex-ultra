import assert from 'node:assert/strict';
import { blinkRadius, cleaveReach, route } from '../game/trial.js';
import { diff, scale, unit } from '../game/course.js';

export const distance=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y);

// Read the floor warnings and wait until the attack is close enough to dodge.
function imminent(t,h) {
  if (h.spent || h.age<-.1) return false;
  const d=distance(t.player,h.pos);
  switch (h.owner.model) {
    case 3: return Math.abs(d-h.radius*h.age/h.duration)<1.3; // expanding ring
    case 5: return false; // hatchlings have their own melee windup
    case 9: { // sweeping beam
      const v=diff(t.player,h.pos);
      return d<h.length+1 && Math.abs(v.x*h.dir.y-v.y*h.dir.x)<1.2;
    }
    default: return d<Math.max(3,h.radius+1);
  }
}

export function react(t,move) {
  const warrior=t.hero.model==='warrior';
  const reach=warrior ? cleaveReach : 5.5;
  const close=t.foes.some(e=>e.hp>0 && !e.hidden && distance(e.pos,t.player)<reach && t.visible(e.pos,t.player));
  const reflect=t.hazards.some(h=>h.owner.model===9 && h.age>-.45);
  const danger=!t.protected && t.hurt<.1 && (
    t.hazards.some(h=>imminent(t,h)) ||
    t.foes.some(e=>e.hp>0 && !e.attacking && !e.ranged && e.wind>0 && e.wind<.1) ||
    t.shots.some(s=>s.hostile && distance(s.pos,t.player)<1.75)
  );
  // Save Aegis for incoming hits. Stop firing before the Prism shield goes up.
  const skill=!t.skillRecharge && (warrior ? danger : close && !reflect);
  const dash=!t.recharge && (t.rooted>0 || (danger && !(skill && warrior)));
  return {move,fire:warrior ? close : !reflect,use:true,dash,skill};
}

// Use manual aim at long range. Back away from the nearest enemy between
// attacks, then let the normal dodge take priority during a warning.
function ranged(t,move) {
  const input=react(t,move);
  let range=t.hero.model==='mage' ? 16 : 21;
  for (const e of t.foes) {
    if (!e.hp || e.hidden) continue;
    const d=distance(e.pos,t.player);
    if (d<range && t.visible(t.player,e.pos)) {
      range=d;
      input.aim=diff(e.pos,t.player);
    }
  }
  // Escape a nearby attacker with Blink and save manual Nova for later.
  if (t.hero.model==='mage' && range<=blinkRadius && input.dash) {
    input.move=scale(unit(input.aim),-1);
    input.skill=false;
  } else if (range<10 && !t.hazards.length && !t.shots.some(s=>s.hostile)) {
    input.move=scale(unit(input.aim),-1);
  }
  return input;
}

// For full playthroughs, take the safer branch when wounded. Choose the
// unused fountain that adds the fewest steps, and walk there under fire.
export function carefulPilot(t,reverse,hz) {
  const go=pilot(t,reverse,hz,t.advanced && t.hero.model!=='warrior' ? ranged : react);
  return target=>{
    if (t.advanced && t.hp<t.maxHealth) {
      let fountain, shortest=Infinity;
      for (const [i,m] of t.map.markers.entries()) {
        if (m.kind!=='heal' || t.used[i]) continue;
        const p=t.point(i), first=route(t,t.player,p);
        if (!first) continue;
        const second=route(t,p,target);
        if (second && first.length+second.length<shortest) {
          shortest=first.length+second.length;
          fountain=p;
        }
      }
      if (fountain) go(fountain);
    }
    if (!t.ended && !t.deaths) go(target);
  };
}

// Compare single-life clears. After a respawn the route would be stale.
export function pilot(t,reverse,hz,controls=react) {
  let tick=0;
  return function travel(target) {
    const path=route(t,t.player,target);
    assert.ok(path,'Objective is reachable');
    for (let i=0; i<path.length && !t.ended && !t.deaths; i++) {
      // Collapse a straight corridor into one waypoint so we can dash.
      while (i>0 && i+1<path.length &&
             path[i-1].x+path[i+1].x===2*path[i].x && path[i-1].y+path[i+1].y===2*path[i].y) i++;
      while (!t.ended && !t.deaths && distance(t.player,path[i])>.12) {
        const from=t.player, d=distance(path[i],from), v=diff(path[i],from);
        const move={x:v.x/d,y:v.y/d}, input=controls(t,move,d);
        t.step(1/hz,++tick*1000/hz,input);
        assert.ok(t.clear(t.player),'Movement crossed a wall');
        assert.ok(tick<600*hz,'Timed out');
        if (t.offer>=0) t.choose(!reverse);
        // Retreating around a corner can put a wall between us and the
        // waypoint. Rejoin the path by walking around the obstruction.
        if (controls===ranged && input.move===move && !t.rooted && !t.dash &&
            distance(from,t.player)<1e-6 && !t.deaths && !t.ended) {
          const detour=route(t,t.player,path[i]);
          if (detour.length>1) path.splice(i,1,...detour);
        }
      }
    }
  };
}

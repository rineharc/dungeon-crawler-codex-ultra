import { clamp, diff, dot, lerp, offset, scale, sq, turn, unit, zero } from './course.js';

const names=['','Sunfang Lion','Eclipse Assassin','Marble Colossus','Celestial Serpent',
  'Gilded Scarab','Fallen Valkyrie','Verdant Dryad','Tidecaller','Prism Guardian','Chronos'];
const ranges=[0,6.9,7.6,5.6,10,7.3,8.2,9.7,10.5,8.7,9.5];
const speeds={2:4.45,3:2.45,6:4,10:2.7};
const cooldowns={1:1.55,2:2.15,5:.88,6:1.85,10:1.3};
const recovery={1:.72,2:.5,3:.65,6:.66};

export class Foe {
  constructor(pos,ranged=false) {
    this.pos=pos;
    this.ranged=ranged;
    this.hp=this.maxHp=ranged ? 2 : 3;
    this.delay=ranged ? .86 : .48;
    this.model=0;
    this.facing={x:0,y:-1};
    this.heading=this.lastSeen=zero;
    this.minion=this.hidden=this.shield=this.attacking=this.summoned=false;
    this.lift=this.walked=this.recovery=this.memory=this.wind=this.cool=this.hurt=0;
    this.leap=-1;
  }

  get name() { return names[this.model] || (this.ranged ? 'Warden' : 'Sentinel'); }

  walkTo(next) {
    // Only count actual steps. A blink, a pounce or a midair arc should
    // never advance the walking cycle, and several steps can precede a draw.
    const delta=diff(next,this.pos), length=Math.sqrt(sq(delta));
    if (length>1e-5) {
      this.walked+=length;
      this.heading=scale(delta,1/length);
    }
    this.pos=next;
  }
}

export function updateFoe(t,e,dt) {
  e.hurt=Math.max(0,e.hurt-dt);
  if (t.stasis>0) return;
  e.cool-=dt;
  if (t.advanced && e.model && !e.minion && (!e.summoned || e.attacking)) {
    pursue(t,e,dt);
    return;
  }

  // Classic strikes are shared by First Light, weekly trials, the original
  // pair of guardians and the Scarab family after the brood has hatched.
  const distance=Math.sqrt(sq(t.player,e.pos));
  if (e.wind>0) {
    e.wind=Math.max(0,e.wind-dt);
    if (!e.wind) {
      if (e.ranged) {
        t.shots.push({pos:e.pos,velocity:scale(e.facing,9),life:2,hostile:true,hit:null});
      } else if (distance<=2.45 && t.visible(e.pos,t.player)) t.hit();
      e.cool=e.ranged ? 1.65 : .92;
    }
  } else if (distance<(e.ranged ? 14 : 11)) {
    e.facing=unit(diff(t.player,e.pos));
    if (distance<=(e.ranged ? 13 : 1.95) && e.cool<=0 && t.visible(e.pos,t.player)) {
      e.wind=e.delay;
      t.effect?.('warning',e.pos);
    } else if (distance>(e.ranged ? 7 : 1.3)) {
      e.walkTo(t.move(e.pos,scale(e.facing,(e.ranged ? 1.8 : 3.7)*dt)));
    }
  }
}

function pursue(t,e,dt) {
  if (e.attacking) return;
  e.recovery=Math.max(0,e.recovery-dt);
  if (e.recovery) return;
  let delta=diff(t.player,e.pos), distance=Math.sqrt(sq(delta));
  const sees=distance<(e.ranged || e.model===10 ? 13 : 11) && t.visible(e.pos,t.player);
  if (sees) {
    e.lastSeen=t.player;
    e.memory=1.4;
  } else {
    e.memory-=dt;
    if (e.memory<=0) return;
    delta=diff(e.lastSeen,e.pos);
    distance=Math.sqrt(sq(delta));
    if (distance<.35) return;
  }
  if (distance>.01) e.facing=unit(delta);
  const range=ranges[e.model];
  if (sees && e.cool<=0 && distance<=range && cast(t,e,distance)) return;

  const speed=speeds[e.model] ?? (e.ranged ? 1.8 : 3.7);
  let step=e.facing;
  if (sees && distance<range*.8 && (e.ranged || e.model===2)) {
    step=turn(e.facing,e.model%2===0 ? 90 : -90);
    if (distance<3.6) step=unit(diff(scale(step,.45),e.facing));
    if (!t.clear(offset(e.pos,step,.65))) step=scale(step,-1);
  } else if (sees && distance<1.5) return;
  e.walkTo(t.move(e.pos,scale(step,speed*dt)));
}

// Sample the whole lane so an attack cannot skip a pillar or a locked gate.
function reach(t,origin,dir,range,radius=.43) {
  const n=Math.max(1,Math.ceil(range/.16));
  for (let i=1; i<=n; i++)
    if (!t.clear(offset(origin,dir,i*range/n),radius)) return (i-1)*range/n;
  return range;
}

// The warning and the eventual hit share the same geometry. Negative age
// indicates windup. A moving target can escape the original locked area.
function cast(t,e,distance) {
  function start(pos,radius,duration) {
    const h={owner:e,origin:e.pos,pos,dir:e.facing,age:-e.delay,delay:e.delay,
      radius,duration,width:0,length:0,spent:false};
    t.hazards.push(h);
    return h;
  }
  function site(p) { return t.clear(p) && t.visible(e.pos,p) && t.visible(t.player,p); }

  switch (e.model) {
    case 1: {
      const length=reach(t,e.pos,e.facing,Math.min(7.5,distance+.6));
      if (length<distance-.8) return false;
      const h=start(e.pos,0,.31);
      h.width=1;
      h.length=length;
      break;
    }
    case 2: {
      let behind=offset(t.player,t.facing,-1.35);
      if (!site(behind)) behind=offset(t.player,turn(t.facing,90),1.25);
      if (!site(behind)) behind=offset(t.player,turn(t.facing,90),-1.25);
      if (!site(behind)) behind=t.player;
      start(behind,1.9,.19);
      break;
    }
    case 3: start(e.pos,6.4,.91).width=.48; break;
    case 4: start(t.player,1.85,2.85); break;
    case 5: {
      const before=t.hazards.length;
      for (const side of [-1,1]) {
        let p=offset(e.pos,turn(e.facing,side*50),1.55);
        if (!site(p)) p=offset(e.pos,turn(e.facing,side*105),1.25);
        if (site(p)) start(p,.77,.2);
      }
      if (t.hazards.length===before) start(e.pos,.77,.2);
      break;
    }
    case 6:
      if (reach(t,e.pos,e.facing,distance)<distance-.02) return false;
      start(t.player,2.16,.24);
      break;
    case 7: start(t.player,1.66,.62); break;
    case 8: {
      const length=reach(t,e.pos,e.facing,12,.12);
      const h=start(e.pos,.58,Math.max(.2,length/8.7));
      h.width=2.28;
      h.length=length;
      break;
    }
    case 9: {
      const h=start(e.pos,0,1.5);
      h.dir=turn(e.facing,-30);
      h.width=.46;
      h.length=reach(t,h.origin,h.dir,10,.12);
      break;
    }
    case 10: start(t.player,3.25,1.3); break;
    default: return false;
  }
  e.attacking=true;
  e.wind=e.delay;
  t.effect?.('warning',e.pos);
  return true;
}

export function cancelAttack(t,e) {
  for (let i=t.hazards.length-1; i>=0; i--)
    if (t.hazards[i].owner===e) t.hazards.splice(i,1);
  e.attacking=e.shield=e.hidden=false;
  e.wind=e.lift=0;
  e.leap=-1;
  if (e.model===10) t.slow=0;
}

function windup(t,h) {
  const e=h.owner;
  const phase=clamp(1+h.age/h.delay);
  if (e.model===2) {
    e.hidden=phase>.13 && phase<.72;
    if (phase>=.62 && t.clear(h.pos) && t.visible(h.origin,h.pos)) {
      e.pos=h.pos;
      if (sq(t.player,e.pos)>1e-10) e.facing=unit(diff(t.player,e.pos));
    }
  } else if (e.model===6) {
    e.lift=Math.sin(Math.PI*phase)*2.5;
    const p=lerp(h.origin,h.pos,phase*phase*(3-2*phase));
    if (t.clear(p) && t.visible(h.origin,p)) e.pos=p;
  }
}

export function updateHazards(t,dt) {
  t.slow=0;
  if (t.stasis>0) return;
  for (let i=t.hazards.length-1; i>=0; i--) {
    const h=t.hazards[i], e=h.owner;
    const winding=h.age<0;
    h.age+=dt;
    e.wind=Math.max(0,-h.age);
    if (h.age<0) {
      windup(t,h);
      continue;
    }
    if (winding) e.hidden=false;
    let done=h.age>=h.duration, contact=false;
    const fraction=clamp(h.age/h.duration);
    const inside=sq(t.player,h.pos)<=h.radius*h.radius;
    switch (e.model) {
      case 1: {
        const from=h.pos;
        const next=offset(h.origin,h.dir,fraction*h.length);
        if (!t.clear(next) || !t.visible(from,next)) {
          done=true;
          break;
        }
        e.pos=h.pos=next;
        e.leap=fraction;
        e.lift=Math.sin(fraction*Math.PI)*.68;
        const travel=clamp(dot(diff(t.player,from),h.dir),Math.sqrt(sq(next,from)));
        contact=sq(t.player,offset(from,h.dir,travel))<=h.width*h.width;
        break;
      }
      case 2:
        contact=inside && sq(e.pos,h.pos)<1e-10;
        break;
      case 3:
        contact=Math.abs(Math.sqrt(sq(t.player,h.pos))-fraction*h.radius)<=h.width;
        break;
      case 4:
      case 7:
        contact=inside;
        break;
      case 5:
        if (winding && t.clear(h.pos) && t.visible(h.origin,h.pos)) {
          const child=new Foe(h.pos);
          child.model=5;
          child.hp=child.maxHp=1;
          child.facing=h.dir;
          child.minion=true;
          child.cool=.48;
          child.delay=.53;
          t.foes.push(child);
          e.summoned=true;
        }
        break;
      case 6:
        e.lift=0;
        if (t.clear(h.pos) && t.visible(h.origin,h.pos)) e.pos=h.pos;
        contact=inside && sq(e.pos,h.pos)<1e-10;
        break;
      case 8: {
        h.pos=offset(h.origin,h.dir,fraction*h.length);
        const delta=diff(t.player,h.pos);
        contact=Math.abs(dot(delta,h.dir))<=h.radius &&
          Math.abs(delta.x*h.dir.y-delta.y*h.dir.x)<=h.width;
        break;
      }
      case 9: {
        e.shield=!done;
        h.dir=turn(e.facing,-30+h.age*80);
        h.length=reach(t,h.origin,h.dir,10,.12);
        const along=clamp(dot(diff(t.player,h.origin),h.dir),h.length);
        contact=sq(t.player,offset(h.origin,h.dir,along))<=h.width*h.width;
        break;
      }
      case 10:
        if (!done && inside && !t.protected && t.visible(h.origin,t.player) && t.visible(h.pos,t.player))
          t.slow=h.duration-h.age;
        contact=done && inside;
        break;
    }
    if (contact && !h.spent && t.visible(h.origin,t.player) && t.visible(h.pos,t.player)) {
      if (t.hit() && e.model===7) t.rooted=.95;
      // A strike is spent even if dodged or blocked. Pools persist.
      h.spent=e.model!==4;
    }
    if (done) {
      e.attacking=false;
      e.lift=0;
      e.leap=-1;
      e.cool=cooldowns[e.model] ?? 1.65;
      e.recovery=recovery[e.model] ?? .24;
      t.hazards.splice(i,1);
    }
  }
}

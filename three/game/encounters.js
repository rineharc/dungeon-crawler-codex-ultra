import { cell, closestOnSegment, lerp, offset, roomAt, sq } from './course.js';
import { Foe } from './guardians.js';

const meleeModels = [1,2,3,5,6,0];
const rangedModels = [4,7,8,9,0];

// Preserve the marker order and place Chronos at the last available melee
// spawn on the main path. Weekly maps get the same models with classic rules.
export function populate(t, weekly) {
  const {markers,rooms,seed}=t.map;
  const tutorial=rooms.length===5;
  const exit=markers.find(m => m.kind==='exit').room;
  t.advanced=!tutorial && !weekly;
  let melee=0, ranged=0, keeper;
  for (const [i,m] of markers.entries()) {
    if (m.kind==='start') t.player=t.point(i);
    if (m.kind==='switch') t.total++;
    if (m.kind!=='melee' && m.kind!=='ranged') continue;
    const foe=new Foe(t.point(i),m.kind==='ranged');
    t.foes.push(foe);
    if (tutorial) continue;
    foe.model=foe.ranged ? rangedModels[ranged++%rangedModels.length] : meleeModels[melee++%meleeModels.length];
    if (!foe.ranged && m.room<=exit) keeper=foe;
  }
  if (keeper) keeper.model=10;
  if (!t.advanced) return;
  // Objects are part of offline play only. Do not add markers to the map or
  // change its canonical hash, gate indices or weekly objective split stream.
  function fits(p) {
    const c=cell(p);
    for (let x=c.x-1; x<=c.x+1; x++)
      for (let y=c.y-1; y<=c.y+1; y++)
        if (!t.floor.has(x+','+y)) return false;
    return t.points.every(point => sq(point,p)>=20);
  }
  for (let i=1; i<rooms.length && t.objects.length<10; i++) {
    const side=((i^seed)&1)===0 ? 1 : -1;
    for (let n=0; n<16; n++) {
      const x=(n%2===0 ? side : -side)*(n<8 ? 2 : 3);
      const y=(n%4<2 ? 1 : -1)*(n%8<4 ? 2 : 3);
      const p=offset(t.center(i),{x,y},2);
      if (!fits(p)) continue;
      t.objects.push(new Encounter(11+t.objects.length,p));
      break;
    }
  }
  addPacks(t);
  for (const foe of t.foes) {
    foe.delay=foe.profile.delay;
    foe.hp=foe.maxHp=foe.profile.hp;
  }
}

// Start on the east side and walk around a square of floor tiles.
// The wider rings cover cramped corners beside a chest or the starting room.
function ring(r) {
  const offsets=[];
  for (let y=0;y<r;y++) offsets.push({x:r,y});
  for (let x=r;x>-r;x--) offsets.push({x,y:r});
  for (let y=r;y>-r;y--) offsets.push({x:-r,y});
  for (let x=-r;x<r;x++) offsets.push({x,y:-r});
  for (let y=-r;y<0;y++) offsets.push({x:r,y});
  return offsets;
}
const rings=[2,3,4].map(ring);
const coveringRange=16;

function flank(t,leader,center,occupied,side,door) {
  for (const ring of rings) {
    let best, nearest=Infinity;
    for (let n=0;n<ring.length;n++) {
      const i=(Math.floor(side*ring.length)+n)%ring.length;
      const pos=offset(leader.pos,ring[i],2);
      if (Math.abs(pos.x-center.x)>8 || Math.abs(pos.y-center.y)>8 ||
          !t.clear(pos) || sq(pos,t.player)<=coveringRange**2 || occupied.some(q=>sq(pos,q)<16) ||
          !t.visible(leader.pos,pos)) continue;
      const spot={pos,side:i/ring.length};
      if (!door) return spot;
      // Cover the approach from the nearest clear firing angle. Some entrances
      // turn a corner, so keep a safe fallback beside the leader.
      best??=spot;
      const d=sq(pos,door);
      if (d<nearest && t.visible(pos,door)) {
        best=spot;
        nearest=d;
      }
    }
    if (best) return best;
  }
}

function addPacks(t) {
  const {seed,rooms,joins}=t.map;
  const occupied=[...t.points,...t.objects.map(o=>o.pos)];
  const counts=rooms.map(()=>0);
  const spawns=t.foes.map(leader=>{
    const room=roomAt(t.map,leader.pos);
    counts[room]++;
    return {room,leader};
  });
  for (const [i,{room,leader}] of spawns.entries()) {
    const solo=counts[room]===1;
    const center=t.center(room);
    const entry=joins.find(j=>j.b===room);
    const door=entry && lerp(center,t.center(entry.a),15/26);
    const pack=leader.pack={target:null};
    let side=((seed+5*i)&15)/16;
    for (let slot=0;slot<(solo?2:1);slot++) {
      const ranged=slot===0 ? !leader.ranged : leader.ranged;
      const spot=flank(t,leader,center,occupied,side,ranged && door);
      if (!spot) break;
      const ally=new Foe(spot.pos,ranged);
      // A lone guardian gets a specialist of the opposite type and a
      // Sentinel or Warden. Keep Chronos and Reflect on original spawns.
      if (solo && slot===0) {
        const models=ranged ? [4,7,8] : [1,2,6];
        ally.model=models[((seed+i)>>>0)%models.length];
        if (ranged) ally.openingRange=coveringRange;
      }
      ally.pack=pack;
      ally.cool=.45*(slot+1);
      occupied.push(spot.pos);
      t.foes.push(ally);
      side=spot.side+.5;
    }
  }
}

const hints = [
  'Open chest  /  +2 life', 'Release the spirits', 'Step on the plate', 'Trap  /  Keep clear',
  'Turn sun obelisk', null, 'Stop time', 'Cleanse portal',
  null, 'Restore health'
];

class Encounter {
  constructor(id,pos) {
    this.id=id;
    this.pos=pos;
    this.used=false;
    this.warning=0;
    this.manual=![13,14,16].includes(id);
  }

  hint(action) {
    if (this.id===16) return action+' through the barricade';
    if (this.id===19) return 'Trade '+action+' for skill';
    return this.warning>0 ? 'Move off the dial!' : hints[this.id-11];
  }
}

function notify(t,message,cue='hint',p=t.player) {
  t.reward=message;
  t.effect?.(cue,p);
  t.reward=null;
}

export function interact(t,dt,use,dashFrom) {
  t.nearby=null;
  const action=t.hero.dashName;
  for (const item of t.objects) {
    if (item.used) continue;
    const {id,pos}=item;
    // Blink can cross a breakable barricade in one step. Traps, plates
    // and other interactions only see the actual landing position.
    const contact=id===16 && dashFrom ? closestOnSegment(pos,dashFrom,t.player) : t.player;
    const d=sq(contact,pos);
    // A triggered dial runs to completion even if the player leaves the room.
    if (id===14 && item.warning>0) {
      item.warning=Math.max(0,item.warning-dt);
      if (!item.warning) {
        if (d<1.6) t.hit();
        item.used=true;
        if (!t.hp) return;
        notify(t,'Trap spent','shatter',pos);
        continue;
      }
    }
    if (d>5 || !t.visible(contact,pos)) continue;
    t.nearby=item;
    if (item.manual && !use) continue;
    let reward;
    switch (id) {
      case 11:
        if (t.hp===t.maxHealth) return notify(t,'Life already full');
        t.hp=Math.min(t.maxHealth,t.hp+2);
        reward='Treasure chest   /   Life restored';
        break;
      case 12:
        t.ward=4;
        reward='Ancestral ward   /   4 seconds of protection';
        break;
      case 13:
        if (d>1) continue;
        t.recharge=t.skillRecharge=0;
        reward='Pressure plate   /   '+action+' and skill ready';
        break;
      case 14:
        if (d<1.44 && !item.warning) {
          item.warning=.85;
          t.effect?.('warning',pos);
        }
        continue;
      case 15:
        for (const foe of t.foes)
          if (foe.hp>0 && sq(foe.pos,pos)<144 && t.visible(pos,foe.pos)) t.damage(foe,2);
        reward='Solar flare   /   Nearby foes struck';
        break;
      case 16:
        if (!dashFrom || d>1.6) continue;
        t.recharge=0;
        reward='Barricade broken   /   '+action+' ready';
        break;
      case 17:
        t.stasis=4;
        reward='Hourglass   /   Time stopped for enemies';
        break;
      case 18:
        for (let i=t.shots.length-1; i>=0; i--)
          if (t.shots[i].hostile && sq(t.shots[i].pos,pos)<144) t.shots.splice(i,1);
        for (const foe of t.foes)
          if (foe.hp>0 && roomAt(t.map,foe.pos)===roomAt(t.map,pos)) t.damage(foe,foe.hp);
        reward='Portal cleansed   /   Chamber cleared';
        break;
      case 19:
        if (t.recharge>0) return notify(t,action+' must be ready');
        if (t.skillRecharge<=0) return notify(t,'Skill already ready');
        t.recharge=t.cooldown;
        t.skillRecharge=0;
        reward='Merchant   /   '+action+' traded for skill';
        break;
      case 20:
        if (t.hp===t.maxHealth) return notify(t,'Life already full');
        t.hp=t.maxHealth;
        reward='Restoration   /   Life fully restored';
        break;
    }
    item.used=true;
    t.nearby=null;
    notify(t,reward,id===16 ? 'shatter' : 'upgrade',pos);
  }
}

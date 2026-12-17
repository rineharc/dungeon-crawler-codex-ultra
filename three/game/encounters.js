import { cell, offset, roomAt, sq } from './course.js';
import { Foe } from './guardians.js';

const meleeModels = [1,2,3,5,6,0];
const rangedModels = [4,7,8,9,0];
const delays = [0,.72,.88,.95,.86,.68,.91,1.06,.94,.82,.8];
const health = [0,4,3,5,4,3,4,4,4,4,5];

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
  for (const foe of t.foes) {
    if (!foe.model) continue;
    foe.delay=delays[foe.model];
    foe.hp=foe.maxHp=health[foe.model];
  }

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
}

const hints = [
  'Open chest  /  +2 life', 'Release the spirits', 'Step on the plate', 'Trap  /  Keep clear',
  'Turn sun obelisk', 'Dash through the barricade', 'Stop time', 'Cleanse portal',
  'Trade dash for skill', 'Restore health'
];

class Encounter {
  constructor(id,pos) {
    this.id=id;
    this.pos=pos;
    this.used=false;
    this.warning=0;
    this.manual=![13,14,16].includes(id);
  }

  get hint() {
    return this.warning>0 ? 'Move off the dial!' : hints[this.id-11];
  }
}

function notify(t,message,cue='hint',p=t.player) {
  t.reward=message;
  t.effect?.(cue,p);
  t.reward=null;
}

export function interact(t,dt,use,dashing) {
  t.nearby=null;
  for (const item of t.objects) {
    if (item.used) continue;
    const {id,pos}=item;
    const d=sq(t.player,pos);
    // A triggered dial runs to completion even if the player leaves the room.
    if (id===14 && item.warning>0) {
      item.warning=Math.max(0,item.warning-dt);
      if (!item.warning) {
        if (d<1.6) t.hit();
        item.used=true;
        notify(t,'Trap spent','shatter',pos);
        continue;
      }
    }
    if (d>5 || !t.visible(t.player,pos)) continue;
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
        reward='Pressure plate   /   Dash and skill ready';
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
        if (!dashing || d>1.6) continue;
        t.recharge=0;
        reward='Barricade broken   /   Dash ready';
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
        if (t.recharge>0) return notify(t,'Dash must be ready');
        if (t.skillRecharge<=0) return notify(t,'Skill already ready');
        t.recharge=t.cooldown;
        t.skillRecharge=0;
        reward='Merchant   /   Dash traded for skill';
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

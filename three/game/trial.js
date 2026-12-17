import { Course, diff, dot, offset, scale, sq, turn, unit, zero } from './course.js';
import { cancelAttack, updateFoe, updateHazards } from './guardians.js';
import { interact, populate } from './encounters.js';

export { cell, roomAt, route } from './course.js';

function loadout(name,color,attack,attackCue,interval,skill,skillCue,duration,description,prism) {
  const model=name.toLowerCase();
  return Object.freeze({
    name,model,color,attack,attackCue,interval,skill,skillCue,duration,cooldown:6,description,prism,
    bestKey(rules,hash) {
      return 'best.'+rules+'.'+hash+(model==='mage' ? '' : '.'+model);
    }
  });
}

export const heroes=Object.freeze([
  loadout('Mage','86E7EB','Moonbolt','bolt',.265,'Nova','nova',.52,
    'Blast nearby foes and clear shots.','Bolts pierce enemies'),
  loadout('Warrior','FFA387','Cleave','cleave',.48,'Aegis','ward',1.6,
    'Block all damage for 1.6 seconds.','Cleave in a full circle'),
  loadout('Archer','D2E990','Quickshot','arrow',.23,'Volley','volley',.55,
    'Fan out seven piercing arrows.','Arrows pierce enemies')
]);

const sweepEdge=Math.cos(80*Math.PI/180);

// A Trial is independent of rendering and the wall clock. The host supplies
// elapsed milliseconds for the score and the weekly objective proof.
export class Trial extends Course {
  static maxHealth=6;
  static speed=5.5;
  static dashTime=.19;

  constructor(catalog,map,character='mage',weekly=false) {
    super(catalog,map);
    this.hero=heroes.find(h=>h.model===character || h===character);
    if (!this.hero) throw new Error('Unknown hero');
    this.events=[];
    this.foes=[];
    this.objects=[];
    this.shots=[];
    this.hazards=[];
    this.effect=this.impact=null;
    this.nearby=this.reward=null;
    this.facing={x:0,y:1};
    this.dashVector=zero;
    this.maxHealth=this.hp=Trial.maxHealth;
    this.offer=this.near=-1;
    this.ms=this.switches=this.total=this.focus=0;
    this.swift=this.pierce=this.won=false;
    this.dash=this.recharge=this.cast=this.hurt=this.power=this.skillRecharge=0;
    this.rooted=this.slow=this.ward=this.stasis=0;
    populate(this,weekly);
  }

  get cooldown() { return this.swift ? 1.35 : 2.35; }
  get ended() { return this.won || this.hp<=0; }
  get upgraded() { return this.swift || this.pierce; }
  get protected() { return this.ward>0 || this.dash>0 || (this.hero.model==='warrior' && this.power>0); }

  choose(fast) {
    if (this.offer<0 || this.ended) return;
    this.used[this.offer]=true;
    this.swift=fast;
    this.pierce=!fast;
    this.offer=-1;
    this.effect?.('upgrade',this.player);
  }

  // Subdivide long frames, preserving held attacks but consuming taps once.
  // The host still counts real time while the blessing chooser is open.
  stepFrame(dt,elapsed,input={}) {
    if (this.ended) return;
    this.ms=Math.trunc(elapsed);
    let left=Math.min(dt,.15);
    while (left>1e-10 && !this.ended && this.offer<0) {
      const step=Math.min(left,1/60);
      this.step(step,elapsed,input);
      left-=step;
      if (input.dash || input.use || input.skill) input={...input,dash:false,use:false,skill:false};
    }
  }

  step(dt,elapsed,input={}) {
    if (this.ended) return;
    this.ms=Math.trunc(elapsed);
    this.ward=Math.max(0,this.ward-dt);
    this.recharge=Math.max(0,this.recharge-dt);
    this.cast=Math.max(0,this.cast-dt);
    this.power=Math.max(0,this.power-dt);
    this.skillRecharge=Math.max(0,this.skillRecharge-dt);
    this.hurt=Math.max(0,this.hurt-dt);
    this.rooted=Math.max(0,this.rooted-dt);

    const move=input.move ?? zero;
    const direction=unit(move);
    let aim=unit(input.aim ?? zero);
    if (aim===zero && (input.fire || (input.skill && this.hero.model==='archer'))) {
      let best=this.advanced && this.hero.model!=='warrior' ? 10**2 : 16**2;
      for (const foe of this.foes) {
        const d=sq(foe.pos,this.player);
        if (foe.hp>0 && !foe.hidden && d<best && this.visible(this.player,foe.pos)) {
          best=d;
          aim=unit(diff(foe.pos,this.player));
        }
      }
    }
    if (aim!==zero) this.facing=aim;
    else if (direction!==zero) this.facing=direction;

    if (input.dash && !this.recharge) {
      this.dashVector=direction===zero ? this.facing : direction;
      this.rooted=0;
      this.dash=Trial.dashTime;
      this.recharge=this.cooldown;
      this.effect?.('dash',this.player);
    }
    const burst=Math.min(dt,this.dash);
    const speed=this.rooted>0 ? 0 : this.slow>0 && !this.stasis ? Trial.speed*.55 : Trial.speed;
    const walk=scale(sq(move)>1 ? direction : move,(dt-burst)*speed);
    this.player=this.move(this.player,offset(walk,this.dashVector,burst*25));
    this.dash-=burst;

    if (input.skill && !this.skillRecharge) {
      this.power=this.hero.duration;
      this.skillRecharge=this.hero.cooldown;
      if (this.hero.model==='mage') this.pulse(5.5,true);
      if (this.hero.model==='archer')
        for (let i=-3; i<=3; i++) this.fire(turn(this.facing,i*10),true);
      this.effect?.(this.hero.skillCue,this.player);
    }
    if (input.fire && !this.cast) {
      this.cast=this.hero.interval;
      if (this.hero.model==='warrior') this.pulse(3.4,this.pierce);
      else this.fire(this.facing,this.pierce);
      this.effect?.(this.hero.attackCue,this.player);
    }

    this.stasis=Math.max(0,this.stasis-dt);
    for (const foe of this.foes) if (foe.hp>0) updateFoe(this,foe,dt);
    if (this.advanced) updateHazards(this,dt);
    for (let i=this.shots.length-1; i>=0; i--) {
      const shot=this.shots[i];
      if (!(shot.hostile && this.stasis>0) && !this.advance(shot,dt)) this.shots.splice(i,1);
    }
    if (this.hp>0) this.objectives(dt,input.use,burst>0);
  }

  objectives(dt,use,dashing) {
    this.near=-1;
    for (let i=0; i<this.used.length; i++) {
      if (this.used[i]) continue;
      const {kind}=this.map.markers[i];
      if (kind!=='switch' && kind!=='upgrade' && kind!=='heal' && kind!=='exit') continue;
      const p=this.point(i);
      if (sq(p,this.player)>4 || !this.visible(this.player,p)) continue;
      if (kind==='exit' && this.switches===this.total) {
        this.won=true;
        this.events.push({kind,id:'exit',atMs:this.ms});
        this.effect?.('finish',p);
        return;
      }
      if (kind==='heal' && this.hp<this.maxHealth) {
        this.hp=Math.min(this.hp+2,this.maxHealth);
        this.used[i]=true;
        this.effect?.('upgrade',p);
      }
      if (kind==='switch' || (kind==='upgrade' && !this.upgraded)) this.near=i;
    }
    interact(this,dt,use && this.near<0,dashing);
    if (this.ended || !use || this.near<0) return;
    if (this.map.markers[this.near].kind==='upgrade') this.offer=this.near;
    else {
      this.used[this.near]=true;
      this.switches++;
      this.events.push({kind:'switch',id:String(this.near),atMs:this.ms});
      this.effect?.('switch',this.point(this.near));
    }
    this.near=-1;
  }

  hit() {
    if (this.protected || this.hurt>0 || this.hp<=0) return false;
    this.hp--;
    this.hurt=.9;
    this.effect?.(this.hp===0 ? 'fall' : 'hurt',this.player);
    return true;
  }

  damage(foe,amount,heroHit=false) {
    const critical=this.advanced && heroHit && ++this.focus===4;
    if (critical) {
      this.focus=0;
      amount++;
    }
    foe.hp=Math.max(0,foe.hp-amount);
    foe.hurt=.16;
    if (this.advanced) {
      if (!foe.hp) cancelAttack(this,foe);
      this.impact?.(foe,amount,critical);
    }
    this.effect?.(foe.hp===0 ? 'shatter' : 'spark',foe.pos);
  }

  pulse(radius,fullCircle) {
    const reached=p=>{
      const d=diff(p,this.player);
      return sq(d)<=radius*radius && (fullCircle || sq(d)<.01 || dot(this.facing,unit(d))>=sweepEdge)
        && this.visible(this.player,p);
    };
    for (const e of this.foes)
      if (e.hp>0 && !e.hidden && reached(e.pos)) this.damage(e,2,true);
    for (let i=this.shots.length-1; i>=0; i--)
      if (this.shots[i].hostile && reached(this.shots[i].pos)) this.shots.splice(i,1);
  }

  fire(direction,through) {
    this.shots.push({
      pos:this.player, velocity:scale(direction,this.hero.model==='archer' ? 29 : 22),
      life:.8, hostile:false, hit:through ? new Set() : null
    });
  }

  advance(s,dt) {
    s.life-=dt;
    if (s.life<0) return false;
    const steps=Math.max(1,Math.ceil(Math.sqrt(sq(s.velocity))*dt/.2));
    for (let i=0; i<steps; i++) {
      s.pos=offset(s.pos,s.velocity,dt/steps);
      if (!this.clear(s.pos,.12)) return false;
      if (s.hostile) {
        if (sq(s.pos,this.player)<.56) {
          this.hit();
          return false;
        }
        continue;
      }
      for (const e of this.foes) {
        if (e.hp<=0 || e.hidden || sq(s.pos,e.pos)>(e.minion ? .35 : .75) || s.hit?.has(e)) continue;
        if (e.shield) {
          s.hostile=true;
          s.reflectedBy=e;
          s.velocity=scale(unit(s.velocity),-9);
          s.life=1.65;
          s.hit=null;
          this.effect?.('reflect',e.pos);
          return true;
        }
        this.damage(e,1,true);
        if (!s.hit) return false;
        s.hit.add(e);
      }
    }
    return true;
  }
}

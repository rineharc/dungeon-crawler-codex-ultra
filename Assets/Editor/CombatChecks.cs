using System;
using System.Collections.Generic;
using System.Linq;
using Starfall;
using UnityEditor;
using UnityEngine;

// Run with -executeMethod CombatChecks.Run. Keep the generated stats, walls,
// seals and attack logic, and isolate one enemy on the entrance's open paving.
public static class CombatChecks
{
    static void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidOperationException("Combat check failed: "+detail);
    }

    sealed class Duel
    {
        public readonly Trial t;
        public readonly Trial.Foe enemy;
        public readonly int hz;
        int frame;

        public Duel(Catalog c,Map map,int id,int hz=60,Hero hero=null,bool weekly=false,bool ranged=false)
        {
            this.hz=hz;
            t=new Trial(c,map,hero,weekly);
            enemy=t.foes.First(e=>e.model==id && (id!=0 || e.ranged==ranged));
            foreach (var e in t.foes) if (e!=enemy) e.hp=0;
            enemy.pos=id==0 ? Vector2.zero : new Vector2(6,0);
            t.player=enemy.pos+Vector2.down*(t.advanced || enemy.ranged ? 4 : 1.6f);
            Check(t.Clear(enemy.pos) && t.Clear(t.player) && t.Visible(enemy.pos,t.player),"duel lane");
        }

        public void Step(int frames=1,Command command=default)
        {
            for (int i=0;i<frames;i++) t.Step(1f/hz,++frame*1000/hz,command);
        }

        public Trial.Hazard Warn()
        {
            Step();
            Check(t.advanced && t.hazards.Count==(enemy.model==5 ? 2 : 1),"warning count for "+enemy.model);
            var h=t.hazards[0];
            Check(h.owner==enemy && h.age<0 && h.delay>0 && h.duration>0 && enemy.wind>0,
                "attack started without windup "+enemy.model);
            return h;
        }
    }

    [MenuItem("Starfall/Test enemy combat")]
    public static void Run()
    {
        var c=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
        var map=Dungeon.Generate(c,42);
        var lesson=Dungeon.Tutorial(c);
        Classic(new Duel(c,lesson,0));
        Classic(new Duel(c,lesson,0,ranged:true));
        for (int id=1;id<=10;id++)
        {
            Classic(new Duel(c,map,id,weekly:true));
            foreach (int hz in new[]{30,60}) Ability(new Duel(c,map,id,hz));
            Locked(new Duel(c,map,id));
        }
        Aim(new Duel(c,map,10));
        Aim(new Duel(c,map,10,weekly:true));
        foreach (var hero in Hero.All) Critical(new Duel(c,map,10,hero:hero));
        Critical(new Duel(c,map,10,weekly:true));
        Critical(new Duel(c,lesson,0));
        foreach (int id in new[]{3,4,7,10}) Cover(new Duel(c,map,id));
        Escape(new Duel(c,map,4));
        Root(new Duel(c,map,7));
        Prism(new Duel(c,map,9));
        Protection(new Duel(c,map,3,hero:Hero.Warrior));
        AvoidRoot(new Duel(c,map,7),true);
        AvoidRoot(new Duel(c,map,7),false);
        Interrupt(new Duel(c,map,4));
        Debug.Log("STARFALL COMBAT PASS: 10 abilities at 30 and 60 Hz, cover, protection, focus, weekly and First Light");
    }

    static void Classic(Duel d)
    {
        var t=d.t;
        var e=d.enemy;
        Check(!t.advanced && e.Delay==(e.ranged ? .86f : .48f),"classic timing "+e.model);
        d.Step();
        Check(e.wind==e.Delay && t.hp==Trial.MaxHealth,"classic windup "+e.model);
        int missiles=0;
        for (int i=0;i<2*d.hz && t.hp==Trial.MaxHealth;i++)
        {
            d.Step();
            missiles=Math.Max(missiles,t.shots.Count);
            Check(t.hazards.Count==0 && !e.hidden && !e.shield && e.lift==0,"ability in classic combat "+e.model);
        }
        Check(missiles==(e.ranged ? 1 : 0) && t.hp==Trial.MaxHealth-1 &&
            !t.foes.Any(f=>f.minion && f.hp>0),"classic strike "+e.model);
    }

    static void Ability(Duel d)
    {
        var t=d.t;
        var e=d.enemy;
        int id=e.model;
        string label=$"model {id} at {d.hz} Hz";
        Vector2 start=e.pos;
        var h=d.Warn();
        float age=h.age,wind=e.wind;
        var frozen=e.pos;
        t.stasis=.25f;
        d.Step(d.hz/6);
        Check(h.age==age && e.wind==wind && e.pos==frozen,label+" advanced in stasis");

        bool hidden=false,shield=false,root=false,slow=false,paused=false;
        var aim=h.dir;
        float lift=0,travel=0;
        for (int i=0;i<d.hz*8 && t.hazards.Contains(h);i++)
        {
            shield|=e.shield;
            root|=t.rooted>0;
            lift=Mathf.Max(lift,e.lift);
            travel=Mathf.Max(travel,Vector2.Distance(start,e.pos));
            if (h.age<0)
                Check(t.hp==Trial.MaxHealth && !t.foes.Any(f=>f.minion && f.hp>0),label+" premature impact");
            else if (!paused)
            {
                paused=true;
                var before=(h.age,h.pos,h.dir,e.pos,e.lift);
                t.stasis=.25f;
                d.Step(d.hz/6);
                Check(before==(h.age,h.pos,h.dir,e.pos,e.lift),label+" active hazard moved in stasis");
            }
            if (e.hidden && !hidden)
            {
                hidden=true;
                d.Step(1,new Command { skill=true });
                Check(e.hp==e.maxHp && t.focus==0,"Nova targeted hidden assassin");
            }
            if (t.slow>0 && !slow)
            {
                slow=true;
                var p=t.player;
                d.Step(1,new Command { move=Vector2.left });
                Check(Mathf.Abs((p.x-t.player.x)*d.hz-Trial.Speed*.55f)<.001f,"time field movement");
            }
            d.Step();
            if (id==10 && t.hazards.Contains(h)) Check(t.hp==Trial.MaxHealth,"early time field eruption");
            Check(t.Clear(e.pos),label+" entered a wall");
        }
        Check(paused && !t.hazards.Contains(h) && !e.hidden && !e.shield && e.lift==0 && t.slow==0,
            label+" failed to recover");
        int damage=Trial.MaxHealth-t.hp;
        Check(id==4 ? damage>=2 : damage==(id==5 ? 0 : 1),label+" stationary player damage "+damage);
        switch (id)
        {
            case 1: Check(travel>2,"lion did not pounce"); break;
            case 2: Check(hidden && travel>3,"assassin did not disappear and ambush"); break;
            case 3: Check(h.radius>=4 && h.width>0 && h.pos==start,"shockwave geometry"); break;
            case 4: Check(h.pos==t.player && h.duration>1,"toxic pool targeting"); break;
            case 5:
                var brood=t.foes.Where(f=>f.minion && f.hp>0).ToArray();
                Check(brood.Length==2 && brood.All(f=>f.model==5 && f.hp==1 && t.Clear(f.pos)) &&
                    brood[0].pos!=brood[1].pos,"scarab hatchlings");
                t.ward=6;
                d.Step(d.hz*5);
                Check(t.foes.Count(f=>f.minion)==2 && t.hazards.Count==0,"unbounded scarab brood");
                break;
            case 6: Check(lift>.1f && travel>2,"Valkyrie did not fly and land"); break;
            case 7: Check(root,"brambles did not root"); break;
            case 8: Check(Vector2.Distance(start,h.pos)>4 && h.width>1,"tide did not advance"); break;
            case 9: Check(shield && Vector2.Dot(aim,h.dir)<0,"prism shield or rotating beam"); break;
            case 10: Check(slow,"time field did not slow"); break;
        }
    }

    static void Locked(Duel d)
    {
        var t=d.t;
        var join=t.map.joins[t.map.gates[0].join];
        var axis=(t.Center(join.b)-t.Center(join.a)).normalized;
        d.enemy.pos=t.gates[0]-axis*2;
        t.player=t.gates[0]+axis*2;
        Check(!t.Visible(d.enemy.pos,t.player),"locked gate sightline");
        int hp=d.enemy.hp;
        for (int i=0;i<d.hz;i++)
        {
            d.Step(1,new Command { aim=-axis,fire=i==0,skill=i==0 });
            Check(t.hazards.Count==0 && t.hp==Trial.MaxHealth && d.enemy.hp==hp && t.focus==0 &&
                Vector2.Dot(d.enemy.pos-t.gates[0],axis)<0,
                "attack crossed seal "+d.enemy.model);
        }
    }

    static void Cover(Duel d)
    {
        var t=d.t;
        // Round the central pillar in the quay after aim locks. Remain inside
        // the indicated radius so only line of sight can prevent the hit.
        d.enemy.pos=new Vector2(4,0);
        t.player=new Vector2(.75f,4);
        Check(t.Visible(d.enemy.pos,t.player),"quay sightline");
        var h=d.Warn();
        d.Step(15,new Command { move=Vector2.left });
        Check(h.age<0 && t.Clear(t.player) && !t.Visible(h.origin,t.player) &&
            Vector2.Distance(h.pos,t.player)<h.radius,"missing cover inside warning "+d.enemy.model);
        for (int i=0;i<5*d.hz && t.hazards.Contains(h);i++)
        {
            d.Step();
            Check(t.hp==Trial.MaxHealth && t.slow==0 && t.rooted==0,"attack penetrated cover "+d.enemy.model);
        }
        Check(!t.hazards.Contains(h),"attack stuck behind cover");
    }

    static void Escape(Duel d)
    {
        var h=d.Warn();
        var target=h.pos;
        d.Step(d.hz,new Command { move=Vector2.left });
        Check(h.pos==target && Vector2.Distance(d.t.player,target)>h.radius,"toxic pool tracked player");
        d.Step(Mathf.CeilToInt(h.duration*d.hz));
        Check(d.t.hp==Trial.MaxHealth,"toxic pool hit outside warning");
    }

    static void Root(Duel d)
    {
        d.Warn();
        var t=d.t;
        for (int i=0;i<2*d.hz && t.rooted==0;i++) d.Step();
        var start=t.player;
        d.Step(2,new Command { move=Vector2.left });
        Check(t.rooted>0 && t.player==start,"walked through root");
        d.Step(1,new Command { move=Vector2.left,dash=true });
        Check(t.rooted==0 && t.player.x<start.x && t.dash>0,"dash did not break root");
    }

    static void Prism(Duel d)
    {
        var t=d.t;
        var e=d.enemy;
        d.Warn();
        for (int i=0;i<2*d.hz && !e.shield;i++) d.Step();
        Check(e.shield,"prism shield activation");
        int hp=e.hp;
        d.Step(1,new Command { fire=true });
        d.Step(12);
        Check(e.hp==hp && t.focus==0 && t.shots.Any(s=>s.hostile && s.velocity.y<0),"shield failed to reflect");
        d.Step(1,new Command { skill=true });
        Check(e.hp<hp && t.focus==1,"shield stopped Nova");
    }

    static void Protection(Duel d)
    {
        var h=d.Warn();
        d.Step(Mathf.FloorToInt(h.delay*d.hz)-2);
        d.Step(1,new Command { skill=true });
        d.Step(Mathf.CeilToInt((h.duration+.1f)*d.hz));
        Check(d.t.hp==Trial.MaxHealth,"Aegis failed against shockwave");
    }

    static void AvoidRoot(Duel d,bool dash)
    {
        var h=d.Warn();
        for (int i=0;i<d.hz*2 && h.age<-1f/d.hz;i++) d.Step();
        if (!dash) d.t.ward=1;
        d.Step(1,new Command { dash=dash,move=Vector2.up });
        Check(h.age>=0 && Vector2.Distance(d.t.player,h.pos)<h.radius && d.t.rooted==0 &&
            d.t.hp==Trial.MaxHealth,"brambles bypassed "+(dash ? "dash" : "ward"));
    }

    static void Interrupt(Duel d)
    {
        var h=d.Warn();
        d.Step(1,new Command { skill=true,fire=true });
        d.Step(d.hz/2,new Command { fire=true });
        Check(d.enemy.hp==0 && !d.t.hazards.Contains(h) && d.enemy.wind<=0,"dead caster kept warning");
        d.Step(d.hz);
        Check(d.t.hp==Trial.MaxHealth,"cancelled hazard dealt damage");
    }

    static void Aim(Duel d)
    {
        // The eastern lane of the quay is open for the full twelve units.
        var t=d.t;
        t.stasis=3;
        t.player=new Vector2(6,-6);
        d.enemy.pos=new Vector2(6,6);
        t.facing=Vector2.left;
        Check(t.Visible(t.player,d.enemy.pos),"aim lane");
        d.Step(1,new Command { fire=true });
        Check(t.facing==(t.advanced ? Vector2.left : Vector2.up),"assisted aim distance");
        t.shots.Clear();
        t.cast=0;
        int before=d.enemy.hp;
        d.Step(1,new Command { fire=true,aim=Vector2.up });
        d.Step(d.hz);
        Check(d.enemy.hp==before-1,"manual projectile range");
    }

    static void Critical(Duel d)
    {
        var t=d.t;
        var e=d.enemy;
        bool melee=t.hero==Hero.Warrior;
        int damage=melee ? 2 : 1;
        e.hp=e.maxHp=20;
        t.player=e.pos+Vector2.down*2;
        t.stasis=4;
        var hits=new List<(int amount,bool crit)>();
        t.impact=(foe,amount,crit)=>
        {
            Check(foe==e,"unexpected impact target");
            hits.Add((amount,crit));
        };
        for (int n=1;n<=5;n++)
        {
            int hp=e.hp;
            d.Step(1,new Command { fire=true });
            d.Step(Mathf.CeilToInt(t.hero.interval*d.hz));
            bool crit=t.advanced && n==4;
            int expected=damage+(crit ? 1 : 0);
            Check(hp-e.hp==expected && t.focus==(t.advanced ? n%4 : 0),
                "critical sequence "+t.hero.name+" hit "+n);
            Check(t.advanced ? hits.Count==n && hits[n-1]==(expected,crit) : hits.Count==0,
                "damage and impact feedback disagree");
        }
    }
}

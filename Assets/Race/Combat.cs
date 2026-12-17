using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public sealed partial class Trial
    {
        public bool advanced { get; private set; }
        public readonly List<Hazard> hazards=new();
        public float rooted,slow;
        public int focus;
        public Action<Foe,int,bool> impact;

        // One source of truth for the warning, contact and animation. A negative
        // age is the tell. The target locks when the warning first appears.
        public sealed class Hazard
        {
            public Foe owner;
            public Vector2 origin,pos,dir;
            public float age,delay,duration,radius,width,length;
            internal bool spent;
        }

        static Vector2 Turn(Vector2 v,float degrees)
        {
            float angle=degrees*Deg2Rad;
            return new Vector2(v.x*Cos(angle)-v.y*Sin(angle),v.x*Sin(angle)+v.y*Cos(angle));
        }

        // Scan the whole lane, including the destination. Dash, walk and jump
        // use the same footprint. A narrow beam only needs projectile clearance.
        float Reach(Vector2 origin,Vector2 direction,float range,float clearance=.43f)
        {
            int n=Max(1,CeilToInt(range/.16f));
            for (int i=1;i<=n;i++)
                if (!Clear(origin+direction*(i*range/n),clearance)) return (i-1)*range/n;
            return range;
        }

        void GuardianAI(Foe e,float dt)
        {
            if (e.attacking) return;
            e.recovery=Max(0,e.recovery-dt);
            if (e.recovery>0) return;
            var delta=player-e.pos;
            float distance=delta.magnitude;
            bool sees=distance<(e.ranged || e.model==10 ? 13 : 11) && Visible(e.pos,player);
            if (sees)
            {
                e.lastSeen=player;
                e.memory=1.4f;
            }
            else
            {
                e.memory-=dt;
                if (e.memory<=0) return;
                delta=e.lastSeen-e.pos;
                distance=delta.magnitude;
                if (distance<.35f) return;
            }
            if (distance>.01f) e.facing=delta/distance;
            float range=e.model switch {
                1=>6.9f, 2=>7.6f, 3=>5.6f, 4=>10, 5=>7.3f, 6=>8.2f,
                7=>9.7f, 8=>10.5f, 9=>8.7f, 10=>9.5f, _=>0
            };
            if (sees && e.cool<=0 && distance<=range && Cast(e,distance)) return;

            // Shooters circle when in range, fall back when crowded. The
            // Assassin flanks between attacks. Heavy guardians keep advancing.
            float speed=e.model switch { 2=>4.45f, 3=>2.45f, 6=>4, 10=>2.7f, _=>e.ranged ? 1.8f : 3.7f };
            var step=e.facing;
            if (sees && distance<range*.8f && (e.ranged || e.model==2))
            {
                step=Turn(e.facing,e.model%2==0 ? 90 : -90);
                if (distance<3.6f) step=(step*.45f-e.facing).normalized;
                if (!Clear(e.pos+step*.65f)) step=-step;
            }
            else if (sees && distance<1.5f) return;
            e.WalkTo(Move(e.pos,step*(speed*dt)));
        }

        bool Cast(Foe e,float distance)
        {
            Hazard Start(Vector2 p,float radius,float duration)
            {
                var h=new Hazard { owner=e, origin=e.pos, pos=p, dir=e.facing, age=-e.Delay,
                    delay=e.Delay, radius=radius, duration=duration };
                hazards.Add(h);
                return h;
            }
            bool Site(Vector2 p) => Clear(p) && Visible(e.pos,p) && Visible(player,p);
            switch (e.model)
            {
                case 1:
                {
                    float reach=Reach(e.pos,e.facing,Min(7.5f,distance+.6f));
                    if (reach<distance-.8f) return false;
                    var h=Start(e.pos,0,.31f);
                    h.width=1;
                    h.length=reach;
                    break;
                }
                case 2:
                {
                    var behind=player-facing*1.35f;
                    if (!Site(behind)) behind=player+Turn(facing,90)*1.25f;
                    if (!Site(behind)) behind=player-Turn(facing,90)*1.25f;
                    if (!Site(behind)) behind=player;
                    Start(behind,1.9f,.19f);
                    break;
                }
                case 3:
                    Start(e.pos,6.4f,.91f).width=.48f;
                    break;
                case 4:
                    Start(player,1.85f,2.85f);
                    break;
                case 5:
                {
                    // Each large Scarab has a single brood. Hatchlings never
                    // reproduce, so a long run cannot grow the roster forever.
                    int before=hazards.Count;
                    for (int side=-1;side<=1;side+=2)
                    {
                        var p=e.pos+Turn(e.facing,side*50)*1.55f;
                        if (!Site(p)) p=e.pos+Turn(e.facing,side*105)*1.25f;
                        if (Site(p)) Start(p,.77f,.2f);
                    }
                    if (hazards.Count==before) Start(e.pos,.77f,.2f);
                    break;
                }
                case 6:
                {
                    if (Reach(e.pos,e.facing,distance)<distance-.02f) return false;
                    Start(player,2.16f,.24f);
                    break;
                }
                case 7:
                    Start(player,1.66f,.62f);
                    break;
                case 8:
                {
                    float length=Reach(e.pos,e.facing,12,.12f);
                    var h=Start(e.pos,.58f,Max(.2f,length/8.7f));
                    h.width=2.28f;
                    h.length=length;
                    break;
                }
                case 9:
                {
                    var h=Start(e.pos,0,1.5f);
                    h.dir=Turn(e.facing,-30);
                    h.width=.46f;
                    h.length=Reach(h.origin,h.dir,10,.12f);
                    break;
                }
                case 10:
                    Start(player,3.25f,1.3f);
                    break;
                default: return false;
            }
            e.attacking=true;
            e.wind=e.Delay;
            effect?.Invoke("warning",e.pos);
            return true;
        }

        void CancelAttack(Foe foe)
        {
            for (int i=hazards.Count-1;i>=0;i--)
                if (hazards[i].owner==foe) hazards.RemoveAt(i);
            foe.attacking=foe.shield=foe.hidden=false;
            foe.wind=foe.lift=0;
            foe.leap=-1;
            if (foe.model==10) slow=0;
        }

        void UpdateHazards(float dt)
        {
            slow=0;
            for (int i=hazards.Count-1;i>=0;i--)
            {
                var h=hazards[i];
                var e=h.owner;
                float previous=h.age;
                h.age+=dt;
                e.wind=Max(0,-h.age);
                if (h.age<0)
                {
                    float progress=Clamp01(1+h.age/h.delay);
                    if (e.model==2)
                    {
                        e.hidden=progress>.13f && progress<.72f;
                        if (progress>=.62f && Clear(h.pos) && Visible(h.origin,h.pos))
                        {
                            e.pos=h.pos;
                            if (player!=e.pos) e.facing=(player-e.pos).normalized;
                        }
                    }
                    if (e.model==6)
                    {
                        e.lift=Sin(PI*progress)*2.5f;
                        var p=Vector2.Lerp(h.origin,h.pos,SmoothStep(0,1,progress));
                        if (Clear(p) && Visible(h.origin,p)) e.pos=p;
                    }
                    continue;
                }
                if (previous<0) e.hidden=false;
                bool done=h.age>=h.duration;
                float fraction=Clamp01(h.age/h.duration);
                bool inside=(player-h.pos).sqrMagnitude<=h.radius*h.radius;
                bool contact=false;
                switch (e.model)
                {
                    case 1:
                    {
                        var start=h.pos;
                        var next=h.origin+h.dir*(fraction*h.length);
                        if (!Clear(next) || !Visible(start,next)) { done=true; break; }
                        e.pos=h.pos=next;
                        e.leap=fraction;
                        e.lift=Sin(fraction*PI)*.68f;
                        float travel=Clamp(Vector2.Dot(player-start,h.dir),0,(next-start).magnitude);
                        contact=(player-start-h.dir*travel).sqrMagnitude<=h.width*h.width;
                        break;
                    }
                    case 2:
                        contact=inside && e.pos==h.pos;
                        break;
                    case 3:
                        contact=Abs((player-h.pos).magnitude-fraction*h.radius)<=h.width;
                        break;
                    case 4: case 7:
                        contact=inside;
                        break;
                    case 5:
                        if (previous<0 && Clear(h.pos) && Visible(h.origin,h.pos))
                        {
                            foes.Add(new Foe { model=5, hp=1, maxHp=1, pos=h.pos, facing=h.dir,
                                minion=true, cool=.48f, delay=.53f });
                            e.summoned=true;
                        }
                        break;
                    case 6:
                        e.lift=0;
                        if (Clear(h.pos) && Visible(h.origin,h.pos)) e.pos=h.pos;
                        contact=inside && e.pos==h.pos;
                        break;
                    case 8:
                    {
                        h.pos=h.origin+h.dir*(fraction*h.length);
                        var delta=player-h.pos;
                        contact=Abs(Vector2.Dot(delta,h.dir))<=h.radius &&
                            Abs(delta.x*h.dir.y-delta.y*h.dir.x)<=h.width;
                        break;
                    }
                    case 9:
                    {
                        e.shield=!done;
                        h.dir=Turn(e.facing,-30+h.age*80);
                        h.length=Reach(h.origin,h.dir,10,.12f);
                        float along=Clamp(Vector2.Dot(player-h.origin,h.dir),0,h.length);
                        contact=(player-h.origin-h.dir*along).sqrMagnitude<=h.width*h.width;
                        break;
                    }
                    case 10:
                        if (!done && inside && !Protected && Visible(h.origin,player) && Visible(h.pos,player)) slow=h.duration-h.age;
                        contact=done && inside;
                        break;
                }
                if (contact && !h.spent && Visible(h.origin,player) && Visible(h.pos,player))
                {
                    bool hit=Hit();
                    if (hit && e.model==7) rooted=.95f;
                    // One contact per strike even when dodged or blocked.
                    // The pool remains dangerous while the hero stands in it.
                    h.spent=e.model!=4;
                }
                if (!done) continue;
                e.attacking=false;
                e.lift=0;
                e.leap=-1;
                e.cool=e.model switch { 1=>1.55f, 2=>2.15f, 5=>.88f, 6=>1.85f, 10=>1.3f, _=>1.65f };
                e.recovery=e.model switch { 1=>.72f, 2=>.5f, 3=>.65f, 6=>.66f, _=>.24f };
                hazards.RemoveAt(i);
            }
        }
    }
}

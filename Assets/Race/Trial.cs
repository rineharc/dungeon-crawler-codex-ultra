using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    [Serializable] public class Split
    {
        public string kind, id;
        public int atMs;
    }

    public struct Command
    {
        public Vector2 move, aim;
        public bool dash, fire, use, skill;
    }

    // The simulation is independent of scene objects. The clock is supplied by the host.
    public sealed partial class Trial
    {
        public const int MaxHealth = 6;
        public const float Speed = 5.5f, DashTime = .19f;
        public readonly Hero hero;
        public float Cooldown => swift ? 1.35f : 2.35f;
        public readonly Map map;
        public readonly bool[] used;
        public readonly Vector2[] gates;
        readonly bool[] horizontal;
        public readonly HashSet<Vector2Int> floor = new HashSet<Vector2Int>();
        public readonly List<Split> events = new List<Split>();
        public readonly List<Foe> foes = new List<Foe>();
        public readonly List<Shot> shots = new List<Shot>();
        public Action<string, Vector2> effect;
        public bool swift, pierce, won;
        public Vector2 player, facing = Vector2.up, dashVector;
        public int hp = MaxHealth, offer = -1, near = -1, ms, switches, total;
        public float dash, recharge, cast, hurt, power, skillRecharge;
        public bool Ended => won || hp <= 0;
        public bool Upgraded => swift || pierce;

        public sealed class Foe
        {
            public Vector2 pos, facing = Vector2.down;
            public bool ranged;
            public int hp, maxHp, model;
            public bool minion, hidden, shield;
            public float lift;
            // Several physics steps can precede a single rendered frame. A tiny
            // last step may not move at all. Count only real ground travel.
            internal float walked, leap=-1;
            internal Vector2 heading;
            internal void WalkTo(Vector2 next)
            {
                Vector2 step=next-pos;
                if (next!=pos)
                {
                    float length=step.magnitude;
                    walked+=length;
                    heading=step/length;
                }
                pos=next;
            }
            internal bool attacking, summoned;
            internal float recovery, memory;
            internal Vector2 lastSeen;
            internal float delay;
            public float wind, cool, hurt;
            public float Delay => delay>0 ? delay : ranged ? .86f : .48f;
        }

        public sealed class Shot
        {
            public const float PlayerLifetime = .8f;
            public Vector2 pos, velocity;
            public float life;
            public bool hostile;
            public HashSet<Foe> hit;
        }

        public Vector2 Center(int i) => new Vector2(map.rooms[i].x, map.rooms[i].y) * 26;
        public Vector2 Point(int i)
        {
            var m = map.markers[i];
            return Center(m.room) + new Vector2(m.x, m.y) * 2;
        }
        public static Vector2Int Cell(Vector2 p) => Vector2Int.RoundToInt(p * .5f);
        public static int RoomAt(Map m, Vector2 p)
        {
            Vector2Int c = Vector2Int.RoundToInt(p / 26);
            for (int i = 0; i < m.rooms.Length; i++)
                if (m.rooms[i].x == c.x && m.rooms[i].y == c.y) return i;
            return -1;
        }

        public Trial(Catalog catalog, Map layout, Hero character=null, bool weekly=false)
        {
            hero = character ?? Hero.Mage;
            map = layout;
            used = new bool[map.markers.Length];
            for (int i = 0; i < map.rooms.Length; i++)
            for (int y = -6; y <= 6; y++)
            for (int x = -6; x <= 6; x++)
                if (Dungeon.Walkable(catalog, map, i, x, y))
                    floor.Add(Cell(Center(i)) + new Vector2Int(x, y));
            gates = new Vector2[map.gates.Length];
            horizontal = new bool[gates.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                Join j = map.joins[map.gates[i].join];
                gates[i] = (Center(j.a) + Center(j.b)) * .5f;
                horizontal[i] = Center(j.a).x == Center(j.b).x;
            }
            for (int i = 0; i < used.Length; i++)
            {
                string kind = map.markers[i].kind;
                if (kind == "start") player = Point(i);
                if (kind == "switch") total++;
                if (kind == "ranged" || kind == "melee")
                    foes.Add(new Foe { pos = Point(i), ranged = kind == "ranged", hp = kind == "ranged" ? 2 : 3 });
            }
            Populate(weekly);
            foreach (var e in foes) e.maxHp=e.hp;
        }

        public bool Open(int gate)
        {
            foreach (int i in map.gates[gate].switches) if (!used[i]) return false;
            return true;
        }
        public int LockFor(int marker)
        {
            for (int g = 0; g < gates.Length; g++)
                if (Array.IndexOf(map.gates[g].switches, marker) >= 0) return g;
            return -1;
        }

        public bool Clear(Vector2 p, float r = .43f)
        {
            // A square footprint makes diagonal corner cuts impossible. Room edges
            // without matching ports are removed from floor by the catalog.
            if (!floor.Contains(Cell(p + new Vector2(r,r))) ||
                !floor.Contains(Cell(p + new Vector2(r,-r))) ||
                !floor.Contains(Cell(p + new Vector2(-r,r))) ||
                !floor.Contains(Cell(p - new Vector2(r,r)))) return false;
            for (int i = 0; i < gates.Length; i++)
            {
                var d = p - gates[i];
                float x = Mathf.Abs(horizontal[i] ? d.x : d.y);
                float y = Mathf.Abs(horizontal[i] ? d.y : d.x);
                if (x <= 3 + r && y <= .2f + r && !Open(i)) return false;
            }
            return true;
        }

        Vector2 Move(Vector2 p, Vector2 v)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(v.magnitude / .17f));
            v /= steps;
            for (int i = 0; i < steps; i++)
            {
                if (Clear(new Vector2(p.x + v.x, p.y))) p.x += v.x;
                if (Clear(new Vector2(p.x, p.y + v.y))) p.y += v.y;
            }
            return p;
        }

        public bool Visible(Vector2 a, Vector2 b)
        {
            int n = Mathf.CeilToInt((a - b).magnitude / .25f);
            for (int i = 1; i <= n; i++) if (!Clear(Vector2.Lerp(a,b,(float)i/n), .12f)) return false;
            return true;
        }

        public void Choose(bool fast)
        {
            if (offer < 0 || Ended) return;
            used[offer] = true;
            swift = fast;
            pierce = !fast;
            offer = -1;
            effect?.Invoke("upgrade", player);
        }

        // Small steps keep fast bolts and dashes solid even on slow phones.
        internal void StepFrame(float dt,int elapsed,Command input)
        {
            for (float remaining=Mathf.Min(dt,.15f); remaining>0 && !Ended && offer<0;)
            {
                float step=Mathf.Min(remaining,1/60f);
                Step(step,elapsed,input);
                remaining-=step;
                input.dash=input.use=input.skill=false;
            }
        }

        public void Step(float dt, int time, Command input)
        {
            if (Ended) return;
            ms = time;
            ward=Mathf.Max(0,ward-dt);
            recharge = Mathf.Max(0, recharge - dt);
            cast = Mathf.Max(0, cast - dt);
            power = Mathf.Max(0, power - dt);
            skillRecharge = Mathf.Max(0, skillRecharge - dt);
            hurt = Mathf.Max(0, hurt - dt);
            rooted=Mathf.Max(0,rooted-dt);
            var move = Vector2.ClampMagnitude(input.move, 1);
            var aim = input.aim.normalized;
            if ((input.fire || (input.skill && hero == Hero.Archer)) && aim == Vector2.zero)
            {
                // Advance into the encounter before locking on automatically.
                // Explicit aim keeps the projectile's full travel distance.
                float best=advanced && hero!=Hero.Warrior ? 10 : 16;
                foreach (var foe in foes)
                {
                    Vector2 d = foe.pos-player;
                    float dist = d.magnitude;
                    if (foe.hp > 0 && !foe.hidden && dist < best && Visible(player,foe.pos))
                    {
                        best = dist;
                        aim = d.normalized;
                    }
                }
            }
            if (aim != Vector2.zero) facing = aim;
            else if (move != Vector2.zero) facing = move.normalized;

            if (input.dash && recharge <= 0)
            {
                dashVector = move == Vector2.zero ? facing : move.normalized;
                rooted=0;
                dash = DashTime;
                recharge = Cooldown;
                effect?.Invoke("dash", player);
            }
            float burst = Mathf.Min(dt, dash);
            float speed=rooted>0 ? 0 : slow>0 && stasis<=0 ? Speed*.55f : Speed;
            player = Move(player, move * ((dt - burst) * speed) + dashVector * (burst * 25));
            dash -= burst;
            if (input.skill && skillRecharge<=0)
            {
                power=hero.duration;
                skillRecharge=hero.cooldown;
                if (hero==Hero.Mage) Pulse(Hero.NovaRadius,true);
                else if (hero==Hero.Archer)
                {
                    for (int i=-3;i<=3;i++)
                    {
                        float a=i*10*Mathf.Deg2Rad;
                        Fire(facing*Mathf.Cos(a)+new Vector2(-facing.y,facing.x)*Mathf.Sin(a),true);
                    }
                }
                effect?.Invoke(hero.skillCue,player);
            }
            if (input.fire && cast<=0)
            {
                cast=hero.interval;
                if (hero==Hero.Warrior) Pulse(Hero.SweepRadius,pierce);
                else Fire(facing,pierce);
                effect?.Invoke(hero.attackCue,player);
            }
            stasis=Mathf.Max(0,stasis-dt);
            foreach (var e in foes) if (e.hp>0)
            {
                if (stasis<=0) UpdateFoe(e,dt);
                else e.hurt=Mathf.Max(0,e.hurt-dt);
            }
            if (advanced && stasis<=0) UpdateHazards(dt);
            else slow=0;
            for (int i = shots.Count - 1; i >= 0; i--)
                if ((!shots[i].hostile || stasis<=0) && !Advance(shots[i], dt)) shots.RemoveAt(i);
            if (hp <= 0) return;

            near = -1;
            for (int i = 0; i < used.Length; i++)
            {
                if (used[i]) continue;
                string k = map.markers[i].kind;
                if (k != "switch" && k != "upgrade" && k != "heal" && k != "exit") continue;
                if ((Point(i)-player).sqrMagnitude > 4 || !Visible(player, Point(i))) continue;
                if (k == "exit" && switches == total)
                {
                    won = true;
                    events.Add(new Split {kind = k, id = "exit", atMs = ms});
                    effect?.Invoke("finish", Point(i));
                    return;
                }
                if (k == "heal" && hp < MaxHealth)
                {
                    hp = Mathf.Min(hp + 2, MaxHealth);
                    used[i] = true;
                    effect?.Invoke("upgrade", Point(i));
                }
                if (k == "switch" || (k == "upgrade" && !Upgraded)) near = i;
            }
            Interact(dt,input.use && near<0,burst>0);
            if (Ended || !input.use || near < 0) return;
            if (map.markers[near].kind == "upgrade") offer = near;
            else
            {
                used[near] = true;
                switches++;
                events.Add(new Split {kind = "switch", id = near.ToString(), atMs = ms});
                effect?.Invoke("switch", Point(near));
            }
            near = -1;
        }

        void Fire(Vector2 direction,bool through)
        {
            shots.Add(new Shot {pos=player,velocity=direction*(hero==Hero.Archer ? 29 : 22),
                life=Shot.PlayerLifetime,hit=through ? new HashSet<Foe>() : null});
        }

        void Damage(Foe foe,int amount,bool heroHit=false)
        {
            bool critical=false;
            if (advanced && heroHit && ++focus==4)
            {
                focus=0;
                critical=true;
                amount++;
            }
            foe.hp=Mathf.Max(0,foe.hp-amount);
            foe.hurt=.16f;
            if (advanced)
            {
                if (foe.hp==0) CancelAttack(foe);
                impact?.Invoke(foe,amount,critical);
            }
            effect?.Invoke(foe.hp==0 ? "shatter" : "spark",foe.pos);
        }

        // Area attacks check the same walls and closed seals as projectiles.
        void Pulse(float radius,bool fullCircle)
        {
            float edge=Mathf.Cos(Hero.SweepDegrees*.5f*Mathf.Deg2Rad);
            bool Reached(Vector2 p)
            {
                Vector2 delta=p-player;
                return delta.sqrMagnitude<=radius*radius &&
                    (fullCircle || delta.sqrMagnitude<.01f || Vector2.Dot(facing,delta.normalized)>=edge)
                    && Visible(player,p);
            }
            foreach (var e in foes)
                if (e.hp>0 && !e.hidden && Reached(e.pos)) Damage(e,2,true);
            for (int i=shots.Count-1;i>=0;i--)
                if (shots[i].hostile && Reached(shots[i].pos)) shots.RemoveAt(i);
        }

        bool Protected => ward>0 || dash>0 || (hero==Hero.Warrior && power>0);
        bool Hit()
        {
            if (Protected || hurt>0 || hp<=0) return false;
            hp--;
            hurt = .9f;
            effect?.Invoke(hp == 0 ? "fall" : "hurt", player);
            return true;
        }

        void UpdateFoe(Foe e, float dt)
        {
            e.hurt = Mathf.Max(0, e.hurt - dt);
            e.cool -= dt;
            if (advanced && e.model!=0 && !e.minion && (!e.summoned || e.attacking))
            {
                GuardianAI(e,dt);
                return;
            }
            Vector2 delta = player - e.pos;
            float dist = delta.magnitude;
            if (e.wind > 0)
            {
                e.wind -= dt;
                if (e.wind <= 0)
                {
                    if (e.ranged)
                        shots.Add(new Shot {pos = e.pos, velocity = e.facing * 9, life = 2, hostile = true});
                    else if (dist <= 2.45f && Visible(e.pos,player)) Hit();
                    e.cool = e.ranged ? 1.65f : .92f;
                }
            }
            else if (dist < (e.ranged ? 14 : 11))
            {
                e.facing = delta.normalized;
                if (dist <= (e.ranged ? 13 : 1.95f) && e.cool <= 0 && Visible(e.pos, player))
                {
                    e.wind = e.Delay;
                    effect?.Invoke("warning", e.pos);
                }
                else if (dist > (e.ranged ? 7 : 1.3f))
                {
                    e.WalkTo(Move(e.pos,e.facing*((e.ranged ? 1.8f : 3.7f)*dt)));
                }
            }
        }

        bool Advance(Shot s,float dt)
        {
            if ((s.life -= dt) < 0) return false;
            int steps = Mathf.Max(1,Mathf.CeilToInt(s.velocity.magnitude * dt / .2f));
            for (int i = 0; i < steps; i++)
            {
                s.pos += s.velocity * (dt / steps);
                if (!Clear(s.pos,.12f)) return false;
                if (s.hostile)
                {
                    if ((s.pos-player).sqrMagnitude < .56f) { Hit(); return false; }
                }
                else foreach (var e in foes)
                {
                    if (e.hp<=0 || e.hidden || (s.pos-e.pos).sqrMagnitude>(e.minion ? .35f : .75f) ||
                        (s.hit!=null && !s.hit.Add(e))) continue;
                    if (e.shield)
                    {
                        s.hostile=true;
                        s.velocity=-s.velocity.normalized*9;
                        s.life=1.65f;
                        s.hit=null;
                        effect?.Invoke("reflect",e.pos);
                        return true;
                    }
                    Damage(e,1,true);
                    if (s.hit == null) return false;
                }
            }
            return true;
        }
    }
}

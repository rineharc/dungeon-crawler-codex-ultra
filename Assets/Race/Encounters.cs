using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public sealed partial class Trial
    {
        // Retain the course's spawn positions and melee/ranged distribution.
        // First Light teaches the original Sentinel and Warden. Zero in the
        // rotation brings them back alongside the new guardians on longer runs.
        static readonly int[] Close={1,2,3,5,6,0}, Distant={4,7,8,9,0};

        void Populate(bool weekly)
        {
            if (map.rooms.Length==5) return;
            int exit=Array.Find(map.markers,m=>m.kind=="exit").room;
            int close=0,distant=0;
            Foe keeper=null;
            foreach (var foe in foes)
            {
                foe.model=foe.ranged ? Distant[distant++%Distant.Length] : Close[close++%Close.Length];
                if (!foe.ranged && RoomAt(map,foe.pos)<=exit) keeper=foe;
            }
            // Some exit tiles are quiet. Use the last melee position along
            // the main path in that case, never a spawn in a side branch.
            if (keeper!=null) keeper.model=10;
            if (weekly) return;
            advanced=true;
            foreach (var e in foes)
            {
                e.delay=e.model switch {
                    1=>.72f, 2=>.88f, 3=>.95f, 4=>.86f, 5=>.68f, 6=>.91f,
                    7=>1.06f, 8=>.94f, 9=>.82f, 10=>.8f, _=>0
                };
                e.hp=e.model switch {
                    3 or 10=>5, 1 or 4 or 6 or 7 or 8 or 9=>4, _=>e.hp
                };
            }
            // The local encounters are derived from the map without mutating
            // the shared generator, weekly rules, marker IDs or split stream.
            bool Fits(Vector2 p)
            {
                var cell=Cell(p);
                for (int x=-1;x<=1;x++)
                for (int y=-1;y<=1;y++)
                    if (!floor.Contains(cell+new Vector2Int(x,y))) return false;
                return true;
            }
            for (int room=1;room<map.rooms.Length && objects.Count<10;room++)
            {
                int id=11+objects.Count;
                var center=Center(room);
                int side=((room^map.seed)&1)==0 ? 1 : -1;
                for (int n=0;n<16;n++)
                {
                    int x=(n%2==0 ? side : -side)*(n<8 ? 2 : 3);
                    int y=(n%4<2 ? 1 : -1)*(n%8<4 ? 2 : 3);
                    var p=center+new Vector2(x,y)*2;
                    if (!Fits(p)) continue;
                    bool free=true;
                    for(int j=0;j<used.Length;j++)
                        if ((Point(j)-p).sqrMagnitude<20) { free=false; break; }
                    if (!free) continue;
                    objects.Add(new Encounter(id,p));
                    break;
                }
            }
        }

        public sealed class Encounter
        {
            public readonly int id;
            public readonly Vector2 pos;
            public bool used;
            public float warning;
            public Encounter(int id,Vector2 pos) { this.id=id; this.pos=pos; }
            public string Hint => id switch {
                11=>"Open chest  /  +2 life", 12=>"Release the spirits", 13=>"Step on the plate",
                14=>warning>0 ? "Move off the dial!" : "Trap  /  Keep clear",
                15=>"Turn sun obelisk", 16=>"Dash through the barricade",
                17=>"Stop time", 18=>"Cleanse portal", 19=>"Trade dash for skill",
                20=>"Restore health", _=>""
            };
            public bool Manual => id!=13 && id!=14 && id!=16;
        }

        public readonly List<Encounter> objects=new();
        public Encounter nearby;
        public string reward;
        public float stasis,ward;

        void Interact(float dt,bool use,bool dashing)
        {
            nearby=null;
            foreach (var item in objects)
            {
                if (item.used) continue;
                float d=(item.pos-player).sqrMagnitude;
                if (item.id==14 && item.warning>0)
                {
                    item.warning=Mathf.Max(0,item.warning-dt);
                    if (item.warning==0)
                    {
                        if (d<1.6f) Hit();
                        item.used=true;
                        reward="Trap spent";
                        effect?.Invoke("shatter",item.pos);
                        reward=null;
                        continue;
                    }
                }
                if (d>5 || !Visible(player,item.pos)) continue;
                nearby=item;
                if (item.Manual && !use) continue;
                switch (item.id)
                {
                    case 11:
                        if (hp==MaxHealth) { Notify("Life already full"); return; }
                        hp=Mathf.Min(MaxHealth,hp+2);
                        reward="Treasure chest   /   Life restored";
                        break;
                    case 12:
                        ward=4;
                        reward="Ancestral ward   /   4 seconds of protection";
                        break;
                    case 13:
                        if (d>1) continue;
                        recharge=skillRecharge=0;
                        reward="Pressure plate   /   Dash and skill ready";
                        break;
                    case 14:
                        if (d<1.44f && item.warning==0)
                        {
                            item.warning=.85f;
                            effect?.Invoke("warning",item.pos);
                        }
                        continue;
                    case 15:
                        foreach (var e in foes)
                            if (e.hp>0 && (e.pos-item.pos).sqrMagnitude<144 && Visible(item.pos,e.pos)) Damage(e,2);
                        reward="Solar flare   /   Nearby foes struck";
                        break;
                    case 16:
                        if (!dashing || d>1.6f) continue;
                        recharge=0;
                        reward="Barricade broken   /   Dash ready";
                        break;
                    case 17:
                        stasis=4;
                        reward="Hourglass   /   Time stopped for enemies";
                        break;
                    case 18:
                        shots.RemoveAll(s=>s.hostile && (s.pos-item.pos).sqrMagnitude<144);
                        foreach (var e in foes)
                            if (e.hp>0 && RoomAt(map,e.pos)==RoomAt(map,item.pos)) Damage(e,e.hp);
                        reward="Portal cleansed   /   Chamber cleared";
                        break;
                    case 19:
                        if (recharge>0 || skillRecharge<=0) { Notify(recharge>0 ? "Dash must be ready" : "Skill already ready"); return; }
                        recharge=Cooldown;
                        skillRecharge=0;
                        reward="Merchant   /   Dash traded for skill";
                        break;
                    case 20:
                        if (hp==MaxHealth) { Notify("Life already full"); return; }
                        hp=MaxHealth;
                        reward="Restoration   /   Life fully restored";
                        break;
                }
                item.used=true;
                nearby=null;
                effect?.Invoke(item.id==16 ? "shatter" : "upgrade",item.pos);
                reward=null;
            }
        }

        void Notify(string message)
        {
            reward=message;
            effect?.Invoke("hint",player);
            reward=null;
        }
    }
}

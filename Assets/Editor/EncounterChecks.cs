using System;
using System.Collections.Generic;
using System.Linq;
using Starfall;
using UnityEditor;
using UnityEngine;

// Run with -executeMethod EncounterChecks.Run. The checks drive the same commands
// and fixed-step simulation as play, without requiring a scene or a renderer.
public static class EncounterChecks
{
    static void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidOperationException("Encounter check failed: "+detail);
    }

    [MenuItem("Starfall/Test encounters")]
    public static void Run()
    {
        var catalog=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
        var lesson=new Trial(catalog,Dungeon.Tutorial(catalog));
        Check(lesson.objects.Count==0 && lesson.foes.Count==2 &&
            lesson.foes.TrueForAll(e=>e.model==0 && OriginalStats(e)),"First Light roster");

        foreach (int seed in new[]{42,0,-756})
        {
            var map=Dungeon.Generate(catalog,seed);
            string original=Dungeon.Json(map);
            var local=new Trial(catalog,map);
            var weekly=new Trial(catalog,map,weekly:true);
            Check(weekly.objects.Count==0 && local.floor.SetEquals(weekly.floor) &&
                local.gates.SequenceEqual(weekly.gates),$"seed {seed} weekly course");
            CheckRoster(local,weekly);
            CheckPlacement(local,new Trial(catalog,map,Hero.Archer));
            if (seed==42)
            {
                foreach (var item in local.objects) Exercise(new Trial(catalog,map),item.id);
                Exercise(new Trial(catalog,map),14,true);
            }
            Check(original==Dungeon.Json(map),$"seed {seed} changed the shared map");
        }
        Debug.Log("STARFALL ENCOUNTERS PASS: 10 interactions, 10 new foes, reachable placements, weekly and First Light");
    }

    static bool OriginalStats(Trial.Foe e) => e.hp==(e.ranged ? 2 : 3) && e.Delay==(e.ranged ? .86f : .48f);

    static void CheckRoster(Trial local,Trial weekly)
    {
        var map=local.map;
        int n=0;
        for (int i=0;i<map.markers.Length;i++)
        {
            string kind=map.markers[i].kind;
            if (kind!="melee" && kind!="ranged") continue;
            var foe=local.foes[n];
            var race=weekly.foes[n++];
            Check(foe.pos==local.Point(i) && foe.ranged==(kind=="ranged") &&
                foe.pos==race.pos && foe.ranged==race.ranged && OriginalStats(race),
                $"seed {map.seed} changed spawn or weekly stats at marker {i}");
        }
        Check(n==local.foes.Count && n==weekly.foes.Count,"extra foes");
        if (map.seed!=42) return;
        Check(local.foes.Select(e=>e.model).Distinct().OrderBy(id=>id).SequenceEqual(Enumerable.Range(0,11)),
            "seed 42 roster including original guardians");
        var keeper=local.foes.Single(e=>e.model==10);
        int exit=Array.Find(map.markers,m=>m.kind=="exit").room;
        Check(!keeper.ranged && keeper.hp==5 && keeper.Delay==.8f && Trial.RoomAt(map,keeper.pos)==exit,
            "Chronos guards the seed 42 exit");
    }

    static void CheckPlacement(Trial t,Trial replay)
    {
        Check(t.objects.Count==10 && replay.objects.Count==10,$"seed {t.map.seed} missing encounters");
        // Check reachability once the normal route has been unlocked.
        foreach (var gate in t.map.gates)
            foreach (int marker in gate.switches) t.used[marker]=true;
        var rooms=new HashSet<int>();
        for (int i=0;i<t.objects.Count;i++)
        {
            var item=t.objects[i];
            var pos=item.pos;
            string label=$"seed {t.map.seed} encounter {item.id}";
            Check(item.id==11+i && replay.objects[i].id==item.id && replay.objects[i].pos==pos,label+" repeatability");
            int room=Trial.RoomAt(t.map,pos);
            Check(room>0 && rooms.Add(room) && Route.Path(t,t.player,pos)!=null,label+" unreachable or duplicated");
            // Clear with a radius over one tile half-width tests only the four
            // corners. Check the centre and cardinal neighbours independently.
            for (int x=-1;x<=1;x++)
            for (int y=-1;y<=1;y++)
                Check(t.Clear(pos+new Vector2(x,y)*2),label+" intersects masonry");
            for (int j=0;j<t.used.Length;j++)
                Check((pos-t.Point(j)).sqrMagnitude>=20,label+" crowds a marker");
        }
    }

    static void Exercise(Trial t,int id,bool dodge=false)
    {
        var item=t.objects.Single(o=>o.id==id);
        var p=item.pos;
        var distant=t.player;
        t.foes.Clear();
        int tick=0,activations=0,hints=0,warnings=0;
        t.effect=(cue,at)=>
        {
            if (cue=="hint" && !string.IsNullOrEmpty(t.reward)) hints++;
            if (at!=p) return;
            if (cue=="warning") warnings++;
            if (cue==(id==14 || id==16 ? "shatter" : "upgrade")) activations++;
        };
        void Step(int frames=1,Command command=default)
        {
            for (int i=0;i<frames;i++) t.Step(1/60f,++tick*1000/60,command);
        }
        void Use() => Step(1,new Command { use=true });
        Trial.Shot Shot(Vector2 pos,bool hostile)
        {
            var shot=new Trial.Shot { pos=pos,velocity=Vector2.right,life=2,hostile=hostile };
            t.shots.Add(shot);
            return shot;
        }
        Trial.Foe Target(Vector2 pos)
        {
            var foe=new Trial.Foe { pos=pos,hp=3,cool=10 };
            t.foes.Add(foe);
            return foe;
        }

        t.player=p-Vector2.up*1.8f;
        Step();
        Check(t.nearby==item && !item.used && !string.IsNullOrEmpty(item.Hint),$"{id} approach");
        switch (id)
        {
            case 11:
            case 20:
                Use();
                Check(!item.used && hints==1,$"{id} spent at full health");
                t.hp=1;
                Use();
                Check(t.hp==(id==11 ? 3 : Trial.MaxHealth),$"{id} healing");
                break;
            case 12:
                Use();
                Check(t.ward==4 && t.hurt==0,"ward confused with damage flash");
                Step(230);
                Shot(t.player,true);
                Step();
                Check(t.hp==Trial.MaxHealth && t.shots.Count==0,"ward failed to absorb hostile shot");
                Step(12);
                Shot(t.player,true);
                Step();
                Check(t.ward==0 && t.hp==Trial.MaxHealth-1,"ward expiry");
                break;
            case 13:
                t.recharge=t.skillRecharge=3;
                Step(10,new Command { move=Vector2.up });
                Check(t.recharge==0 && t.skillRecharge==0,"plate reset");
                break;
            case 14:
                Step(8,new Command { move=Vector2.up });
                Check(warnings==1 && item.warning>0 && !item.used && t.hp==Trial.MaxHealth,"trap telegraph");
                Step(20,new Command { move=dodge ? Vector2.down : Vector2.zero });
                Check(item.warning>0 && t.hp==Trial.MaxHealth,"early trap damage");
                Step(35);
                Check(item.warning==0 && t.hp==(dodge ? Trial.MaxHealth : Trial.MaxHealth-1),"trap damage or escape");
                break;
            case 15:
                var close=Target(p+Vector2.up);
                var far=Target(distant);
                Use();
                Check(close.hp==1 && far.hp==3,"obelisk area damage");
                break;
            case 16:
                Step(10,new Command { move=Vector2.up });
                Check(!item.used,"barricade broke without a dash");
                Step(1,new Command { move=Vector2.up,dash=true });
                Check(t.dash>0 && t.recharge==0,"barricade dash refund");
                break;
            case 17:
                Use();
                var frozen=Target(p+Vector2.up);
                var hostile=Shot(p,true);
                var friendly=Shot(t.player,false);
                Step(30);
                Check(frozen.pos==p+Vector2.up && hostile.pos==p && hostile.life==2 &&
                    friendly.pos.x>t.player.x,"hourglass freeze");
                Step(215);
                Check(t.stasis==0 && frozen.pos!=p+Vector2.up && hostile.pos!=p,"hourglass expiry");
                break;
            case 18:
                var here=Target(p+Vector2.up);
                var elsewhere=Target(distant);
                var localShot=Shot(p,true);
                var remoteShot=Shot(distant,true);
                var playerShot=Shot(t.player,false);
                Use();
                Check(here.hp==0 && elsewhere.hp==3 && !t.shots.Contains(localShot) &&
                    t.shots.Contains(remoteShot) && t.shots.Contains(playerShot),"portal cleanse scope");
                break;
            case 19:
                Use();
                t.skillRecharge=4;
                t.recharge=1;
                Use();
                Check(!item.used && hints==2 && t.skillRecharge>0,"merchant rejected trade");
                t.recharge=0;
                Use();
                Check(t.recharge==t.Cooldown && t.skillRecharge==0,"merchant exchange");
                break;
        }
        Use();
        Check(item.used && t.nearby==null && activations==1 && t.objects.Count(o=>o.used)==1,
            $"{id} activation count or prompt");
        Check(t.events.Count==0 && t.switches==0 && t.used.All(used=>!used) && t.offer<0,
            $"{id} interfered with objectives");
    }
}

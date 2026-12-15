using System;
using Starfall;
using UnityEditor;
using UnityEngine;

// Fixed 10 ms simulation steps. Use the tutorial's open central aisle for
// repeatable hits, keeping the actual floor, switches and gate collision.
public static class HeroChecks
{
    static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException("Hero check failed: "+detail);
    }

    [MenuItem("Starfall/Test hero combat")]
    public static void Run()
    {
        var catalog=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
        var map=Dungeon.Tutorial(catalog);
        var original=new Trial(catalog,map);
        Check(original.hero==Hero.Mage && Hero.Mage.BestKey("1","abc")=="best.1.abc","legacy mage default");
        Check(Hero.All.Length==3 && Hero.Warrior.BestKey("1","abc")=="best.1.abc.warrior" &&
            Hero.Archer.BestKey("1","abc")=="best.1.abc.archer","separate personal bests");

        Trial Arena(Hero hero)
        {
            var t=new Trial(catalog,map,hero);
            t.foes.Clear();
            t.player=t.Center(0);
            return t;
        }

        foreach (var hero in Hero.All)
        {
            var t=Arena(hero);
            Timing(t);
            var reset=new Trial(catalog,map,hero);
            Check(reset.hero==hero && reset.player==original.player && reset.hp==Trial.MaxHealth &&
                reset.ms==0 && !reset.Upgraded && reset.offer<0 && !reset.Open(0) && reset.switches==0 &&
                reset.cast==0 && reset.dash==0 && reset.recharge==0 && reset.hurt==0 &&
                reset.power==0 && reset.skillRecharge==0 && reset.shots.Count==0 && reset.events.Count==0 &&
                reset.foes.Count==original.foes.Count && !Array.Exists(reset.used,b=>b),hero.name+" retry");

            foreach (bool prism in new[]{false,true})
            {
                t=Arena(hero);
                if (prism) Bless(t,false);
                if (hero==Hero.Warrior) Cleave(t,prism);
                else Projectile(t,prism);
            }
        }
        Volley(Arena(Hero.Archer));
        Aegis(Arena(Hero.Warrior));
        Nova(Arena(Hero.Mage));
        Debug.Log("STARFALL HEROES PASS: 3 loadouts, movement, cooldowns, blessings, attacks, skills and resets");
    }

    static void Tick(Trial t, Command input=default) => t.Step(.01f,t.ms+10,input);

    static void Wait(Trial t,int ticks)
    {
        for (int i=0;i<ticks;i++) Tick(t);
    }

    static void Bless(Trial t,bool swift)
    {
        int i=Array.FindIndex(t.map.markers,m=>m.kind=="upgrade");
        t.player=t.Point(i);
        Tick(t,new Command{use=true});
        Check(t.offer==i,t.hero.name+" missing blessing");
        t.Choose(swift);
        t.Choose(!swift);
        Check(t.used[i] && t.offer<0 && t.swift==swift && t.pierce!=swift,t.hero.name+" exclusive blessing");
        t.player=t.Center(0);
    }

    static void Timing(Trial t)
    {
        string name=t.hero.name;
        Check(t.Cooldown==2.35f && !t.Upgraded,name+" base stats");
        Bless(t,true);
        var attack=new Command{aim=Vector2.right,move=Vector2.up,fire=true,skill=true};
        Tick(t,attack);
        Check(t.power==t.hero.duration && t.skillRecharge==6 && t.cast==t.hero.interval,name+" activation");
        Tick(t,attack);
        Check(t.cast<t.hero.interval && t.skillRecharge<6 && t.power<t.hero.duration,name+" cooldown guard");
        Check(Mathf.Abs((t.player-t.Center(0)).y-.02f*Trial.Speed)<.001f,name+" move while casting");
        Tick(t,new Command{move=Vector2.up,dash=true});
        Check(t.recharge==1.35f,name+" Windstep");
        Wait(t,19);
        Check(Mathf.Abs((t.player-t.Center(0)).y-(.02f*Trial.Speed+Trial.DashTime*25))<.001f,name+" dash range");
        Wait(t,150);
        Check(t.cast==0 && t.recharge==0 && t.power==0 && t.skillRecharge>0,name+" separate timers");
        Tick(t,attack);
        Check(t.power==0 && t.cast==t.hero.interval,name+" attack during skill cooldown");
        Wait(t,430);
        Check(t.skillRecharge==0,name+" skill expiration");
        Tick(t,attack);
        Check(t.skillRecharge==6 && t.power>0,name+" skill reuse");
    }

    // Targets at rest with no outgoing attacks during each short probe.
    static Trial.Foe Target(Trial t,float x,float y=0)
    {
        var foe=new Trial.Foe{pos=t.player+new Vector2(x,y),hp=4,ranged=true,cool=10};
        Check(t.Clear(foe.pos),"target in wall");
        t.foes.Add(foe);
        return foe;
    }

    static Trial.Shot Shot(Trial t,float x,float y=0,bool hostile=true)
    {
        var shot=new Trial.Shot{pos=t.player+new Vector2(x,y),life=2,hostile=hostile};
        t.shots.Add(shot);
        return shot;
    }

    static void Projectile(Trial t,bool prism)
    {
        var first=Target(t,3);
        var second=Target(t,5.5f);
        Tick(t,new Command{fire=true}); // Aim assist selects the nearer target.
        bool mage=t.hero==Hero.Mage;
        Check(t.shots.Count==1 && t.shots[0].velocity==Vector2.right*(mage ? 22 : 29) &&
            t.cast==(mage ? .265f : .23f),t.hero.name+" primary");
        Wait(t,29);
        Check(first.hp==3 && second.hp==(prism?3:4),t.hero.name+" single hit and Prism");
    }

    static void Cleave(Trial t,bool prism)
    {
        var front=Target(t,3);
        var inside=Target(t,.75f,2.5f);
        var outside=Target(t,.25f,-2.5f);
        var rear=Target(t,-2);
        var far=Target(t,3.7f);
        var incoming=Shot(t,1.5f);
        var behind=Shot(t,-1.5f);
        Tick(t,new Command{fire=true,aim=Vector2.right});
        Check(t.cast==.48f && front.hp==2 && inside.hp==2 && far.hp==4,"cleave reach");
        Check(outside.hp==(prism?2:4) && rear.hp==outside.hp,"cleave cone and Prism circle");
        Check(!t.shots.Contains(incoming) && t.shots.Contains(behind)!=prism &&
            t.shots.Count==(prism?0:1),"cleave deflection");
    }

    static void Volley(Trial t)
    {
        // Far enough apart from the neighbouring trajectories that only
        // the centre arrow can reach either target.
        var first=Target(t,5.4f);
        var second=Target(t,6.7f);
        Tick(t,new Command{skill=true});
        Check(t.shots.Count==7 && t.shots.TrueForAll(s=>s.hit!=null && s.velocity.x>0) &&
            t.shots.Exists(s=>s.velocity.y>14) && t.shots.Exists(s=>s.velocity.y< -14),"volley spread");
        Wait(t,26);
        Check(first.hp==3 && second.hp==3 && t.shots.Count==7,"volley pierces once per target without Prism");
        Shot(t,0);
        Tick(t);
        Check(t.hp==Trial.MaxHealth-1,"volley grants no shield");
    }

    static void Aegis(Trial t)
    {
        var melee=Target(t,1.5f);
        melee.ranged=false;
        melee.wind=.005f;
        Shot(t,0);
        Tick(t,new Command{skill=true});
        Check(t.hp==Trial.MaxHealth && t.hurt==0 && t.shots.Count==0 && melee.wind<=0,"Aegis blocks melee and shots");
        t.foes.Clear();
        Wait(t,155);
        Shot(t,0);
        Tick(t);
        Check(t.hp==Trial.MaxHealth && t.power>0,"Aegis duration");
        Wait(t,6);
        Shot(t,0);
        Tick(t);
        Check(t.power==0 && t.hp==Trial.MaxHealth-1,"Aegis expiry");
    }

    static void Nova(Trial t)
    {
        t.floor.Remove(Trial.Cell(t.player+Vector2.right*2));
        var screened=Target(t,4);
        var exposed=Target(t,-5);
        var distant=Target(t,-6);
        var blocked=Shot(t,4);
        var near=Shot(t,0,3);
        var far=Shot(t,0,6);
        var friendly=Shot(t,0,-2,false);
        Tick(t,new Command{skill=true});
        Check(screened.hp==4 && exposed.hp==2 && distant.hp==4,"Nova range and wall");
        Check(!t.shots.Contains(near) && t.shots.Contains(blocked) && t.shots.Contains(far) &&
            t.shots.Contains(friendly),"Nova clears only visible hostile shots in range");
        Shot(t,0);
        Tick(t);
        Check(t.hp==Trial.MaxHealth-1,"Nova grants no shield");
    }
}

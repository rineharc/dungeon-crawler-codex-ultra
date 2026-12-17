using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        void Frame(Rect r)
        {
            Box(r,Night,.9f,2);
            Box(r,"D9AB6D",.7f,2,1);
            Line(r.center.x-24,r.yMax-1,48);
            Diamond(r.center.x,r.yMax-1,6,Amber);
        }

        void Badge(Vector2 p,string label,string color,float width=104)
        {
            if (p.x < -60 || p.y < 0 || p.x>w+60 || p.y>h) return;
            Box(new Rect(p.x-width*.5f,p.y-15,width,30),Night,.93f,4);
            Write(label,p.x-width*.5f,p.y-15,width,30,15,color);
        }
        void WorldHint(Vector2 p,string label,string color,float width,int seal=-1)
        {
            if (p.y < -30 || p.y > h+15 || p.x < -30 || p.x > w+30) return;
            // Keep signs clear of the clock and vitality panel on narrow screens.
            if (p.y<124 && Mathf.Abs(p.x-w/2)<180+width*.5f) p.x=w/2+182+width*.5f;
            if (p.y<124 && p.x<280+width*.5f) p.y=129;
            if (p.x>w-304 && p.y<273) p.x=w-305-width*.5f;
            p.x=Mathf.Clamp(p.x,width*.5f+5,w-width*.5f-5);
            if (p.y<124 && Mathf.Abs(p.x-w/2)<180+width*.5f) p.y=126;
            p.y=Mathf.Clamp(p.y,22,h-29);
            if (seal<0) { Badge(p,label,color,width); return; }
            float left=p.x-width*.5f;
            Box(new Rect(left,p.y-16,width,32),Night,.95f,5);
            Write(label,left+22,p.y-16,width-24,32,15,color);
            float x=left+18;
            if (seal==0)
            {
                Diamond(x,p.y,11,color);
                Box(new Rect(x-5.5f,p.y-5.5f,11,11),color);
                Diamond(x,p.y,5,Night);
            }
            else
            {
                Diamond(x-4,p.y,9,color,2);
                Diamond(x+4,p.y,9,color,2);
            }
        }
        void HUD()
        {
            if (flash>0) Box(new Rect(-1000,-1000,w+2000,h+2000),"FA4737",flash);
            for (int i=0;i<trial.gates.Length;i++)
            {
                if (trial.Open(i)) continue;
                WorldHint(Project(trial.gates[i],4.7f),Stage.Seals[i]+"  /  LOCK",Stage.Colors[i],137,i);
            }
            for (int i=0;i<trial.used.Length;i++)
            {
                if (trial.used[i] || trial.near==i || trial.offer==i) continue;
                string k=trial.map.markers[i].kind;
                if (k!="switch" && k!="upgrade" && k!="exit" && k!="heal") continue;
                int g=trial.LockFor(i);
                // Leave room above the crown of the portal and the raised amethyst.
                float height=k=="exit" ? 5.6f : k=="upgrade" ? 2.7f : 2.3f;
                WorldHint(Project(trial.Point(i),height)-Vector2.up*22,g>=0?Stage.Seals[g]+"  /  SEAL":
                    k=="upgrade"?"BLESSING":k=="exit"?"EXIT":"+ 2 LIFE",g>=0?Stage.Colors[g]:Paper,137,g);
            }
            foreach (var e in trial.foes)
            {
                if (e.hp<=0 || e.hidden || (e.pos-trial.player).sqrMagnitude>280) continue;
                // Leave room for the raised tips of the Warden's wings.
                float markerHeight=e.model switch {
                    1=>2.23f, 2=>2.64f, 4=>2.57f, 5=>1.62f, 6=>3.44f, 9=>2.96f, 10=>4.1f,
                    _=>e.ranged ? (e.wind>0 ? 4.02f : 3.7f) : 3.28f
                };
                var p=Project(e.pos,(e.minion ? 1.03f : markerHeight)+e.lift);
                if (trial.advanced)
                {
                    GuardianBar(e,p);
                    continue;
                }
                if (e.wind>0)
                {
                    p.y-=19;
                    Diamond(p.x,p.y,21,"471F22");
                    Diamond(p.x,p.y,21,"FFA66F",1.5f);
                    Write("!",p.x-10,p.y-12,20,24,16,"FFF1C9");
                    Box(new Rect(p.x-25,p.y+16,50,6),"481B22");
                    Box(new Rect(p.x-24,p.y+17,48*(1-e.wind/e.Delay),4),"FF7548");
                }
                else for (int j=0;j<e.hp;j++)
                {
                    float x=p.x+12*(j-(e.hp-1)*.5f);
                    Diamond(x,p.y,8,"481B22");
                    Diamond(x,p.y,5,"FF9264");
                }
            }
            if (trial.advanced) CombatNumbers();
            if (page==Page.Intro)
            {
                Box(new Rect(w/2-368,22,736,99),Night,.94f,8);
                Write("FIRST LIGHT     /     "+trial.hero.name+"     /     Untimed practice",w/2-330,30,660,37,18,Amber);
                Write((introMove?"Done":touch?"Move with stick":"Move  WASD / stick")+"       "+
                    (introFire?"Done":touch?"Hold attack":"Attack  F / RT")+"       "+(introDash?"Done":touch?"Tap dash":"Dash  Space / A"),
                    w/2-351,67,702,36,19);
                Badge(new Vector2(w/2,146),touch ? "Tap "+trial.hero.skill+" to try your skill" :
                    "Try "+trial.hero.skill+" with Q or LT",trial.hero.color,302);
                Button(touch?"Skip intro":"Skip   Enter / X",w-179,28,159,()=>Begin(trial.map,Mode.Lesson),48,true,true);
                if (touch) TouchControls();
                return;
            }
            Frame(new Rect(18,15,228,68));
            for (int i=0;i<Trial.MaxHealth;i++)
            {
                Diamond(42+27*i,37,14,i<trial.hp?"E06E53":"565D5C");
                if (i<trial.hp) Diamond(42+27*i,37,7,"FFD7AB",1.5f);
            }
            Write($"{trial.hp}/{Trial.MaxHealth}",191,22,49,31,17);
            float ready=1-trial.recharge/trial.Cooldown;
            Box(new Rect(35,61,134,5),"465C5C",1,1);
            if (ready>.01f) Box(new Rect(35,61,134*ready,5),Turquoise,1,1);
            Write(trial.recharge>0?trial.recharge.ToString("0.0")+"s":"DASH",171,46,70,33,15,Turquoise);
            var hero=trial.hero;
            Box(new Rect(18,89,228,43),Night,.9f,2);
            Write(hero.name+"   /   "+hero.skill,30,89,166,37,16,hero.color,TextAnchor.MiddleLeft);
            Write(trial.skillRecharge>0?trial.skillRecharge.ToString("0.0")+"s":touch?"Ready":"Q / LT",
                179,89,58,37,15,Paper,TextAnchor.MiddleRight);
            float skillReady=1-trial.skillRecharge/hero.cooldown;
            Box(new Rect(30,123,204,3),"465C5C");
            if (skillReady>.01f) Box(new Rect(30,123,204*skillReady,3),hero.color);
            if (trial.advanced) CombatStatus();
            float statusY=trial.advanced ? 189 : 155;
            if (trial.ward>0) Badge(new Vector2(95,statusY+74),"WARD   "+trial.ward.ToString("0.0"),Amber,154);
            if (trial.stasis>0) Badge(new Vector2(95,statusY+37),"STASIS   "+trial.stasis.ToString("0.0"),Turquoise,154);
            if (trial.Upgraded) Badge(new Vector2(80,statusY),trial.swift?"WINDSTEP":"PRISM","D4B4FF",124);
            Frame(new Rect(w/2-116,13,232,57));
            Write(GameType,w/2-110,14,220,22,13,Amber);
            Write(TimeText(trial.ms),w/2-112,30,224,38,26);
            if (mode==Mode.Ranked)
                Badge(new Vector2(w/2,125),"Pause or leave to convert to practice",Amber,318);
            Frame(new Rect(w-285,15,267,59));
            Write(trial.total==trial.switches?"Reach the exit":$"SEALS   {trial.switches} / {trial.total}",w-282,21,129,48,17,Amber);
            HUDButton("Map",w-152,22,67,()=>showMap=!showMap);
            HUDButton("II",w-79,22,52,Pause);
            if (MapOpen) MapView();
            else
            {
                MiniMap();
                if (touch) TouchControls();
                else
                {
                    Box(new Rect(w/2-388,h-57,776,40),Night,.9f,6);
                    Write($"Move  WASD     {hero.attack}  F / LMB     {hero.skill}  Q     Dash  Space     Use  E     Map  Tab     Pause  Esc",
                        w/2-386,h-57,772,40,16,Soft);
                }
                if (trial.near>=0)
                    Badge(Project(trial.player,-1.9f),(touch?"USE":"E  /  X")+(trial.map.markers[trial.near].kind=="upgrade"?"    Choose blessing":"    Light seal"),Paper,217);
                else if (trial.nearby!=null && (tipDuration<=0 || trial.nearby.id==14))
                {
                    var item=trial.nearby;
                    string action=item.Manual ? (touch?"USE    ":"E  /  X    ") : "";
                    Badge(Project(trial.player,-1.9f),action+item.Hint,item.id==14?"FF9664":Paper,282);
                }
                else if (tipDuration>0) Badge(new Vector2(w*.5f,h-94),tip,Turquoise,432);
                else if (page==Page.Playing && mode==Mode.Lesson && trial.switches==0)
                    Badge(new Vector2(w*.5f,h-94),trial.player.y<17 && trial.player.x<12 ?
                        "Go north to find the Sun gate" : trial.player.x>14 ?
                        (touch?"Find the Sun seal. Tap Use beside it.":"Find the Sun seal. Use E or X beside it.") : "The Sun seal lies east of the locked gate",Amber,395);
            }
            if (page==Page.Count)
            {
                Box(new Rect(w*.5f-150,h*.5f+62,300,90),Ink,.91f,6);
                Write((mode==Mode.Lesson && count>1.15f?"SUN GATE":"GET READY")+"   /   "+Mathf.CeilToInt(count),w*.5f-150,h*.5f+62,300,90,26,Amber);
            }
            if (trial.offer>=0)
            {
                buttons.Clear();
                Box(new Rect(-1000,-1000,w+2000,h+2000),Night,.81f);
                Write("Choose a blessing",0,h/2-173,w,75,47,Paper,TextAnchor.MiddleCenter,true);
                Write("One blessing for this run. Time continues.",0,h/2-90,w,36,18,Amber);
                Button("1   /   Windstep",w/2-362,h/2,350,()=>trial.Choose(true),64);
                Button("2   /   Prism",w/2+12,h/2,350,()=>trial.Choose(false),64);
                Write("Dash every 1.35 seconds",w/2-362,h/2+74,350,52,21,Turquoise);
                Write(hero.prism,w/2+12,h/2+74,350,52,21,Turquoise);
            }
        }
        void HUDButton(string s,float x,float y,float width,System.Action action)
        {
            var r=new Rect(x,y,width,45);
            if (page==Page.Playing) buttons.Add((r,action));
            Box(r,"244145",1,2);
            Box(r,"BA9B66",.55f,2,1);
            Write(s,x,y,width,45,18);
        }
        void Disc(Vector2 p,float size,string text,string ink)
        {
            var r=new Rect(p.x-size,p.y-size,size*2,size*2);
            Box(r,Night,.75f,size);
            Box(r,ink,.94f,size,2);
            Write(text,r.x,r.y,r.width,r.height,18,ink);
        }
        void TouchControls()
        {
            Disc(Pad,90,"",Soft);
            var v=Pad+stick*58;
            Box(new Rect(v.x-29,v.y-29,58,58),Turquoise,.89f,29);
            Disc(CastButton,60,"ATTACK",Turquoise);
            Disc(SkillButton,48,trial.skillRecharge>0?trial.skillRecharge.ToString("0.0"):trial.hero.skill.ToUpperInvariant(),trial.hero.color);
            Disc(DashButton,48,trial.recharge>0?trial.recharge.ToString("0.0"):"DASH",Paper);
            Disc(UseButton,44,"USE",Amber);
        }
        void MiniMap()
        {
            var here=Trial.RoomAt(trial.map,trial.player);
            if (here<0) return;
            var mid=new Vector2(w-108,176);
            Frame(new Rect(mid.x-86,mid.y-83,176,164));
            Diagram(mid,29,trial.Center(here),true);
        }
        void MapView()
        {
            Box(new Rect(w/2-399,99,798,h-148),Night,.97f,9);
            Write("The court    /    Seed "+trial.map.seed,w/2-325,108,650,51,27,Paper);
            Vector2 min=trial.Center(0),max=min;
            for (int i=0;i<trial.map.rooms.Length;i++)
            {
                min=Vector2.Min(min,trial.Center(i));
                max=Vector2.Max(max,trial.Center(i));
            }
            float size=Mathf.Min(60,Mathf.Min(703/((max.x-min.x)/26+1),(h-305)/((max.y-min.y)/26+1)));
            Diagram(new Vector2(w/2,h*.5f+22),size,(min+max)*.5f,false);
            Write("S   Sun      T   Twin      +   Heal      B   Blessing      X   Exit      •   You",0,h-122,w,40,18,Soft);
            Write("Time continues   /   Release Tab or Y, or tap Map to close",0,h-94,w,37,15,Amber);
        }
        void Diagram(Vector2 mid,float size,Vector2 center,bool mini)
        {
            Vector2 Pos(Vector2 v) => mid+Vector2.Scale(v-center,new Vector2(1,-1))*size/26;
            bool Inside(Vector2 p) => !mini || Mathf.Abs(p.x-mid.x)<67 && Mathf.Abs(p.y-mid.y)<67;
            foreach (var j in trial.map.joins)
            {
                var a=Pos(trial.Center(j.a));
                var b=Pos(trial.Center(j.b));
                if (!Inside(a) || !Inside(b)) continue;
                Box(new Rect(Mathf.Min(a.x,b.x)-2,Mathf.Min(a.y,b.y)-2,Mathf.Abs(a.x-b.x)+4,Mathf.Abs(a.y-b.y)+4),"9DAEC4");
            }
            for (int i=0;i<trial.map.rooms.Length;i++)
            {
                var p=Pos(trial.Center(i));
                if (!Inside(p)) continue;
                Box(new Rect(p.x-size*.36f,p.y-size*.36f,size*.72f,size*.72f),"385457",1,2);
            }
            for (int i=0;i<trial.gates.Length;i++)
            {
                var p=Pos(trial.gates[i]);
                if (!trial.Open(i) && Inside(p)) Diamond(p.x,p.y,8,Stage.Colors[i]);
            }
            for (int i=0;i<trial.used.Length;i++)
            {
                var m=trial.map.markers[i];
                if (trial.used[i] || m.kind=="start" || m.kind=="melee" || m.kind=="ranged") continue;
                var p=Pos(trial.Center(m.room));
                if (!Inside(p)) continue;
                int g=trial.LockFor(i);
                Write(g>=0?Stage.Seals[g].Substring(0,1):m.kind=="exit"?"X":m.kind=="heal"?"+":"B",
                    p.x-14,p.y-14,28,28,16,g>=0?Stage.Colors[g]:Paper);
            }
            var you=Pos(trial.player);
            Box(new Rect(you.x-5,you.y-5,10,10),Turquoise,1,5);
        }
    }
}

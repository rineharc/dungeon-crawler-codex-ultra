using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        const string Ink="16262A", Night="101C20", Paper="FFF1D3", Soft="D3D4CA", Turquoise="8EE2DD", Amber="F7CA82";
        float w,h,scale;
        Vector2 origin;
        Font roman,sans;
        GUIStyle style;
        Texture2D shade;
        Vector2 Pad => new Vector2(136,h-141);
        Vector2 CastButton => new Vector2(w-116,h-124);
        Vector2 DashButton => new Vector2(w-239,h-96);
        Vector2 SkillButton => new Vector2(w-238,h-214);
        Vector2 UseButton => new Vector2(w-108,h-245);
        readonly List<(Rect rect,Action click)> buttons = new List<(Rect,Action)>();
        readonly Dictionary<string, Color> inks = new Dictionary<string,Color>();

        void InitStyle()
        {
            sans=Resources.Load<Font>("Fonts/FiraSans-Medium");
            roman=Resources.Load<Font>("Fonts/LiberationSerif-Regular");
            shade=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for (int i=0; i<128; i++)
                shade.SetPixel(i,0,Tint("091619",.76f*(1-Mathf.SmoothStep(0,1,(i-43)/83f))));
            shade.Apply();
            Layout();
        }
        void Layout()
        {
            var a=Screen.safeArea;
            if (a.width<=1 || a.height<=1) a=new Rect(0,0,Screen.width,Screen.height);
            scale=Mathf.Min(a.width/1050f,a.height/720f);
            origin=new Vector2(a.x,Screen.height-a.yMax);
            w=a.width/scale;
            h=a.height/scale;
        }
        Vector2 ToUI(Vector2 screen) => (new Vector2(screen.x,Screen.height-screen.y)-origin)/scale;
        Vector2 Project(Vector2 p,float height=0) => ToUI(view.WorldToScreenPoint(Stage.At(p,height)));
        static string TimeText(int ms) => $"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}";
        Color Tint(string hex,float opacity=1)
        {
            if (!inks.TryGetValue(hex,out Color c))
            {
                ColorUtility.TryParseHtmlString("#"+hex,out c);
                inks[hex]=c;
            }
            c.a=opacity;
            return c;
        }
        void Box(Rect r,string hex,float opacity=1,float radius=0,float border=0)
        {
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(hex,opacity),border,radius);
        }
        void Write(string s,float x,float y,float width,float height,int size,string color=Paper,
            TextAnchor anchor=TextAnchor.MiddleCenter,bool serif=false)
        {
            style.font=serif?roman:sans;
            style.fontSize=size;
            style.normal.textColor=Tint(color);
            style.alignment=anchor;
            GUI.Label(new Rect(x,y,width,height),s,style);
        }
        void Diamond(float x,float y,float size,string color,float border=0)
        {
            var old=GUI.matrix;
            // The pivot is in menu coordinates, before safe-area translation and scaling.
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);
            Box(new Rect(-size*.5f,-size*.5f,size,size),color,1,0,border);
            GUI.matrix=old;
        }
        void Line(float x,float y,float width,string color=Amber) => Box(new Rect(x,y,width,1),color,.65f);

        bool Navigate(bool menu)
        {
            if (menu && buttons.Count!=0)
            {
                bool writing=page==Page.Seed || page==Page.Name;
                if (writing) ReadTextKeys();
                var dir=keys["Move"].ReadValue<Vector2>();
                if (writing && keys["Move"].activeControl?.device is Keyboard kb)
                    dir=new Vector2(kb.rightArrowKey.ReadValue()-kb.leftArrowKey.ReadValue(),
                        kb.upArrowKey.ReadValue()-kb.downArrowKey.ReadValue());
                int nav=dir.y>.55f || dir.x<-.55f ? -1 : dir.y<-.55f || dir.x>.55f ? 1 : 0;
                if ((page==Page.Seed || page==Page.Name) && focus>0 && Mathf.Abs(dir.y)>.55f)
                {
                    int cols=page==Page.Seed?4:10;
                    if (focus+nav*cols>0 && focus+nav*cols<buttons.Count) nav*=cols;
                }
                if (nav!=0 && priorNavigation!=nav)
                {
                    focus=(focus+nav+buttons.Count)%buttons.Count;
                    sound.Play("click");
                }
                priorNavigation=nav;
                if (Press("Accept"))
                {
                    Click(Mathf.Clamp(focus,0,buttons.Count-1));
                    return true;
                }
            }
            foreach (var finger in Touch.activeTouches)
            {
                touch=true;
                if (finger.began && PointClick(ToUI(finger.screenPosition))) return true;
            }
            var mouse=Mouse.current;
            if (mouse!=null && Touch.activeTouches.Count==0)
            {
                var pos=ToUI(mouse.position.ReadValue());
                if (menu && mouse.delta.ReadValue().sqrMagnitude>1)
                    for (int i=0;i<buttons.Count;i++) if (buttons[i].rect.Contains(pos)) focus=i;
                if (mouse.leftButton.wasPressedThisFrame && PointClick(pos)) return true;
            }
            return false;
        }
        bool PointClick(Vector2 p)
        {
            for (int i=0; i<buttons.Count; i++) if (buttons[i].rect.Contains(p)) { Click(i); return true; }
            return false;
        }
        void Click(int i)
        {
            var action=buttons[i].click;
            focus=(page==Page.Seed || page==Page.Name || page==Page.Options) ? i : 0;
            buttons.Clear();
            sound.Play("click");
            action();
        }
        void Button(string title,float x,float y,float width,Action click,float height=49,bool active=true,bool small=false)
        {
            var r=new Rect(x,y,width,height);
            bool picked=active && !busy && buttons.Count==focus;
            if (active && !busy) buttons.Add((r,click));
            Box(r,picked?"1D5052":Ink,active?(picked?.98f:.87f):.4f,2);
            Box(r,picked?Amber:"B69764",picked?.95f:active?.48f:.18f,2,1);
            if (picked && !small)
            {
                Diamond(x+24,r.center.y,8,Amber);
                Diamond(r.xMax-24,r.center.y,8,Amber);
                Box(new Rect(x+4,y+4,width-8,height-8),Amber,.37f,0,1);
            }
            bool home=page==Page.Home;
            Write(title,x+3,y,width-6,height,small?16:home?24:20,active?Paper:"708581",TextAnchor.MiddleCenter,home);
        }
        void Panel(string eyebrow,string title)
        {
            Box(new Rect(-1000,-1000,w+2000,h+2000),Night,.76f);
            var r=new Rect(w/2-293,h/2-309,586,618);
            Box(r,Ink,.98f,10);
            Box(r,Amber,.54f,10,1);
            Diamond(w/2,r.y,14,Amber);
            Write(eyebrow,w/2-276,r.y+24,552,34,16,Turquoise);
            Write(title,w/2-275,r.y+60,550,62,43,Paper,TextAnchor.MiddleCenter,true);
            Line(w/2-195,r.y+131,390);
        }
        void OnGUI()
        {
#if STARFALL_QA
            if (artCapture) return;
#endif
            if (Event.current.type!=EventType.Repaint || scale<=0) return;
            style??=new GUIStyle {richText=false,wordWrap=false,clipping=TextClipping.Clip};
            buttons.Clear();
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one*scale);
            if (stage==null && page!=Page.Loading) Observatory();
            float x=w/2-213,y=h/2-153;
            switch (page)
            {
                case Page.Home: Title(); break;
                case Page.Heroes: HeroSelection(); break;
                case Page.Loading:
                    Box(new Rect(-1000,-1000,w+2000,h+2000),Night);
                    Diamond(w/2,h/2-50,25,Amber,2);
                    Write(mode==Mode.Ranked?"Opening a ranked attempt…":"Raising the ruins…",0,h/2,w,55,31,Paper,TextAnchor.MiddleCenter,true);
                    break;
                case Page.Intro: case Page.Playing: case Page.Count:
                    HUD();
                    break;
                case Page.Options:
                    Panel("PREFERENCES","Settings");
                    Button($"Music     {sound.Music*20}%",x,y,426,()=>sound.Set(sound.Music+1,sound.Effects));
                    Button($"Effects     {sound.Effects*20}%",x,y+61,426,()=>sound.Set(sound.Music,sound.Effects+1));
                    Button("Graphics     "+(fastGraphics?"Light":"Detailed"),x,y+122,426,()=>ApplyQuality(!fastGraphics));
                    Button("Touch controls     "+(touch?"On":"Off"),x,y+183,426,()=>{touch=!touch; PlayerPrefs.SetInt("touch",touch?1:0);});
                    if (DesktopPlayer)
                        Button("Fullscreen     "+(Screen.fullScreen?"On":"Off")+"     [F11]",x,y+244,426,ToggleFullscreen);
                    else
                        Write("Attack while moving. Q or LT uses your skill.",x-32,y+254,490,27,18,Soft);
                    Write("Press Tab or Y to see the route.",x-32,y+(DesktopPlayer?304:282),490,27,18,Soft);
                    Button("Back",x,y+343,426,Home);
                    break;
                case Page.Seed: case Page.Name:
                    Entry(x,y);
                    break;
                case Page.Weekly:
                    Panel("MONDAY    /    00:00 UTC","Weekly trial");
                    if (weekly.map!=null)
                    {
                        Write("Week of "+weekly.week+"     /     Seed "+weekly.map.seed,x-26,y,478,33,19,Amber);
                        Button("Start ranked",x,y+51,426,()=>PickHero(weekly.map,Mode.Ranked));
                        Button("Practice",x,y+110,426,()=>PickHero(weekly.map,Mode.Practice));
                        Button("Leaderboard",x,y+169,426,()=>Request(weekly.Scores(0),Page.Scores));
                        Button("Name    /    "+weekly.name,x,y+228,426,()=>{entry=weekly.name;Go(Page.Name);});
                        Write("Pausing or leaving ranked play switches to practice.",x-49,y+286,524,40,17,Soft);
                    }
                    else if (!busy) Button("Try again",x,y+110,426,FetchWeek);
                    Button("Back",x,y+346,426,Home);
                    break;
                case Page.Scores:
                    Scores(x,y);
                    break;
                case Page.Pause:
                    Panel(GameType+"    /    "+trial.hero.name,"Paused");
                    Write(converted?"Ranked attempt ended. Resume in practice.":"Your time is on hold.",x-40,y+21,506,50,19,Amber);
                    Button("Resume",x,y+90,426,Resume);
                    Button("Retry same map",x,y+155,426,()=>Begin(trial.map,mode));
                    Button("Change hero and restart",x,y+220,426,()=>PickHero(trial.map,mode));
                    Button("Title screen",x,y+285,426,Home);
                    break;
                case Page.Result:
                    Results(x,y);
                    break;
            }
            if (!string.IsNullOrEmpty(status))
                Write(status,0,h/2+245,w,51,16,Amber);
            GUI.matrix=Matrix4x4.identity;
        }

        void Title()
        {
            float mid=Mathf.Max(246,w*.235f), x=mid-177,y=h/2-123;
            Line(mid-151,y-132,123);
            Line(mid+28,y-132,123);
            Diamond(mid,y-132,22,Amber,2);
            Diamond(mid,y-132,8,Turquoise);
            Write("STARFALL",mid-260,y-116,520,101,89,Paper,TextAnchor.MiddleCenter,true);
            Write("T H E    S U N K E N    C O U R T",mid-225,y-15,450,39,16,Amber);
            Button("First Light",x,y+56,354,()=>PickHero(Dungeon.Tutorial(catalog),Mode.Lesson,true),54);
            Button("Random run",x,y+120,354,()=>NewMap());
            Button("Enter seed",x,y+179,354,()=>{entry="";Go(Page.Seed);});
            Button("Weekly trial",x,y+238,354,FetchWeek);
            Button("Settings",x,y+297,354,()=>Go(Page.Options));
            Write(focus switch {
                0=>"Learn the controls in five rooms",
                1=>"Explore a new offline course",
                2=>"Revisit a course by number",
                3=>"Race the same course worldwide",
                _=>"Music, effects and graphics"
            },mid-260,y+363,520,38,17,Soft);
            if (!Application.isMobilePlatform)
            {
                var r=new Rect(w-115,h-57,92,39);
                bool pick=focus==buttons.Count;
                buttons.Add((r,()=>Application.Quit()));
                Box(r,Night,.76f,3);
                Write("QUIT",r.x,r.y,r.width,r.height,15,pick?Turquoise:Soft);
            }
        }
        void Entry(float x,float y)
        {
            bool seed=page==Page.Seed;
            Panel(seed?"OFFLINE":"GUEST",seed?"Enter a seed":"Display name");
            Box(new Rect(x,y,426,52),Night,1,5);
            Write(entry+"_",x+5,y,416,52,23,Turquoise);
            Button(seed?"Choose hero":"Save name",x,y+64,426,()=>{
                if (!seed) Request(weekly.SaveName(entry.Trim()),Page.Weekly);
                else if (int.TryParse(entry,out int n)) NewMap(n);
                else status="Choose a whole number from -2147483648 to 2147483647.";
            });
            string chars=seed?"1234567890-":"ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ";
            int cols=seed?4:10;
            for (int i=0;i<chars.Length;i++)
            {
                char c=chars[i];
                float width=430f/cols;
                Button(c==' '?"_":c.ToString(),x+i%cols*width,y+127+i/cols*48,width-4,()=>Type(c),43,true,true);
            }
            Button("Delete",x,y+326,135,Erase,49,true,true);
            Button("Clear",x+145,y+326,135,()=>entry="",49,true,true);
            Button("Back",x+290,y+326,136,Back,49,true,true);
        }
        void Scores(float x,float y)
        {
            Panel("PROVISIONAL     /     "+weekly.week,"Leaderboard");
            var b=weekly.board;
            if (b.entries.Length==0) Write("The first place is yours to claim.",x,y+58,426,60,21,Soft);
            for (int i=0;i<b.entries.Length;i++)
            {
                var row=b.entries[i];
                float yy=y+i*39;
                Write("#"+row.rank,x-12,yy,65,36,17,Amber,TextAnchor.MiddleLeft);
                Write(row.name,x+56,yy,246,36,18,Paper,TextAnchor.MiddleLeft);
                Write(TimeText(row.bestMs),x+301,yy,130,36,18,Paper,TextAnchor.MiddleRight);
            }
            if (b.personal!=null && b.personal.rank>0)
                Write($"My best    /    #{b.personal.rank}    {TimeText(b.personal.bestMs)}",x,y+239,426,46,19,Turquoise);
            Button("Previous",x,y+295,132,()=>Request(weekly.Scores(weekly.page-1),Page.Scores),49,weekly.page>0,true);
            Button("Next",x+142,y+295,132,()=>Request(weekly.Scores(weekly.page+1),Page.Scores),49,
                (weekly.page+1)*Weekly.PageSize<b.total,true);
            Button("Back",x+284,y+295,142,Back,49,true,true);
        }
        void Results(float x,float y)
        {
            bool ranked=mode==Mode.Ranked && trial.won;
            Panel(GameType+"    /    "+trial.hero.name,trial.won?"Portal reached":"Fallen in the court");
            Write(TimeText(trial.ms),x,y-5,426,66,47,trial.won?Turquoise:Amber);
            Write("Seed "+trial.map.seed+"     /     "+(best?"New local best":localBest>0?"Best "+TimeText(localBest):"No best yet"),
                x-33,y+62,492,32,18,Soft);
            if (ranked)
            {
                var ack=weekly.receipt;
                Write(ack!=null?$"Accepted   /   #{ack.rank}   ·   Provisional best {TimeText(ack.bestMs)}":
                    busy?"Submitting run…":"Score unconfirmed",x-43,y+98,512,44,18,Amber);
            }
            Button("Retry same map",x,y+159,426,()=>Begin(trial.map,mode));
            if (ranked && weekly.receipt==null) Button("Retry submission",x,y+217,426,()=>Request(weekly.Finish(trial),Page.Result));
            else if (mode==Mode.Practice || mode==Mode.Ranked) Button("Leaderboard",x,y+217,426,()=>Request(weekly.Scores(0),Page.Scores));
            else Button("New map",x,y+217,426,()=>NewMap());
            Button("Change hero",x,y+275,426,()=>PickHero(trial.map,mode));
            Button("Title screen",x,y+333,426,Home);
        }
    }
}

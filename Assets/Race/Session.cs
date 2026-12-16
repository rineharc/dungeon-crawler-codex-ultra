using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Timer = System.Diagnostics.Stopwatch;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        enum Page { Home, Heroes, Options, Seed, Name, Weekly, Scores, Loading, Intro, Count, Playing, Pause, Result }
        enum Mode { Lesson, Random, Practice, Ranked }
        Page page;
        Mode mode;
        Catalog catalog;
        Trial trial;
        Stage stage;
        Weekly weekly;
        Sound sound;
        InputActionMap keys;
        readonly Timer timer = new Timer();
        float count, flash, tipDuration;
        string bestKey, tip, status, entry;
        bool busy, best, touch, showMap, fastGraphics, introFire, introDash, introMove, converted;
        Vector2 stick;
        int focus, priorNavigation, stickId=-1;
        bool touchFire;
        int localBest;
        static bool DesktopPlayer => Application.platform is RuntimePlatform.LinuxPlayer
            or RuntimePlatform.WindowsPlayer or RuntimePlatform.OSXPlayer;
        const string FullscreenKey="starfall.fullscreen";
        string GameType => mode switch
        {
            Mode.Lesson => "FIRST LIGHT",
            Mode.Random => "RANDOM RUN",
            Mode.Ranked => "WEEKLY TRIAL",
            _ => "WEEKLY PRACTICE"
        };

        void Start()
        {
            // Old builds stored a windowed mode in Unity's own preferences.
            // Respect explicit launch flags, including fixed-size QA captures.
            if (DesktopPlayer && !Array.Exists(Environment.GetCommandLineArgs(),
                arg=>arg is "-screen-fullscreen" or "-screen-width" or "-screen-height"))
                SetDisplay(PlayerPrefs.GetInt(FullscreenKey,1)==1);
            catalog=JsonUtility.FromJson<Catalog>(catalogSource.text);
            Dungeon.ValidateCatalog(catalog);
            keys=controls.FindActionMap("Trial",true);
            keys.Enable();
            EnhancedTouchSupport.Enable();
            touch=PlayerPrefs.GetInt("touch",Application.isMobilePlatform?1:0)==1;
            string savedHero=PlayerPrefs.GetString("starfall.hero","");
            selectedHero=Array.Find(Hero.All,h=>h.model==savedHero) ?? Hero.Mage;
            keyboard=Keyboard.current;
            if (keyboard!=null) keyboard.onTextInput+=TextEvent;
#if STARFALL_QA
            AudioListener.volume=0;
#endif
            sound=new Sound(gameObject);
            weekly=new Weekly(catalog,server);
            ApplyQuality(PlayerPrefs.GetInt("starfall.quality",touch?0:1)==0);
            InitStyle();
            Home();
#if UNITY_EDITOR
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(),"Workshop.Play")>=0)
                StartCoroutine(Probe());
#endif
#if STARFALL_QA
            BeginChecks();
#endif
        }
        static void SetDisplay(bool fullscreen)
        {
            var display=Screen.currentResolution;
            if (fullscreen)
            {
                Screen.SetResolution(display.width,display.height,FullScreenMode.FullScreenWindow);
                return;
            }
            // Leave room for the desktop and window decorations on smaller displays.
            float factor=Mathf.Min(1,.85f*Mathf.Min(display.width/1440f,display.height/810f));
            Screen.SetResolution(Mathf.RoundToInt(1440*factor),Mathf.RoundToInt(810*factor),FullScreenMode.Windowed);
        }
        static void ToggleFullscreen()
        {
            bool fullscreen=!Screen.fullScreen;
            SetDisplay(fullscreen);
            PlayerPrefs.SetInt(FullscreenKey,fullscreen?1:0);
        }
        static int HeroMipLimit(bool light)
        {
#if UNITY_STANDALONE
            // Two discarded levels take the 8192 desktop maps down to 2048.
            if (light || SystemInfo.maxTextureSize<4096) return 2;
            int memory=SystemInfo.graphicsMemorySize;
            // Mesa's CPU renderer uses system RAM even when Unity reports a
            // small dedicated memory size. Use the same budget as unknown VRAM.
            if (memory<=0 || SystemInfo.graphicsDeviceName.StartsWith("llvmpipe",StringComparison.OrdinalIgnoreCase))
                memory=SystemInfo.systemMemorySize/8;
            if (memory<1024) return 2;
            if (memory<2048 || SystemInfo.maxTextureSize<8192) return 1;
#endif
            // Non-desktop builds already import at 2048 in both profiles.
            return 0;
        }
        void ApplyQuality(bool light)
        {
            fastGraphics=light;
            QualitySettings.SetQualityLevel(light?0:1,true);
            QualitySettings.SetTextureMipmapLimitSettings("HeroBodies",new TextureMipmapLimitSettings {
                limitBiasMode=TextureMipmapLimitBiasMode.OverrideGlobalLimit,
                limitBias=HeroMipLimit(light)
            });
            view.GetUniversalAdditionalCameraData().renderPostProcessing=!light;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=Application.isMobilePlatform && light ? 30 : 60;
            PlayerPrefs.SetInt("starfall.quality",light?0:1);
        }
        void OnDestroy()
        {
            keys?.Disable();
            if (EnhancedTouchSupport.enabled) EnhancedTouchSupport.Disable();
            if (keyboard!=null) keyboard.onTextInput-=TextEvent;
        }

        void Go(Page next)
        {
            page=next;
            focus=0;
            buttons.Clear();
            status="";
            showMap=false;
        }
        void Home()
        {
            timer.Reset();
            stage?.Dispose();
            stage=null;
            trial=null;
            Go(Page.Home);
        }
        void Say(string message,float seconds=2.2f)
        {
            tip=message;
            tipDuration=seconds;
        }
        void NewMap(int? seed=null) => PickHero(Dungeon.Generate(catalog,seed ??
            UnityEngine.Random.Range(1,int.MaxValue), Debug.LogWarning),Mode.Random);

        void Begin(Map m,Mode selected,bool intro=false)
        {
            Go(Page.Loading);
            busy=true;
            timer.Reset();
            mode=selected;
            converted=best=false;
            count=2;
            tipDuration=flash=0;
            introFire=introMove=introDash=false;
            stickId=-1;
            StartCoroutine(LoadCourse(m,intro));
        }

        IEnumerator LoadCourse(Map m,bool intro)
        {
            yield return null;
            stage?.Dispose();
            trial=new Trial(catalog,m,selectedHero,weekly:mode==Mode.Ranked || mode==Mode.Practice);
            stage=new Stage(view,trial);
            trial.effect=Effect;
            string hash=(mode==Mode.Ranked || mode==Mode.Practice) ? weekly.hash : Dungeon.Hash(Dungeon.Json(m));
            bestKey=trial.hero.BestKey(mode==Mode.Random ? m.rules+".court" : m.rules,hash);
            localBest=PlayerPrefs.GetInt(bestKey,0);
            yield return null; // The environment and all actors have rendered before the API clock starts.
            if (mode==Mode.Ranked)
            {
                yield return weekly.Begin();
                if (weekly.error!=null)
                {
                    busy=false;
                    Home();
                    Go(Page.Weekly);
                    status=weekly.error;
                    yield break;
                }
            }
            busy=false;
            Go(intro?Page.Intro:Page.Count);
        }

        void Effect(string kind,Vector2 p)
        {
            if (trial.reward!=null) Say(trial.reward);
            if (kind=="hint") return;
            stage.Burst(kind,p);
            sound.Play(kind);
            if (kind=="hurt") flash=.25f;
            if (kind=="switch")
                Say(trial.switches==trial.total ? "All seals broken   /   Return to the portal" :
                    $"Seal lit   /   {trial.switches} of {trial.total}");
            if (kind=="upgrade" && trial.reward==null) Say(trial.swift?"Windstep   /   Faster dash":trial.pierce?"Prism   /   "+trial.hero.prism:"Vitality restored");
        }

        void End()
        {
            timer.Stop();
            Go(Page.Result);
            if (!trial.won) return;
            if (localBest==0 || trial.ms<localBest)
            {
                best=true;
                localBest=trial.ms;
                PlayerPrefs.SetInt(bestKey,localBest);
                PlayerPrefs.Save();
            }
            if (mode==Mode.Ranked) Request(weekly.Finish(trial),Page.Result);
        }

        void Request(IEnumerator op,Page destination)
        {
            if (busy) return;
            busy=true;
            status="Connecting…";
            StartCoroutine(Send(op,destination));
        }
        IEnumerator Send(IEnumerator op,Page destination)
        {
            yield return op;
            busy=false;
            if (weekly.error!=null) status=weekly.error;
            else Go(destination);
        }
        void FetchWeek()
        {
            Go(Page.Weekly);
            Request(weekly.Load(),Page.Weekly);
        }

        void Pause()
        {
            if (page!=Page.Playing && page!=Page.Count) return;
            if (mode==Mode.Ranked)
            {
                mode=Mode.Practice;
                converted=true;
            }
            timer.Stop();
            Go(Page.Pause);
        }
        void Resume()
        {
            if (count>0) Go(Page.Count);
            else { Go(Page.Playing); timer.Start(); }
        }
        void OnApplicationPause(bool paused) { if (paused) Background(); }
        void OnApplicationFocus(bool focused) { if (!focused) Background(); }
        void Background()
        {
            if (page==Page.Loading && mode==Mode.Ranked) { mode=Mode.Practice; converted=true; }
            Pause();
        }
        void Back()
        {
            if (busy) return;
            switch (page)
            {
                case Page.Pause: Resume(); break;
                case Page.Playing: case Page.Count: Pause(); break;
                case Page.Heroes:
                    pendingMap=null;
                    Go(returnPage);
                    break;
                case Page.Name: case Page.Scores: Go(Page.Weekly); break;
                case Page.Home: break;
                default: Home(); break;
            }
        }
        Keyboard keyboard;
        int textFrame=-1;
        void TextEvent(char c)
        {
            if (page!=Page.Seed && page!=Page.Name) return;
            if (c!='\b' && (c<' ' || c>'~')) return;
            textFrame=Time.frameCount;
            focus=0;
            Type(c);
        }

        // Some Linux players report key presses but send no text events until
        // a native edit field is focused. These two menus also work without one.
        void ReadTextKeys()
        {
            var kb=Keyboard.current;
            if (kb==null || textFrame==Time.frameCount) return;
            void Append(char c) { Type(c); focus=0; }
            for (int i=0; i<10; i++)
            {
                if (kb[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) Append("1234567890"[i]);
                if (kb[(Key)((int)Key.Numpad0+i)].wasPressedThisFrame) Append((char)('0'+i));
            }
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) Append('-');
            if (kb.backspaceKey.wasPressedThisFrame) Append('\b');
            if (page==Page.Name)
            {
                if (kb.spaceKey.wasPressedThisFrame) Append(' ');
                if (kb.periodKey.wasPressedThisFrame) Append('.');
                for (int i=0;i<26;i++)
                    if (kb[(Key)((int)Key.A+i)].wasPressedThisFrame)
                        Append((char)((kb.shiftKey.isPressed?'A':'a')+i));
            }
        }
        void Type(char c)
        {
            if (busy || (page!=Page.Seed && page!=Page.Name)) return;
            if (c=='\b') { Erase(); return; }
            if (page==Page.Seed && entry.Length<11 && ("0123456789".IndexOf(c)>=0 || (c=='-' && entry==""))) entry+=c;
            if (page==Page.Name && entry.Length<24 && c>=' ' && c<='~' && c!='<' && c!='>') entry+=c;
        }
        void Erase() { if (entry.Length>0) entry=entry.Substring(0,entry.Length-1); }
        bool Press(string name) => keys[name].WasPressedThisFrame();
        bool MapOpen => page==Page.Playing && (showMap || keys["Map"].IsPressed());
        // The gamepad south button confirms a card but dashes during practice.
        bool SkipIntro => (Press("Accept") && !Press("Dash")) || Press("Use");

        void Update()
        {
            Layout();
            float dt=Time.unscaledDeltaTime;
#if STARFALL_QA
            if (checking) return;
#endif
            if (DesktopPlayer && Keyboard.current?.f11Key.wasPressedThisFrame==true) ToggleFullscreen();
            if (busy) return;
            if (Press("Back") || Press("Pause")) { Back(); return; }
            if ((page==Page.Result || page==Page.Pause || page==Page.Playing) && Press("Retry"))
            {
                Begin(trial.map,mode);
                return;
            }
            if (page==Page.Count)
            {
                // Reveal the seal before the short course even on a shortcut-first route.
                float preview=mode==Mode.Lesson ? Mathf.SmoothStep(0,1,(count-.22f)/1.0f) : 0;
                stage.Update(dt,preview);
                if ((count-=dt)<=0)
                {
                    stage.Update(0);
                    Go(Page.Playing);
                    timer.Restart();
                    if (converted) Say("Backgrounded   /   Practice only");
                }
                return;
            }

            bool live=page==Page.Intro || page==Page.Playing;
            bool choice=live && trial.offer>=0;
            if (choice && Press("Swift")) { trial.Choose(true); return; }
            if (choice && Press("Pierce")) { trial.Choose(false); return; }
            if (page==Page.Intro && SkipIntro) { Begin(trial.map,Mode.Lesson); return; }
            if (choice) trial.ms=(int)timer.ElapsedMilliseconds;
            if (Navigate(!live || choice)) return;
            if (!live || choice) return;

            var input=ReadCommand();
            if (page==Page.Intro)
            {
                introMove |= input.move.sqrMagnitude>.09f;
                introFire |= input.fire;
                introDash |= input.dash;
                if (introMove && introFire && introDash) { Begin(trial.map,Mode.Lesson); return; }
                input.use=false;
            }
            int elapsed=(int)timer.ElapsedMilliseconds;
            // Small steps keep fast bolts and dashes solid even on slow phones.
            for (float remaining=Mathf.Min(dt,.15f); remaining>0 && !trial.Ended && trial.offer<0;)
            {
                float step=Mathf.Min(remaining,1/60f);
                trial.Step(step,elapsed,input);
                remaining-=step;
                input.dash=input.use=input.skill=false;
            }
            if (page==Page.Intro)
            {
                var start=trial.Point(Array.FindIndex(trial.map.markers,m=>m.kind=="start"));
                if (Trial.RoomAt(trial.map,trial.player)!=0) trial.player=start;
                trial.hp=Trial.MaxHealth;
            }
            flash-=dt;
            tipDuration-=dt;
            stage.Update(dt);
            if (trial.Ended) End();
        }

        Command ReadCommand()
        {
            var cmd=new Command { move=keys["Move"].ReadValue<Vector2>(),aim=keys["Aim"].ReadValue<Vector2>(),
                fire=keys["Fire"].IsPressed(), dash=Press("Dash"), use=Press("Use"), skill=Press("Skill") };
            if (keys["Walk"].IsPressed()) cmd.move=Vector2.ClampMagnitude(cmd.move,.34f);
            if (cmd.aim.sqrMagnitude>.1f) cmd.fire=true;
            if (Mouse.current!=null && Mouse.current.leftButton.isPressed && Touch.activeTouches.Count==0)
            {
                var ray=view.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (new Plane(Vector3.up,Vector3.up).Raycast(ray,out var dist))
                {
                    var p=ray.GetPoint(dist);
                    cmd.aim=new Vector2(p.x,p.z)-trial.player;
                }
            }
            stick=Vector2.zero;
            touchFire=false;
            if (MapOpen)
            {
                stickId=-1;
                return cmd;
            }
            foreach (var finger in Touch.activeTouches)
            {
                touch=true;
                Vector2 p=ToUI(finger.screenPosition);
                if (finger.began && (p-Pad).magnitude<122) stickId=finger.touchId;
                if (finger.touchId==stickId)
                {
                    if (finger.ended) stickId=-1;
                    else stick=Vector2.ClampMagnitude((p-Pad)/66,1);
                }
                if ((p-CastButton).magnitude<62) touchFire=true;
                if (finger.began && (p-DashButton).magnitude<52) cmd.dash=true;
                if (finger.began && (p-SkillButton).magnitude<51) cmd.skill=true;
                if (finger.began && (p-UseButton).magnitude<48) cmd.use=true;
            }
            if (stick!=Vector2.zero) cmd.move=new Vector2(stick.x,-stick.y);
            if (touchFire) { cmd.fire=true; cmd.aim=Vector2.zero; }
            return cmd;
        }
    }
}

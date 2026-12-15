using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Starfall
{
    // This component belongs to the study scene only. Leave the Warrior prefab
    // free of controllers so it also accepts imported Humanoid animations.
    [RequireComponent(typeof(Camera))]
    public sealed class WarriorStudy : MonoBehaviour
    {
        public const float Length=16;
        public const float Height=WarriorMotion.ReferenceHeight;
        const float WalkSpeed=1.4f;
        const float WalkAt=1.8f, RunAt=4.9f, RestAt=8.1f, SlashAt=8.9f;
        [Range(0,2)] public float playbackSpeed=1;
        public Transform front, side;
        public AnimationClip idle, walk, run, slash;
        public bool useTripo=true;
        Camera view;
        WarriorMotion mainMotion, sideMotion;
        float clock;
        bool paused, raw;
        GUIStyle label;
        enum Playback { Sequence, Walk, Run, Idle, Slash }
        Playback mode;

        void Awake()
        {
            view=GetComponent<Camera>();
            mainMotion=new WarriorMotion(front,front.GetComponentInChildren<Animator>(),Height);
            sideMotion=new WarriorMotion(side,side.GetComponentInChildren<Animator>(),Height);
            Show(0);
        }

        void Update()
        {
            var keys=Keyboard.current;
            if (keys!=null)
            {
                if (keys.escapeKey.wasPressedThisFrame) Application.Quit();
                if (keys.tKey.wasPressedThisFrame)
                {
                    useTripo=!useTripo;
                    SetRaw(false);
                }
                if (keys.gKey.wasPressedThisFrame && useTripo) SetRaw(!raw);
                if (keys.digit0Key.wasPressedThisFrame) Select(Playback.Sequence);
                if (keys.digit1Key.wasPressedThisFrame) Select(Playback.Walk);
                if (keys.digit2Key.wasPressedThisFrame) Select(Playback.Run);
                if (keys.digit3Key.wasPressedThisFrame) Select(Playback.Idle);
                if (keys.digit4Key.wasPressedThisFrame) Select(Playback.Slash);
                if (keys.spaceKey.wasPressedThisFrame) paused=!paused;
                if (keys.rightArrowKey.wasPressedThisFrame)
                {
                    paused=true;
                    Show(1f/30);
                    return;
                }
            }
            float speed=keys!=null && keys.leftShiftKey.isPressed ? .25f : 1;
            if (!paused) Show(Time.deltaTime*playbackSpeed*speed);
        }

        void SetRaw(bool value)
        {
            raw=value;
            mainMotion.ShowGear(!raw);
            sideMotion.ShowGear(!raw);
            if (paused) Show(0f);
        }

        void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint) return;
            label??=new GUIStyle {font=Resources.Load<Font>("Fonts/FiraSans-Medium")};
            float w=Screen.width, h=Screen.height, bar=Min(h*.068f,w*.053f);
            var gold=new Color(1,.82f,.55f);
            GUI.DrawTexture(new Rect(0,h-bar,w,bar),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,new Color(.056f,.094f,.11f,.96f),0,0);
            GUI.DrawTexture(new Rect(0,h-bar,w,1),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,gold,0,0);
            label.fontSize=RoundToInt(bar*.34f);
            label.normal.textColor=gold;
            label.alignment=TextAnchor.MiddleLeft;
            var bounds=new Rect(bar*.55f,h-bar,w-bar*1.1f,bar);
            string source=useTripo ? (raw ? "TRIPO  /  NO GEAR" : "TRIPO") : "LOCAL REFERENCE";
            var action=mode;
            if (useTripo && mode==Playback.Sequence)
                action=clock<WalkAt ? Playback.Idle : clock<RunAt ? Playback.Walk :
                    clock<RestAt ? Playback.Run : clock<SlashAt ? Playback.Idle : Playback.Slash;
            GUI.Label(bounds,source+"     /     "+action.ToString().ToUpperInvariant(),label);
            label.fontSize=RoundToInt(bar*.29f);
            label.alignment=TextAnchor.MiddleRight;
            label.normal.textColor=new Color(.76f,.81f,.8f);
            GUI.Label(bounds,useTripo ? "T    Local reference        G    Gear        0–4    Clips" :
                "T    Tripo        0–4    Clips",label);
        }

        void Select(Playback next)
        {
            mode=next;
            paused=false;
            clock=0;
        }

        void Show(float dt)
        {
            clock+=dt;
            if (mode==Playback.Sequence) clock=Repeat(clock,Length);
            Frame(view,front,side,mode==Playback.Slash ? 11 : mode==Playback.Sequence ? clock : 0);
            Display(mainMotion,front,false,dt);
            Display(sideMotion,side,true,dt);
        }

        void Display(WarriorMotion motion, Transform actor, bool profile, float dt)
        {
            // Keep the reference stride clock running behind the imported
            // track so switching sources while paused preserves the step.
            if (useTripo || mode!=Playback.Sequence)
                actor.localRotation=Quaternion.Euler(0,profile ? 90 : 164,0);
            if (mode==Playback.Sequence)
                Sample(motion,actor,profile,clock,dt,advanceOnly:useTripo);
            else
            {
                float speed=mode==Playback.Walk ? WalkSpeed : mode==Playback.Run ? Trial.Speed : 0;
                float cleave=mode==Playback.Slash ? Clamp01(1-Repeat(clock,1.2f)/Hero.Warrior.interval) : 0;
                motion.Pose(clock,dt,speed*Vector3.forward,0,cleave,0,0,advanceOnly:useTripo);
            }
            if (!useTripo) return;
            switch (mode)
            {
                case Playback.Walk: motion.SampleClip(walk,Repeat(clock,walk.length)); break;
                case Playback.Run: motion.SampleClip(run,Repeat(clock,run.length)); break;
                case Playback.Idle: motion.SampleClip(idle,Repeat(clock,idle.length)); break;
                case Playback.Slash: motion.SampleClip(slash,Repeat(clock,slash.length),true); break;
                default: Sequence(motion,clock); break;
            }
        }

        void Sequence(WarriorMotion motion, float t)
        {
            const float fade=.2f;
            float walkTime=Repeat(t-WalkAt,walk.length);
            float runTime=Repeat(t-RunAt,run.length);
            float restTime=Repeat(t-Length,idle.length);
            // During a transition, evaluate both tracks at the same instant.
            void Blend(AnimationClip a,float ta,AnimationClip b,float tb,float elapsed)
            {
                if (elapsed<fade) motion.SampleClip(a,ta);
                motion.SampleClip(b,tb,blend:SmoothStep(0,1,elapsed/fade));
            }
            if (t<WalkAt) motion.SampleClip(idle,t);
            else if (t<RunAt) Blend(idle,t,walk,walkTime,t-WalkAt);
            else if (t<RestAt) Blend(walk,walkTime,run,runTime,t-RunAt);
            else if (t<SlashAt) Blend(run,runTime,idle,restTime,t-RestAt);
            else
            {
                float elapsed=t-SlashAt;
                float mix=SmoothStep(0,1,Min(elapsed,slash.length+2*fade-elapsed)/fade);
                if (mix<1) motion.SampleClip(idle,restTime);
                motion.SampleClip(slash,elapsed-fade,true,mix);
            }
        }

        // Widen the framing during Cleave to keep the whole arc visible.
        public static void Frame(Camera camera, Transform front, Transform side, float time)
        {
            float wide=SmoothStep(0,1,(time-9.85f)/.54f)-SmoothStep(0,1,(time-12.55f)/.48f);
            camera.orthographicSize=(1.26f+.31f*wide)*Max(1,1.6f/camera.aspect);
            front.localPosition=new Vector3(-1.025f+.267f*wide,0,0);
            side.localPosition=new Vector3(.66f+.04f*wide,0,0);
        }

        // Sample both angles from the same clock. Slow the second dash and its
        // surrounding strides to one quarter speed for a readable landing.
        public static void Sample(WarriorMotion motion, Transform actor, bool side, float t, float dt,
            bool advanceOnly=false)
        {
            float Mix(float start,float duration) => SmoothStep(0,1,(t-start)/duration);
            float Pulse(float start,float length) => t<start ? 0 : Clamp01(1-(t-start)/length);
            float SlowTime(float at) => .75f*Clamp(at-8.8f,0,1);
            float elapsed=dt-SlowTime(t)+SlowTime(t-dt);
            float speed=WalkSpeed*Mix(1.8f,.36f)+(Trial.Speed-WalkSpeed)*Mix(4.85f,.6f)-Trial.Speed*Mix(9.68f,.56f);
            float dash=t<8.8f ? Pulse(8.26f,Trial.DashTime) : Pulse(8.92f,Trial.DashTime*4);
            float cleave=Max(Max(Pulse(10.48f,Hero.Warrior.interval),Pulse(11.36f,Hero.Warrior.interval)),
                Pulse(12,Hero.Warrior.interval));
            float block=Pulse(13.12f,Hero.Warrior.duration);
            float hurt=Pulse(15.08f,.9f);
            float yaw=side ? 90-49*Mix(7.15f,1.1f)+58*Mix(8.35f,1.5f)-9*Mix(14.9f,1.1f)
                           : 164-13*Mix(6.7f,1.35f)+20*Mix(9,2)-7*Mix(14.9f,1.1f);
            if (!advanceOnly) actor.localRotation=Quaternion.Euler(0,yaw,0);
            // Fit six breaths into the loop, including the slow replay.
            float breathTime=(t-SlowTime(t))*6*2*PI/(2.8f*(Length-.75f));
            motion.Pose(breathTime,Max(0,elapsed),speed*Vector3.forward,dash,cleave,block,hurt,advanceOnly);
        }
    }
}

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
        [Range(0,2)] public float playbackSpeed=1;
        public Transform front, side;
        Camera view;
        WarriorMotion mainMotion, sideMotion;
        float clock;
        bool paused;
        enum Playback { Sequence, Walk, Run }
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
                if (keys.digit0Key.wasPressedThisFrame) Select(Playback.Sequence);
                if (keys.digit1Key.wasPressedThisFrame) Select(Playback.Walk);
                if (keys.digit2Key.wasPressedThisFrame) Select(Playback.Run);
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

        void Select(Playback next)
        {
            mode=next;
            paused=false;
            clock=0;
        }

        void Show(float dt)
        {
            if (mode!=Playback.Sequence)
            {
                // Keep both views still and let the cycle continue across loops.
                clock+=dt;
                Frame(view,front,side,0);
                front.localRotation=Quaternion.Euler(0,164,0);
                side.localRotation=Quaternion.Euler(0,90,0);
                var velocity=Vector3.forward*(mode==Playback.Walk ? WalkSpeed : Trial.Speed);
                mainMotion.Pose(clock,dt,velocity,0,0,0,0);
                sideMotion.Pose(clock,dt,velocity,0,0,0,0);
                return;
            }
            clock=Repeat(clock+dt,Length);
            Frame(view,front,side,clock);
            Sample(mainMotion,front,false,clock,dt);
            Sample(sideMotion,side,true,clock,dt);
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
        public static void Sample(WarriorMotion motion, Transform actor, bool side, float t, float dt)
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
            actor.localRotation=Quaternion.Euler(0,yaw,0);
            // Fit six breaths into the loop, including the slow replay.
            float breathTime=(t-SlowTime(t))*6*2*PI/(2.8f*(Length-.75f));
            motion.Pose(breathTime,Max(0,elapsed),speed*Vector3.forward,dash,cleave,block,hurt);
        }
    }
}

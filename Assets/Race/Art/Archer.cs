using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    public sealed class Archer : ScriptableObject
    {
        public GameObject prefab;
        public AnimationClip idle, walk, run, shoot;
        public const float Height=2.58f;

        internal static Transform Spawn(Transform parent)
        {
            var source=Resources.Load<Archer>("Sunfall/Archer");
            if (!source || !source.prefab || !source.idle || !source.walk || !source.run || !source.shoot)
                throw new System.InvalidOperationException("Missing Sunfall Archer model or clips");

            var actor=Stage.Node("archer",parent);
            var rig=actor.gameObject.AddComponent<ArtRig>();
            rig.kind="archer";
            var model=Instantiate(source.prefab,actor,false);
            model.transform.localScale=Vector3.one*(Height/TripoMotion.ReferenceHeight);
            var avatar=model.GetComponentInChildren<Animator>();
            rig.archerClips=source;
            rig.archer=new ArcherMotion(model.transform,avatar,Height,rig);
            rig.CaptureMaterials();
            return actor;
        }
    }

    internal sealed class ArcherMotion : TripoMotion
    {
        readonly ArtRig rig;
        readonly Quaternion wrist, collar;
        readonly Transform fingers;

        internal ArcherMotion(Transform root, Animator avatar, float height, ArtRig rig)
            : base(root,avatar,height,gripLeft:true,gripRight:false)
        {
            this.rig=rig;
            rig.BindHumanoid(avatar,new Vector4(1.67f,1.53f,1.37f,1));
            Art.EquipArcher(rig);
            wrist=Quaternion.Inverse(BindLeftGrip(rig.bow,.87f))*root.rotation;
            fingers=Bone(B.RightMiddleIntermediate);

            // The shorter travelling cloak hangs below the scarf. The quiver
            // follows the chest fully as the weighted cloth sways beneath it.
            var shoulders=(Bone(B.LeftUpperArm).position+Bone(B.RightUpperArm).position)*.5f;
            collar=Quaternion.Inverse(chest.rotation)*root.rotation;
            rig.mantle.SetPositionAndRotation(shoulders+V(0,-.027f,-.039f),root.rotation);
            rig.mantle.localScale=new Vector3(.80f,.87f,.77f)/chest.lossyScale.x;
            rig.quiver.SetPositionAndRotation(shoulders+V(-.017f,0,-.050f),root.rotation);
            rig.quiver.localScale=Vector3.one*(.82f/chest.lossyScale.x);
        }

        internal void Play(Archer clips, float time, float dt, Vector3 velocity,
            float dash, float cast, float power, float hurt)
        {
            Advance(dt,velocity,3.070f,6.152f);
            if (moving<1)
            {
                SampleClip(clips.idle,PingPong(time,Min(clips.idle.length,4.3f)));
                Stand(.094f,.063f);
            }
            Stride(clips.walk,clips.run);

            // In the Tripo take the hands peak at frames 14 and 17. Keep
            // that short lift for Quickshot and extend the sweep for Volley.
            float beat=1-cast, fan=1-Clamp01(power);
            float shotTime=beat*Hero.Archer.interval, fanTime=fan*Hero.Archer.duration;
            float quick=Lift(shotTime)*SmoothStep(0,1,cast/.64f);
            float volley=Lift(fanTime)*SmoothStep(0,1,(1-fan)/.56f);
            float pose=Max(quick,volley);
            float sweep=volley*Sin(2*PI*fan);
            if (quick>0)
                SampleClip(clips.shoot,Gesture(3,29,shotTime,Hero.Archer.interval)/clips.shoot.frameRate,blend:quick,upperBody:true);
            if (volley>0)
                SampleClip(clips.shoot,Gesture(0,33,fanTime,Hero.Archer.duration)/clips.shoot.frameRate,blend:volley,upperBody:true);

            float charge=Sin(PI*Clamp01(dash));
            float recoil=Sin(PI*Clamp01((1-hurt)*5));
            Turn(spine,15*charge-13*recoil-6*volley,8*pose-15*sweep,-5*sweep);
            Turn(head,-10*charge+8*recoil,-7*pose+10*sweep,3*sweep);

            // Keep the bough to the outside during travel and guide the
            // empty-handed Tripo gesture to the same sockets during a shot.
            var path=root.InverseTransformDirection(rig.left.position-hips.position)/height;
            var carry=hips.position+V(-.17f+.14f*path.x,.048f+.32f*path.y+.03f*charge,.095f+.43f*path.z);
            var aim=hips.position+V(-.067f-.098f*sweep,.226f+.058f*volley,.312f);
            var goal=Vector3.Lerp(carry,Vector3.Lerp(rig.left.position,aim,.73f),pose);
            var rest=Quaternion.Euler(3+30*path.z+13*charge,15-8*moving,8+9*moving);
            var raised=Quaternion.Euler(-9*volley,-12-22*sweep,6+24*volley+18*sweep);
            var tilt=Quaternion.Slerp(rest,raised,pose);
            leftArm.Reach(goal,V(-.85f,-.56f,-1),root.rotation*tilt*wrist);

            if (pose>0)
            {
                var free=hips.position+V(.075f+.035f*volley,.241f+.028f*volley,.065f-.052f*volley);
                rightArm.Reach(free,V(.98f,-.12f,-1),.71f*pose);
            }
            float quickDraw=quick*Release(shotTime);
            float fanDraw=volley*Release(fanTime);
            rig.draw.localPosition=Vector3.Lerp(Art.DrawRest,rig.bow.InverseTransformPoint(fingers.position),
                Max(quickDraw,fanDraw));

            float wind=Sin(time*4.1f), ripple=Sin(time*7.8f);
            rig.mantle.rotation=Quaternion.Slerp(root.rotation,chest.rotation*collar,.65f);
            rig.mid.localRotation=Quaternion.Euler(3*wind+8*moving,3*ripple-5*sweep,4*wind);
            rig.hem.localRotation=Quaternion.Euler(6+5*wind+21*moving+10*charge+7*pose,
                7*wind-11*sweep,4*wind+9*moving*ripple);
        }

        // Both effects start on the input tick. Use the same short lift
        // before release, then allow more time for Volley's follow-through.
        const float Peak=.05f;
        static float Lift(float t) => SmoothStep(0,1,(t+.016f)/(Peak+.016f));
        static float Release(float t) => 1-SmoothStep(0,1,(t-Peak)/.024f);
        static float Gesture(float start, float end, float t, float duration) =>
            t<Peak ? Lerp(start,14,t/Peak) : Lerp(14,end,(t-Peak)/(duration-Peak));
    }
}

using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    public sealed class Sentinel : ScriptableObject
    {
        public GameObject prefab;
        public AnimationClip idle, walk, attack;
        public const float Height=2.70f;

        internal static Transform Spawn(Transform parent)
        {
            var source=Resources.Load<Sentinel>("Sunfall/Sentinel");
            if (!source || !source.prefab || !source.idle || !source.walk || !source.attack)
                throw new System.InvalidOperationException("Missing Sunfall Sentinel model or clips");

            var actor=Stage.Node("melee",parent);
            var rig=actor.gameObject.AddComponent<ArtRig>();
            rig.kind="melee";
            var model=Instantiate(source.prefab,actor,false);
            model.transform.localScale=Vector3.one*(Height/TripoMotion.ReferenceHeight);
            var avatar=model.GetComponentInChildren<Animator>();
            var motion=new SentinelMotion(model.transform,avatar,source);
            rig.BindHumanoid(avatar,new Vector4(1.58f,1.43f,1.30f,1));
            var knuckle=avatar.GetBoneTransform(B.LeftMiddleProximal);
            rig.BindGuardian(motion,rig.left,rig.left.InverseTransformPoint(knuckle.position),.81f);
            return actor;
        }
    }

    internal sealed class SentinelMotion : TripoMotion, IGuardianMotion
    {
        readonly Sentinel clips;
        float stride;

        internal SentinelMotion(Transform root, Animator avatar, Sentinel clips)
            : base(root,avatar,Sentinel.Height,gripLeft:true,gripRight:true)
        {
            this.clips=clips;
        }

        public void Play(float time, float dt, float run, float cast, float recovery, float hurt, float distance=-1)
        {
            // The Sentinel always walks toward its target. Match the 3.7 unit/s
            // approach to the distance removed from one cycle of the Tripo walk.
            const float walkDistance=2.740f*Sentinel.Height/ReferenceHeight;
            if (run<1)
            {
                SampleClip(clips.idle,PingPong(time,Min(clips.idle.length,4.3f)));
                Stand(.103f,.052f);
            }
            if (run>0)
            {
                stride=Repeat(stride+(distance<0 ? 3.7f*run*dt : distance)/walkDistance,1);
                SampleClip(clips.walk,stride*clips.walk.length,blend:run);
            }

            // Wind up over the warning, reach contact at its end, then play
            // through the recovery even if the next walk has already begun.
            float follow=1-SmoothStep(0,1,recovery);
            float action=cast>0 ? SmoothStep(0,1,cast/.38f) : follow;
            float strike=cast>0 ? SmoothStep(0,1,InverseLerp(.72f,1,cast)) : follow;
            float brace=action-strike;
            if (action>0)
            {
                // The left gauntlet reaches its furthest point on frame 19.
                float frame=cast>0 ? Lerp(0,19,cast) : Lerp(19,32,recovery);
                SampleClip(clips.attack,frame/clips.attack.frameRate,blend:action,upperBody:true);
            }
            Turn(spine,-8*brace+13*strike-14*hurt,-10*brace+14*strike,5*hurt);
            Turn(head,5*brace-9*strike+7*hurt,8*brace-11*strike,-3*hurt);
            if (action>0)
            {
                // Make room for the wide pauldrons and keep the lit gauntlet
                // visible above the chest when viewed from behind.
                var guard=hips.position+V(.136f,.144f,.182f);
                var fist=hips.position+V(-.193f+.116f*strike,.257f-.084f*strike,.052f+.29f*strike);
                rightArm.Reach(guard,V(.82f,-.48f,-1),.48f*action);
                leftArm.Reach(fist,V(-.94f,-.25f,-1),.64f*action);
            }
        }
    }
}

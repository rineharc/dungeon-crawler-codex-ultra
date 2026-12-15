using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    // One resource keeps the runtime build and motion study on the same
    // prefab and animation assets. Each actor owns its playback state.
    public sealed class Warrior : ScriptableObject
    {
        public GameObject prefab;
        public AnimationClip idle, walk, run, slash;
        public const float Height=2.666f;

        internal static Transform Spawn(Transform parent)
        {
            var source=Resources.Load<Warrior>("Sunfall/Warrior");
            if (!source || !source.prefab || !source.idle || !source.walk || !source.run || !source.slash)
                throw new System.InvalidOperationException("Missing Cinder Vigil Warrior model or clips");

            // The navigation root and its compass stay in world units.
            var actor=Stage.Node("warrior",parent);
            var rig=actor.gameObject.AddComponent<ArtRig>();
            rig.kind="warrior";
            var model=Instantiate(source.prefab,actor,false);
            model.transform.localScale=Vector3.one*(Height/WarriorMotion.ReferenceHeight);
            var avatar=model.GetComponentInChildren<Animator>();
            rig.warrior=new WarriorMotion(model.transform,avatar,Height);
            rig.warriorClips=source;
            rig.chest=avatar.GetBoneTransform(B.Chest);
            rig.head=avatar.GetBoneTransform(B.Head);
            rig.left=avatar.GetBoneTransform(B.LeftHand);
            rig.right=avatar.GetBoneTransform(B.RightHand);
            rig.footL=avatar.GetBoneTransform(B.LeftFoot);
            rig.footR=avatar.GetBoneTransform(B.RightFoot);
            rig.renderers=model.GetComponentsInChildren<Renderer>();
            // The court is backlit. Lift the imported albedo in the game
            // without changing the material shared with the studio scene.
            var fill=new MaterialPropertyBlock();
            fill.SetVector("_BaseColor",new Vector4(1.72f,1.54f,1.37f,1));
            model.GetComponentInChildren<SkinnedMeshRenderer>().SetPropertyBlock(fill);
            rig.restMaterials=new Material[rig.renderers.Length];
            for (int i=0; i<rig.renderers.Length; i++) rig.restMaterials[i]=rig.renderers[i].sharedMaterial;
            return actor;
        }
    }

    public sealed partial class WarriorMotion
    {
        float travelPhase, gaitSpeed, heading;
        bool reverse;

        internal void Play(Warrior clips,float time,float dt,Vector3 velocity,
            float dash,float attack,float ward,float hurt)
        {
            float speed=Min(Trial.Speed,velocity.magnitude);
            float charge=Sin(PI*Clamp01(1-dash));
            if (dt>0)
            {
                gaitSpeed=MoveTowards(gaitSpeed,speed,dt*35);
                if (speed>.03f)
                {
                    var dir=velocity.normalized;
                    // Keep facing the aim point when circling or backing away.
                    // Hysteresis prevents the feet flipping at a pure strafe.
                    if (Abs(dir.z)>.12f) reverse=dir.z<0;
                    float angle=Atan2(dir.x,dir.z)*Rad2Deg;
                    if (reverse) angle=DeltaAngle(180,angle);
                    heading=MoveTowardsAngle(heading,angle,dt*810);
                }
            }
            float moving=SmoothStep(0,1,InverseLerp(0,1.35f,gaitSpeed));
            float running=SmoothStep(0,1,InverseLerp(2.2f,4.35f,gaitSpeed));
            // Distance covered by the two strides in each original Tripo
            // take before baking out its root translation, at gameplay scale.
            float distance=Lerp(3.137f,6.286f,running)*height/ReferenceHeight;
            travelPhase=Repeat(travelPhase+(reverse ? -1 : 1)*speed*dt/distance,1);

            if (moving<1)
            {
                // Stay in the planted part of idle. Its later side step would
                // carry the body away from the player's collision center.
                SampleClip(clips.idle,PingPong(time,4.3f));
                hips.position+=V(.07f,0,0);
            }
            if (moving>0)
            {
                if (running<1) SampleClip(clips.walk,travelPhase*clips.walk.length,blend:moving);
                if (running>0) SampleClip(clips.run,travelPhase*clips.run.length,blend:running);
                var facing=spine.rotation;
                Turn(hips,0,heading*moving,0);
                spine.rotation=facing;
            }

            // Cleave only uses the active swing, keeping the current footfalls.
            // The downswing reaches its low point while the sweep is visible.
            float beat=1-attack;
            float strike=SmoothStep(0,1,beat/.22f)*SmoothStep(0,1,attack/.36f);
            if (strike>0)
            {
                float frame=beat<.55f ? Lerp(45,65,beat/.55f) : Lerp(65,78,(beat-.55f)/.45f);
                SampleClip(clips.slash,frame/30,true,strike,upperBody:true);
            }

            float brace=SmoothStep(0,1,(1-ward)*10)*SmoothStep(0,1,ward*8);
            float recoil=Sin(PI*Clamp01((1-hurt)*5));
            float guard=Max(brace,charge)*(1-strike);
            if (charge>0 || recoil>0 || guard>0)
            {
                Turn(spine,18*charge-13*recoil+4*guard,10*guard,0);
                Turn(head,-11*charge+7*recoil,-8*guard,0);
                if (guard>0)
                {
                    var goal=hips.position+V(-.08f,.17f,.23f);
                    leftArm.Reach(Vector3.Lerp(leftArm.tip.position,goal,guard),V(-.72f,-.54f,-1),
                        root.rotation*Quaternion.Euler(-34-30*guard,0,-9));
                    shield.rotation=Quaternion.Slerp(shield.rotation,root.rotation*Quaternion.Euler(4,41,3),guard);
                }
            }
            shield.position=leftArm.tip.position+V(-.012f,-.014f,.034f);
        }
    }
}

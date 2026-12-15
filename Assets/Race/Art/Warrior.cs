using UnityEngine;
using static UnityEngine.Mathf;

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
            rig.BindHumanoid(avatar,new Vector4(1.72f,1.54f,1.37f,1));
            rig.CaptureMaterials();
            return actor;
        }
    }

    public sealed partial class WarriorMotion
    {
        // Position the boots in the facing frame, independent of the small
        // lateral drift in the idle clip. All distances are fractions of height.
        void StandingPose(float beat)
        {
            // Unweight the lead foot, plant it before the downswing and
            // keep it down through contact. The return is a shorter lift.
            float advance=SmoothStep(0,1,InverseLerp(.07f,.45f,beat));
            float recover=SmoothStep(0,1,InverseLerp(.66f,1,beat));
            float step=advance-recover;
            float lift=4*advance*(1-advance);
            float retreat=4*recover*(1-recover);
            float load=SmoothStep(0,1,beat/.18f)-SmoothStep(0,1,InverseLerp(.18f,.42f,beat));
            float drive=SmoothStep(0,1,InverseLerp(.22f,.55f,beat))-
                SmoothStep(0,1,InverseLerp(.60f,.95f,beat));

            // Let the pelvis carry the weight shift under the Tripo torso.
            var facing=spine.rotation;
            hips.position+=V(.07f+.036f*load-.035f*drive,-.023f-.017f*load-.048f*drive,
                -.021f*load+.073f*drive);
            Turn(hips,0,12+9*load-16*drive,0);
            spine.rotation=facing;
            var lead=root.position+V(-.106f-.017f*step,leftLeg.rest.y+.052f*lift+.035f*retreat,
                leftLeg.rest.z+.066f+.132f*step);
            var support=root.position+V(.106f,rightLeg.rest.y,rightLeg.rest.z-.066f);
            // The source idle has a toe roll that would push the soles below the floor.
            bones[leftToes].localRotation=bind[leftToes];
            bones[rightToes].localRotation=bind[rightToes];
            leftLeg.Reach(lead,Local(new Vector3(-.18f,0,1)),
                root.rotation*Quaternion.Euler(6*lift+9*retreat,-9+6*step,0));
            rightLeg.Reach(support,Local(new Vector3(.36f,0,1)),root.rotation*Quaternion.Euler(0,21,0));
        }

        internal void Play(Warrior clips,float time,float dt,Vector3 velocity,
            float dash,float attack,float ward,float hurt)
        {
            float charge=Sin(PI*Clamp01(1-dash));
            Advance(dt,velocity,3.137f,6.286f);
            float beat=1-attack;
            if (moving<1)
            {
                // Stay in the planted part of idle. Its later side step would
                // carry the body away from the player's collision center.
                SampleClip(clips.idle,PingPong(time,4.3f));
                StandingPose(beat);
            }
            Stride(clips.walk,clips.run);

            // Layer the active swing over the standing step or the current gait.
            // The downswing reaches its low point while the sweep is visible.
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

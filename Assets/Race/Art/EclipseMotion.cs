using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    internal sealed class MageMotion : TripoMotion
    {
        readonly ArtRig rig;
        readonly Quaternion wrist, collar;
        readonly Vector3 handToTip;

        internal MageMotion(Transform root, Animator avatar, float height, ArtRig rig)
            : base(root,avatar,height,gripLeft:true,gripRight:false)
        {
            this.rig=rig;
            rig.BindHumanoid(avatar,new Vector4(1.77f,1.59f,1.42f,1));
            Art.EquipEclipse(rig);

            var grip=BindLeftGrip(rig.staff,.90f);
            wrist=Quaternion.Inverse(grip)*root.rotation;
            handToTip=Quaternion.Inverse(grip)*(rig.staff.TransformPoint(Art.StaffTip)-rig.left.position);

            // Tuck the embroidered mantle under the imported shoulder cape.
            var shoulders=(Bone(B.LeftUpperArm).position+Bone(B.RightUpperArm).position)*.5f;
            collar=Quaternion.Inverse(chest.rotation)*root.rotation;
            rig.mantle.SetPositionAndRotation(shoulders+V(0,-.025f,-.047f),root.rotation);
            rig.mantle.localScale=new Vector3(.78f,.95f,.90f)/chest.lossyScale.x;
        }

        internal void Play(Mage clips, float time, float dt, Vector3 velocity,
            float dash, float cast, float power, float hurt)
        {
            Advance(dt,velocity,3.181f,6.375f);
            if (moving<1)
            {
                SampleClip(clips.idle,PingPong(time,Min(clips.idle.length,4.3f)));
                Stand(.081f,.049f);
            }
            Stride(clips.walk,clips.run);

            // Use the forward thrust at frame 76 for the short Moonbolt.
            // Nova gets the longer sweep and raised staff. Blend the two
            // independently so holding fire through Nova keeps the stride.
            float bolt=Sin(PI*cast*cast);
            float nova=Sin(PI*Clamp01(power));
            float release=Max(bolt,nova);
            if (bolt>0)
                SampleClip(clips.cast,Lerp(70,90,1-cast)/clips.cast.frameRate,blend:bolt,upperBody:true);
            if (nova>0)
                SampleClip(clips.cast,Lerp(55,107,1-power)/clips.cast.frameRate,blend:nova,upperBody:true);

            float charge=Sin(PI*Clamp01(1-dash));
            float recoil=Sin(PI*Clamp01((1-hurt)*5));
            Turn(spine,18*charge-13*recoil-8*nova,0,0);
            Turn(head,-11*charge+7*recoil,0,0);

            // Follow the empty hand's Tripo swing with a reduced arc so
            // the shaft clears the floor and the crescent stays above it.
            var path=root.InverseTransformDirection(rig.left.position-hips.position)/height;
            var goal=hips.position+V(-.196f-.038f*nova,.106f+.13f*path.y+.11f*nova+.026f*release,
                .129f+.27f*path.z-.052f*nova);
            var tilt=Quaternion.Euler(3+24*path.z+8*bolt+16*charge,4*Sin(3*time),3+8*moving+12*nova);
            // Anchor the brass tip during idle. Solve for the wrist so the
            // grip never slips as the shoulder shifts with the idle clip.
            var offset=root.rotation*tilt*handToTip;
            var planted=root.position+V(-.18f,.002f,.11f)-offset;
            goal.y=Max(goal.y,root.position.y+.05f-offset.y);
            goal=Vector3.Lerp(planted,goal,Max(moving,Max(release,Max(charge,recoil))));
            leftArm.Reach(goal,V(-.72f,-.48f,-1),root.rotation*tilt*wrist);
            rig.orb.localScale=Vector3.one*(1+.055f*Sin(4.1f*time)+.245f*bolt+.65f*nova);

            // Inherit the turn of the chest at the collar. The weighted hem
            // lags the shoulders and lifts clear of the trailing foot.
            float wind=Sin(time*4.1f), flutter=Sin(time*7.9f);
            rig.mantle.rotation=Quaternion.Slerp(root.rotation,chest.rotation*collar,.48f);
            rig.mid.localRotation=Quaternion.Euler(4+3*wind+9*moving+4*release,4*wind,3*flutter);
            rig.hem.localRotation=Quaternion.Euler(7+4*wind+24*moving+9*charge+8*release,
                6*wind,4*wind+7*flutter*moving);
        }
    }
}

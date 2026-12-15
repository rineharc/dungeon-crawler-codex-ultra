using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    // The game clock drives the pose. The controller never moves the game root
    // or consumes input, so pausing, trial timing and collisions stay independent.
    public abstract class TripoMotion
    {
        public const float ReferenceHeight=1.88f;

        readonly Animator avatar;
        protected readonly Transform root, hips, spine, chest, head;
        protected readonly Limb leftLeg, rightLeg, leftArm, rightArm;
        protected readonly Transform[] bones;
        protected readonly int leftToes, rightToes;
        protected readonly Quaternion[] bind;
        readonly Quaternion[] previous;
        readonly bool[] fingers, torso;
        protected readonly Vector3 pelvis;
        protected readonly float height;
        float travelPhase, gaitSpeed, heading;
        bool reverse;
        protected float moving, running;

        protected Transform Bone(B b) => avatar.GetBoneTransform(b);
        protected Vector3 Local(Vector3 v) => root.TransformDirection(v);
        protected Vector3 V(float x, float y, float z) => Local(new Vector3(x,y,z))*height;
        protected void Turn(Transform bone, float pitch, float yaw, float roll) =>
            bone.rotation = root.rotation * Quaternion.Euler(pitch,yaw,roll) *
                Quaternion.Inverse(root.rotation) * bone.rotation;

        // Two segments of fixed length. The bend plane is set by a pole, keeping
        // both knees tracking forward and elbows outside the cuirass.
        protected sealed class Limb
        {
            readonly Transform upper, mid;
            public readonly Transform tip;
            readonly float a, b;
            public readonly Vector3 rest;
            readonly Quaternion endRotation;
            public Limb(TripoMotion rig, B proximal, B joint, B end)
            {
                upper=rig.Bone(proximal);
                mid=rig.Bone(joint);
                tip=rig.Bone(end);
                a=Vector3.Distance(upper.position,mid.position);
                b=Vector3.Distance(mid.position,tip.position);
                rest=Quaternion.Inverse(rig.root.rotation)*(tip.position-rig.root.position)/rig.height;
                endRotation=Quaternion.Inverse(rig.root.rotation)*tip.rotation;
            }
            public void Reach(Vector3 goal, Vector3 pole, Quaternion orientation)
            {
                Reach(goal,pole);
                tip.rotation=orientation*endRotation;
            }

            // Blend a correction into a sampled gesture, keeping the wrist
            // and fingers animated by the clip.
            public void Reach(Vector3 goal, Vector3 pole, float blend)
            {
                var shoulder=upper.localRotation;
                var elbow=mid.localRotation;
                Reach(goal,pole);
                upper.localRotation=Quaternion.Slerp(shoulder,upper.localRotation,blend);
                mid.localRotation=Quaternion.Slerp(elbow,mid.localRotation,blend);
            }

            void Reach(Vector3 goal, Vector3 pole)
            {
                var d=goal-upper.position;
                float span=Clamp(d.magnitude,Abs(a-b)+.0001f,(a+b)*.9999f);
                var axis=d.normalized;
                var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
                float along=(span*span+a*a-b*b)/(2*span);
                var joint=axis*along+bend*Sqrt(Max(0,a*a-along*along));
                upper.rotation=Quaternion.FromToRotation(mid.position-upper.position,joint)*upper.rotation;
                mid.rotation=Quaternion.FromToRotation(tip.position-mid.position,axis*span-joint)*mid.rotation;
            }
        }

        protected TripoMotion(Transform root, Animator avatar, float height, bool gripLeft, bool gripRight)
        {
            this.root=root;
            this.height=height;
            this.avatar=avatar;
            avatar.Rebind();
            avatar.enabled=false;
            hips=Bone(B.Hips);
            pelvis=hips.localPosition;
            spine=Bone(B.Spine);
            chest=Bone(B.Chest) ?? Bone(B.UpperChest);
            head=Bone(B.Head);
            leftLeg=new Limb(this,B.LeftUpperLeg,B.LeftLowerLeg,B.LeftFoot);
            rightLeg=new Limb(this,B.RightUpperLeg,B.RightLowerLeg,B.RightFoot);
            leftArm=new Limb(this,B.LeftUpperArm,B.LeftLowerArm,B.LeftHand);
            rightArm=new Limb(this,B.RightUpperArm,B.RightLowerArm,B.RightHand);
            if (gripLeft) CloseHand(B.LeftThumbProximal,-1);
            if (gripRight) CloseHand(B.RightThumbProximal,1);
            bones=hips.GetComponentsInChildren<Transform>();
            leftToes=System.Array.IndexOf(bones,Bone(B.LeftToes));
            rightToes=System.Array.IndexOf(bones,Bone(B.RightToes));
            bind=new Quaternion[bones.Length];
            previous=new Quaternion[bones.Length];
            fingers=new bool[bones.Length];
            torso=new bool[bones.Length];
            for (int i=0; i<bones.Length; i++)
            {
                var bone=bones[i];
                bind[i]=bone.localRotation;
                fingers[i]=(gripLeft && bone.parent.IsChildOf(leftArm.tip)) ||
                    (gripRight && bone.parent.IsChildOf(rightArm.tip));
                torso[i]=bone.IsChildOf(spine);
            }
        }

        // Capture relaxed fists once. The Humanoid finger groups are consecutive
        // triples (proximal through distal) in the model's open-hand rest pose.
        void CloseHand(B thumb, int side)
        {
            for(int i=1;i<=4;i++)
            {
                var first=(B)((int)thumb+3*i);
                Turn(Bone(first),0,0,-side*(48+4*i));
                Turn(Bone(first+1),0,0,-side*74);
                Turn(Bone(first+2),0,0,-side*42);
            }
            Turn(Bone(thumb),15,-side*9,-side*4);
            Turn(Bone(thumb+1),24,0,side*14);
        }

        protected Quaternion BindLeftGrip(Transform prop, float scale)
        {
            // Calibrate the socket in the hand's bind frame. The knuckle line
            // runs along the axis of either prop, just inside the curled fingers.
            var palm=(Bone(B.LeftMiddleProximal).position+Bone(B.LeftRingProximal).position)*.5f;
            var across=Bone(B.LeftIndexProximal).position-Bone(B.LeftLittleProximal).position;
            var grip=Quaternion.LookRotation(palm-leftArm.tip.position,across);
            prop.SetPositionAndRotation(palm+grip*new Vector3(.014f,0,-.005f)*height,grip);
            prop.localScale=Vector3.one*(scale/leftArm.tip.lossyScale.x);
            return grip;
        }

        protected void Stand(float halfWidth, float stagger)
        {
            // Keep both boots on the compass during the idle weight shift.
            var offset=root.InverseTransformDirection(hips.position-root.position)/height;
            hips.position=root.position+V(Clamp(offset.x,-.025f,.025f),offset.y-.017f,Clamp(offset.z,-.018f,.018f));
            bones[leftToes].localRotation=bind[leftToes];
            bones[rightToes].localRotation=bind[rightToes];
            var lead=root.position+V(-halfWidth,leftLeg.rest.y,leftLeg.rest.z+stagger);
            var support=root.position+V(halfWidth,rightLeg.rest.y,rightLeg.rest.z-stagger);
            leftLeg.Reach(lead,V(-.14f,0,1),root.rotation*Quaternion.Euler(0,-8,0));
            rightLeg.Reach(support,V(.27f,0,1),root.rotation*Quaternion.Euler(0,16,0));
        }

        // The Tripo clips have the same hierarchy as this model. Unity's
        // Legacy importer preserves those local transform tracks for direct
        // sampling on the disabled Humanoid, with no second retargeting pass.
        protected Vector3 Sample(AnimationClip clip, float time, float blend, bool upperBody)
        {
            var from=hips.localPosition;
            if (blend<1 || upperBody)
                for (int i=0; i<bones.Length; i++) previous[i]=bones[i].localRotation;

            clip.SampleAnimation(avatar.gameObject,Clamp(time,0,clip.length));
            if (upperBody)
            {
                var facing=spine.rotation;
                hips.localPosition=from;
                for (int i=0; i<bones.Length; i++)
                    if (!torso[i]) bones[i].localRotation=previous[i];
                spine.rotation=facing;
            }
            return from;
        }

        protected void RestoreGrip()
        {
            for (int i=0; i<bones.Length; i++)
                if (fingers[i]) bones[i].localRotation=bind[i];
        }

        protected void Blend(Vector3 from, float blend)
        {
            if (blend<1)
            {
                hips.localPosition=Vector3.Lerp(from,hips.localPosition,blend);
                for (int i=0; i<bones.Length; i++)
                    bones[i].localRotation=Quaternion.Slerp(previous[i],bones[i].localRotation,blend);
            }
        }

        public virtual void SampleClip(AnimationClip clip, float time, bool action=false, float blend=1, bool upperBody=false)
        {
            if (blend<=0) return;
            var from=Sample(clip,time,blend,upperBody);
            RestoreGrip();
            Blend(from,blend);
        }

        // Preserve the distance covered by a full cycle in each Tripo
        // take before removing its root translation, at gameplay scale.
        protected void Advance(float dt, Vector3 velocity, float walkDistance, float runDistance)
        {
            float speed=Min(Trial.Speed,velocity.magnitude);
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
            moving=SmoothStep(0,1,InverseLerp(0,1.35f,gaitSpeed));
            running=SmoothStep(0,1,InverseLerp(2.2f,4.35f,gaitSpeed));
            float distance=Lerp(walkDistance,runDistance,running)*height/ReferenceHeight;
            travelPhase=Repeat(travelPhase+(reverse ? -1 : 1)*speed*dt/distance,1);
        }

        // Rotate the lower body along the direction of travel while
        // leaving the chest and casting arm in the player's aim frame.
        protected void Stride(AnimationClip walk, AnimationClip run)
        {
            if (moving<=0) return;
            if (running<1) SampleClip(walk,travelPhase*walk.length,blend:moving);
            if (running>0) SampleClip(run,travelPhase*run.length,blend:running);
            var facing=spine.rotation;
            Turn(hips,0,heading*moving,0);
            spine.rotation=facing;
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    // The game clock drives the pose. The controller never moves the game root
    // or consumes input, so pausing, trial timing and collisions stay independent.
    public sealed partial class WarriorMotion
    {
        public const float ReferenceHeight=1.88f;
        const float WalkDistance=1.39f, RunDistance=3.29f;

        readonly Animator avatar;
        readonly Transform root, hips, spine, chest, head, sword, shield;
        readonly Limb leftLeg, rightLeg, leftArm, rightArm;
        readonly Transform[] bones;
        readonly int leftToes, rightToes;
        readonly Quaternion[] bind;
        readonly Quaternion[] previous;
        readonly bool[] fingers, torso;
        readonly Vector3 pelvis;
        readonly float height;
        float cycle, weight;
        Vector3 direction = Vector3.forward;

        Transform Bone(B b) => avatar.GetBoneTransform(b);
        Vector3 Local(Vector3 v) => root.TransformDirection(v);
        Vector3 V(float x, float y, float z) => Local(new Vector3(x,y,z))*height;
        void Turn(Transform bone, float pitch, float yaw, float roll) =>
            bone.rotation = root.rotation * Quaternion.Euler(pitch,yaw,roll) *
                Quaternion.Inverse(root.rotation) * bone.rotation;

        // Two segments of fixed length. The bend plane is set by a pole, keeping
        // both knees tracking forward and elbows outside the cuirass.
        sealed class Limb
        {
            readonly Transform upper, mid;
            public readonly Transform tip;
            readonly float a, b;
            public readonly Vector3 rest;
            readonly Quaternion endRotation;
            public Limb(WarriorMotion rig, B proximal, B joint, B end)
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
                var d=goal-upper.position;
                float span=Clamp(d.magnitude,Abs(a-b)+.0001f,(a+b)*.9999f);
                var axis=d.normalized;
                var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
                float along=(span*span+a*a-b*b)/(2*span);
                var joint=axis*along+bend*Sqrt(Max(0,a*a-along*along));
                upper.rotation=Quaternion.FromToRotation(mid.position-upper.position,joint)*upper.rotation;
                mid.rotation=Quaternion.FromToRotation(tip.position-mid.position,axis*span-joint)*mid.rotation;
                tip.rotation=orientation*endRotation;
            }
        }

        public WarriorMotion(Transform root, Animator avatar, float height, bool equipped=true)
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
            if (equipped)
            {
                CloseHand(B.LeftThumbProximal,-1);
                CloseHand(B.RightThumbProximal,1);
            }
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
                fingers[i]=bone.parent.IsChildOf(leftArm.tip) || bone.parent.IsChildOf(rightArm.tip);
                torso[i]=bone.IsChildOf(spine);
            }
            if (!equipped) return;
            // Calibrate once in the open-hand coordinate frame. The grip then
            // inherits the hand's orientation, including twists during Cleave.
            var hand=rightArm.tip;
            sword=Stage.Node("Right grip",hand);
            var palm=(Bone(B.RightMiddleProximal).position+Bone(B.RightRingProximal).position)*.5f;
            sword.position=palm+V(-.016f,-.002f,0);
            sword.rotation=Art.VigilGrip(root.rotation);
            sword.localScale=Vector3.one*(height/(hand.lossyScale.x*2.666f));
            shield=Stage.Node("Left grip",root);
            shield.localScale=Vector3.one*(height/(root.lossyScale.x*2.666f));
            Art.EquipVigil(sword,shield);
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

        // The Tripo clips have the same hierarchy as this model. Unity's
        // Legacy importer preserves those local transform tracks for direct
        // sampling on the disabled Humanoid, with no second retargeting pass.
        public void SampleClip(AnimationClip clip, float time, bool slash=false, float blend=1, bool upperBody=false)
        {
            if (blend<=0) return;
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
            float shieldAngle=16;
            if (shield && shield.gameObject.activeSelf)
            {
                for (int i=0; i<bones.Length; i++)
                    if (fingers[i]) bones[i].localRotation=bind[i];
                if (slash)
                {
                    // Tripo brings both hands together. Keep the shield out
                    // of the overhead arc on this one-handed character.
                    float lift=SmoothStep(0,1,(time-.74f)/.46f)-SmoothStep(0,1,(time-2.12f)/.85f);
                    var left=hips.position+V(-.196f-.058f*lift,.046f+.026f*lift,.127f-.166f*lift);
                    leftArm.Reach(left,V(-.72f,-.54f,-1),root.rotation*Quaternion.Euler(-34,0,-9));
                    shieldAngle-=41*lift*blend;
                    float raised=SmoothStep(0,1,(time-1.1f)/.4f)-SmoothStep(0,1,(time-1.94f)/.18f);
                    Turn(rightArm.tip,26*raised,20*(1-lift),0);
                }
                else Carry();
            }
            if (blend<1)
            {
                hips.localPosition=Vector3.Lerp(from,hips.localPosition,blend);
                for (int i=0; i<bones.Length; i++)
                    bones[i].localRotation=Quaternion.Slerp(previous[i],bones[i].localRotation,blend);
            }
            if (shield)
            {
                shield.position=leftArm.tip.position+V(-.012f,-.014f,.034f);
                shield.rotation=root.rotation*Quaternion.Euler(4,shieldAngle,3);
            }
        }

        public void ShowGear(bool visible)
        {
            if (!shield) return;
            sword.gameObject.SetActive(visible);
            shield.gameObject.SetActive(visible);
        }

        // The locomotion presets are empty-handed. Scale their hand paths
        // relative to the moving hips to leave space for both props.
        void Carry()
        {
            Vector3 Path(Limb arm) => root.InverseTransformDirection(arm.tip.position-hips.position)/height;
            var l=Path(leftArm);
            var r=Path(rightArm);
            var left=hips.position+V(-.147f+.24f*l.x,.063f+.42f*l.y,.153f+.26f*l.z);
            var right=hips.position+V(.128f+.32f*r.x,.047f+.69f*r.y,.091f+.52f*r.z);
            leftArm.Reach(left,V(-.72f,-.54f,-1),root.rotation*Quaternion.Euler(-34,0,-9));
            var wrist=Quaternion.Euler(-38-73*r.z,30-28*r.z,-7);
            rightArm.Reach(right,V(.68f,-.5f,-1),root.rotation*wrist);
        }

        // One cycle runs from left heel strike to the next left heel strike.
        // Separate profiles for boot rotation, sole clearance and forward reach
        // let the heel recover behind the body before the knee comes through.
        // Distances are in metres at the reference height. Slopes are per cycle.
        static Keyframe Key(float t,float value,float slope=0) => new Keyframe(t,value,slope,slope);

        readonly AnimationCurve walkPitch=new AnimationCurve(
            Key(0,-14),Key(.11f,0),Key(.39f,0),Key(.52f,15,230),Key(.63f,45),
            Key(.78f,18,-270),Key(.90f,-7,-100),Key(.975f,-14),Key(1,-14));
        readonly AnimationCurve walkClearance=new AnimationCurve(
            Key(0,0),Key(.60f,0),Key(.73f,.045f),Key(.86f,.026f),Key(.93f,.031f),Key(1,0,-.65f));
        readonly AnimationCurve walkReach=new AnimationCurve(
            Key(0,.355f,-WalkDistance),Key(.6f,.355f-.6f*WalkDistance,-WalkDistance),
            Key(.65f,-.522f),Key(.80f,.02f,4.15f),Key(.952f,.396f),Key(1,.355f,-WalkDistance));

        readonly AnimationCurve runPitch=new AnimationCurve(
            Key(0,-6),Key(.065f,0),Key(.16f,0),Key(.30f,51,215),Key(.415f,67),
            Key(.65f,37,-213),Key(.89f,-6),Key(1,-6));
        readonly AnimationCurve runClearance=new AnimationCurve(
            Key(0,0),Key(.30f,0),Key(.43f,.205f,1.15f),Key(.54f,.278f),
            Key(.72f,.207f,-.72f),Key(.91f,.084f,-.75f),Key(1,0,-1.1f));
        readonly AnimationCurve runReach=new AnimationCurve(
            Key(0,.34f,-RunDistance),Key(.30f,.34f-.30f*RunDistance,-RunDistance),
            Key(.402f,-.817f),Key(.55f,-.56f,3.2f),Key(.72f,.008f,3.45f),
            Key(.894f,.454f),Key(1,.34f,-RunDistance));

        // Velocity is in the character's facing frame.
        public void Pose(float time, float dt, Vector3 velocity, float dash, float attack, float guard, float hurt,
            bool advanceOnly=false)
        {
            float speed=Min(velocity.magnitude,Trial.Speed);
            float run=SmoothStep(0,1,InverseLerp(1.45f,Trial.Speed*.89f,speed));
            weight=MoveTowards(weight,SmoothStep(0,1,InverseLerp(.04f,1.32f,speed)),dt*8);
            if (speed>.04f && dash<=0) direction=velocity.normalized;
            float distance=Lerp(WalkDistance,RunDistance,run)*height/ReferenceHeight;
            cycle=Repeat(cycle+speed*dt/distance,1);
            float breath=Sin(time*2.8f);
            float charge=dash>0 ? Sin(PI*Pow(Clamp01(1-dash),.8f)) : 0;
            // Match the lead foot to the next ground contact while the body
            // is airborne and the underlying stride is nearly invisible.
            if (charge>.9f) cycle=Repeat(1-dash*Trial.DashTime*speed/distance,1);
            if (advanceOnly) return;
            for (int i=0;i<bones.Length;i++) bones[i].localRotation=bind[i];
            hips.localPosition=pelvis;
            float phase=cycle*PI*2;
            float t=1-attack;
            float lift=SmoothStep(0,1,t/.23f);
            float cut=SmoothStep(0,1,(t-.2f)/.39f);
            float release=SmoothStep(0,1,(t-.59f)/.41f);
            float strike=lift-release;
            float turn=lift-2*cut+release;
            float block=SmoothStep(0,1,(1-guard)*9)*SmoothStep(0,1,guard*7);
            float recoil=Sin(PI*Clamp01((1-hurt)*5));
            float travel=weight*(1-charge);
            float counter=Cos(phase+Lerp(-.09f,.57f,run))*travel;
            float tilt=Lerp(4,14,run)*travel+charge*26+strike*7+block*5-12*recoil;
            // The pelvis shifts over the loaded boot. A walk is tallest when
            // passing over that foot, a run is tallest in the flight phase.
            float compression=Cos(phase*2-Lerp(.5f,1.55f,run));
            float loaded=Lerp(.017f,.038f,run)+compression*Lerp(.0115f,.019f,run);
            float sink=Lerp(.009f,loaded,travel)+.091f*charge+(.044f*strike+.027f*block)*(1-weight);
            float transfer=Sin(phase+.67f*run)*travel;
            float pitch=tilt+travel*(1.2f+run)*Sin(phase*2-.65f);
            hips.position+=V(-Lerp(.019f,.008f,run)*transfer,-sink,.012f*strike);
            Turn(hips,0,7*counter+13*turn,-2.4f*transfer);
            Turn(spine,.48f*pitch+.8f*breath,-7*counter+17*turn,3*transfer);
            Turn(chest,.52f*pitch,-7*counter+17*turn+13*block,-4*turn+1.7f*transfer);
            Turn(head,-pitch*.83f+.7f*breath,6*counter-36*turn-11*block,3*turn-2*transfer);
            Step(leftLeg,-1,cycle,run,travel,charge,block,strike);
            Step(rightLeg,1,Repeat(cycle+.5f,1),run,travel,charge,block,strike);
            Arms(breath,Cos(phase+Lerp(-.28f,.32f,run))*travel,run,charge,block,strike,cut,recoil);
        }

        void Step(Limb leg,int side,float phase,float run,float travel,float charge,float block,float strike)
        {
            float pitch=Lerp(walkPitch.Evaluate(phase),runPitch.Evaluate(phase),run);
            float clearance=Lerp(walkClearance.Evaluate(phase),runClearance.Evaluate(phase),run);
            float reach=Lerp(walkReach.Evaluate(phase),runReach.Evaluate(phase),run);
            float angle=pitch*travel*direction.z+(side==1 ? 55 : 0)*charge;
            // Raise and translate the ankle as this boot rolls over heel or toe.
            float rise=angle<0 ? -.00045f*angle : angle*(.00214f-.000014f*angle);
            float roll=(.0761f+.5f*rise)*pitch*Deg2Rad;
            var stride=direction*(reach/ReferenceHeight+roll);
            stride.x=Clamp(stride.x,-.061f,.061f);
            float width=Lerp(.055f,.043f,run);
            var rest=leg.rest;
            var moving=new Vector3(side*width+stride.x,clearance/ReferenceHeight,stride.z);
            var waiting=new Vector3(rest.x+side*.014f,0,
                rest.z-side*(.034f+.058f*block+.054f*strike));
            var foot=Vector3.Lerp(waiting,moving,travel);
            foot.y+=rest.y+rise+(side==1 ? .145f : .045f)*charge;
            foot.z-=side*.18f*charge;
            var p=root.position+Local(foot)*height;
            var q=root.rotation*Quaternion.Euler(angle,side*Lerp(6,1.5f,travel),0);
            leg.Reach(p,Local(new Vector3(side*.11f,0,1)),q);
        }

        void Arms(float breath,float stride,float run,float dash,float block,float strike,float cut,float recoil)
        {
            var center=hips.position;
            float swing=-stride*(.043f+.031f*run);
            var left=center+V(-.18f,.04f+run*weight*.052f+.005f*breath-.16f*swing,.16f+.72f*swing);
            var right=center+V(.179f,.04f+run*weight*.025f+.006f*breath-.28f*swing,.119f-swing);
            left=Vector3.Lerp(left,center+V(-.228f,.105f,.04f),strike);
            left=Vector3.Lerp(left,center+V(-.081f,.173f,.234f),Max(block,dash));
            right=Vector3.Lerp(right,center+V(.206f,.082f,-.044f),dash);
            var arc=Vector3.Slerp(V(.267f,.308f,.069f),V(-.112f,.125f,.288f),cut);
            right=Vector3.Lerp(right,center+arc,strike);
            right+=V(.018f*recoil,.041f*recoil,0);
            leftArm.Reach(left,V(-.72f,-.54f,-1),root.rotation*Quaternion.Euler(-34-30*block,0,-9));
            // The wrist carries the prop through the stride. The shoulder
            // leads the windup and the hand follows through across the body.
            var carry=Quaternion.Euler(-57+run*weight*11+stride*4,29-4*stride,-8);
            var windup=Quaternion.Euler(-48,63,-42);
            var follow=Quaternion.Euler(12,-57,-80);
            var wrist=Quaternion.Slerp(carry,Quaternion.Euler(-97,21,12),dash);
            wrist=Quaternion.Slerp(wrist,Quaternion.Slerp(windup,follow,cut),strike);
            rightArm.Reach(right,V(.68f,-.5f,-1),root.rotation*wrist);
            if(!shield) return;
            shield.position=leftArm.tip.position+V(-.012f,-.014f,.034f);
            shield.rotation=root.rotation*Quaternion.Euler(4+2*stride,16+25*Max(block,dash)-4*stride,3+breath);
        }
    }
}

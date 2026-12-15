using UnityEngine;
using static UnityEngine.Mathf;
using B = UnityEngine.HumanBodyBones;

namespace Starfall
{
    // The game clock drives the pose. The controller never moves the game root
    // or consumes input, so pausing, trial timing and collisions stay independent.
    public sealed class WarriorMotion
    {
        readonly Animator avatar;
        readonly Transform root, hips, spine, chest, head, sword, shield;
        readonly Limb leftLeg, rightLeg, leftArm, rightArm;
        readonly Transform[] bones;
        readonly Quaternion[] bind;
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
                rest=rig.root.InverseTransformPoint(tip.position);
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
            bind=new Quaternion[bones.Length];
            for (int i=0; i<bones.Length; i++) bind[i]=bones[i].localRotation;
            if (!equipped) return;
            sword=Stage.Node("Right grip",root);
            shield=Stage.Node("Left grip",root);
            sword.localScale=shield.localScale=Vector3.one*(height/(root.lossyScale.x*2.666f));
            Art.EquipVigil(sword,shield);
        }

        // Capture relaxed fists once. The Humanoid finger groups are consecutive
        // triples (proximal through distal) in the model's open-hand rest pose.
        void CloseHand(B thumb, int side)
        {
            for(int i=1;i<=4;i++)
            {
                var first=(B)((int)thumb+3*i);
                Turn(Bone(first),0,0,-side*(56+4*i));
                Turn(Bone(first+1),0,0,-side*74);
                Turn(Bone(first+2),0,0,-side*42);
            }
            Turn(Bone(thumb),23,side*10,side*14);
            Turn(Bone(thumb+1),20,0,side*23);
        }

        // Velocity is measured in the character's facing frame. The same foot
        // path works when the player strafes or retreats while attacking.
        public void Pose(float time, float dt, Vector3 velocity, float dash, float attack, float guard, float hurt)
        {
            for (int i=0;i<bones.Length;i++) bones[i].localRotation=bind[i];
            hips.localPosition=pelvis;
            float speed=Min(velocity.magnitude,Trial.Speed);
            float run=SmoothStep(0,1,InverseLerp(Trial.Speed*.31f,Trial.Speed,speed));
            weight=MoveTowards(weight,SmoothStep(0,1,InverseLerp(.04f,1.65f,speed)),dt*8);
            if (speed>.04f && dash<=0) direction=velocity.normalized;
            float distance=Lerp(.78f,1.53f,run)*height;
            cycle=Repeat(cycle+speed*dt/distance,1);
            float breath=Sin(time*2.8f);
            float charge=dash>0 ? Sin(PI*Pow(Clamp01(1-dash),.8f)) : 0;
            // Match the lead foot to the next ground contact while the body
            // is airborne and the underlying stride is nearly invisible.
            if (charge>.9f) cycle=Repeat(1-dash*Trial.DashTime*speed/distance,1);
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
            float counter=Cos(phase+Lerp(-.15f,.69f,run))*travel;
            float bodyTilt=run*travel*9+charge*26+strike*7+block*5-12*recoil;
            float bob=Cos(phase*2-1.55f)*Lerp(.009f,.022f,run);
            float sink=.009f+travel*(.029f+bob)+.091f*charge+(.044f*strike+.027f*block)*(1-weight);
            hips.position+=V(.016f*Sin(phase)*travel,-sink,.012f*strike);
            Turn(hips,0,7*counter+13*turn,1.8f*counter);
            Turn(spine,.48f*bodyTilt+.8f*breath,-8*counter+17*turn,-2*counter);
            Turn(chest,.52f*bodyTilt,-9*counter+17*turn+13*block,-4*turn);
            Turn(head,-bodyTilt*.8f+.7f*breath,8*counter-36*turn-11*block,3*turn);
            Step(leftLeg,-1,cycle,run,travel,charge,block,strike);
            Step(rightLeg,1,Repeat(cycle+.5f,1),run,travel,charge,block,strike);
            Arms(breath,counter,run,charge,block,strike,cut,recoil);
        }

        void Step(Limb leg,int side,float phase,float run,float travel,float charge,float block,float strike)
        {
            float stance=Lerp(.565f,.26f,run);
            float length=Lerp(.78f,1.53f,run);
            float push=SmoothStep(0,1,(phase/stance-.65f)/.35f);
            float swing=Clamp01((phase-stance)/(1-stance));
            float high=Sin(PI*swing);
            float forward=length*(stance*.48f-phase);
            // A cubic return keeps foot velocity continuous at lift and landing.
            forward+=length*SmoothStep(0,1,swing);
            float lift=high*Lerp(.062f,.155f,run)*(1.2f-.55f*swing);
            float toe=push*(1-SmoothStep(0,1,swing/.78f));
            float pitch=(toe*Lerp(26,51,run)-9*SmoothStep(0,1,(swing-.57f)/.40f))*direction.z;
            if (phase<stance*.2f) pitch=-9*direction.z*(1-phase/(stance*.2f));
            float lateral=side*.014f*(1-travel);
            float stagger=-side*(.034f+.058f*block+.054f*strike)*(1-travel);
            var p=root.TransformPoint(leg.rest)+V(lateral,0,stagger);
            var stride=direction*forward;
            // Do not let the legs cross when side stepping.
            stride.x=Clamp(stride.x,-.061f,.061f);
            // The ankle is well behind the front edge of the boot. Lift it
            // by the measured roll of this sole relative to model height.
            float angle=pitch*travel+(side==1 ? 55 : 0)*charge;
            float rise=angle<0 ? -.00045f*angle : angle*(.00214f-.000014f*angle);
            p+=Local(stride)*(height*travel)+V(0,lift*travel+rise,0);
            p+=V(0,(side==1 ? .145f : .045f)*charge,-side*.18f*charge);
            var q=root.rotation*Quaternion.Euler(angle,side*6,0);
            leg.Reach(p,Local(new Vector3(side*.14f,0,1)),q);
        }

        void Arms(float breath,float stride,float run,float dash,float block,float strike,float cut,float recoil)
        {
            var center=hips.position;
            float swing=-stride*(.064f+.058f*run);
            var left=center+V(-.192f,.035f+run*weight*.054f+.005f*breath,.14f+swing);
            var right=center+V(.185f,.026f+run*weight*.043f+.006f*breath,.103f-swing);
            left=Vector3.Lerp(left,center+V(-.228f,.105f,.04f),strike);
            left=Vector3.Lerp(left,center+V(-.081f,.173f,.234f),Max(block,dash));
            right=Vector3.Lerp(right,center+V(.19f,.07f,-.132f),dash);
            var arc=Vector3.Slerp(V(.267f,.308f,.069f),V(-.112f,.125f,.288f),cut);
            right=Vector3.Lerp(right,center+arc,strike);
            right+=V(.018f*recoil,.041f*recoil,0);
            leftArm.Reach(left,V(-.72f,-.54f,-1),root.rotation*Quaternion.Euler(-34-30*block,0,-9));
            if(!sword)
            {
                rightArm.Reach(right,V(1,-.35f,-.77f),root.rotation*Quaternion.Euler(-24-61*strike,0,11));
                return;
            }
            var orientation=root.rotation;
            var rest=V(.37f,-.75f,.55f+1.35f*swing);
            var active=Vector3.Slerp(V(.77f,.55f,.22f),V(-.83f,-.22f,.48f),cut);
            var blade=Vector3.Slerp(Vector3.Slerp(rest,V(.38f,-.78f,-.26f),dash),active,strike);
            var grip=Quaternion.FromToRotation(orientation*Vector3.forward,blade)*orientation;
            rightArm.Reach(right,V(1,-.35f,-.77f),grip);
            sword.position=rightArm.tip.position+grip*new Vector3(.003f,-.048f,.018f)*height;
            sword.rotation=grip*Quaternion.FromToRotation(new Vector3(.232f,-1.289f,.36f),Vector3.forward);
            shield.position=leftArm.tip.position+V(-.012f,-.014f,.034f);
            shield.rotation=orientation*Quaternion.Euler(4,16+25*Max(block,dash),3+breath);
        }
    }
}

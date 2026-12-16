using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    // The skeleton is imported as a Generic rig. Pose every joint relative to
    // its bind orientation, including when a warning interrupts a stride.
    internal sealed class BeastMotion : IGuardianMotion
    {
        readonly int id;
        readonly Transform model;
        readonly Joint torso, skull, chest, neck, crest;
        readonly Joint[] tail, hood, feelers, jaws;
        readonly Leg[] legs;
        float cycle;

        internal Transform Anchor { get; }

        internal BeastMotion(int id, Transform model)
        {
            this.id=id;
            this.model=model;
            var nodes=model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name)
            {
                foreach (var node in nodes) if (node.name==name) return node;
                throw new System.InvalidOperationException(model.name+" is missing joint "+name);
            }
            Joint Bind(string name) => new Joint(model,Find(name));
            Joint[] Chain(string name,int count)
            {
                var joints=new Joint[count];
                for (int i=0;i<count;i++) joints[i]=Bind(name+i);
                return joints;
            }

            Anchor=Find("Flare");
            torso=Bind("Torso");
            skull=Bind("Skull");
            if (id==4)
            {
                chest=Bind("Spine");
                neck=Bind("Neck");
                crest=Bind("Crest");
                hood=Chain("Hood",2);
                tail=Chain("Tail",3);
            }
            else
            {
                bool lion=id==1;
                chest=Bind(lion?"Chest":"Shell");
                if (lion) tail=Chain("Tail",6);
                else
                {
                    feelers=Chain("Feeler",2);
                    jaws=Chain("Mandible",2);
                }
                legs=new Leg[lion?4:6];
                for (int i=0;i<legs.Length;i++)
                    legs[i]=new Leg(Bind("Hip"+i),Bind("Knee"+i),Bind("Paw"+i),
                        lion && i>=2 ? Bind("Hock"+i) : null);
            }
            Play(0,0,0,0,1,0);
        }

        public void Play(float time, float dt, float run, float cast, float recovery, float hurt)
        {
            // Reach contact on release and let the guard unwind over recovery.
            float hit=cast>0 ? SmoothStep(0,1,InverseLerp(.72f,1,cast)) : 1-SmoothStep(0,1,recovery);
            float brace=cast>0 ? SmoothStep(0,1,cast/.65f)-hit : 0;
            float move=run*(1-brace-hit);
            if (id==4)
            {
                Serpent(time,move,brace,hit,hurt);
                return;
            }
            // Two stance widths per cycle. Match the stride distance to the
            // approach speed using each creature's gameplay scale.
            bool lion=id==1;
            float reach=lion ? .125f : .102f;
            float speed=3.7f / (lion ? 2.65f : 1.9f);
            cycle=Repeat(cycle+dt*move*speed/(4*reach),1);
            float beat=Sin(4*PI*cycle)*move;
            if (lion) Lion(time,move,beat,brace,hit,hurt);
            else Scarab(time,move,beat,brace,hit,hurt);

            // A cat trots on diagonal pairs. The six-legged gait alternates
            // two tripods, with the middle pair opposed to front and back.
            for (int i=0;i<legs.Length;i++)
            {
                bool opposite=(i==1 || i==2 || i==5);
                float phase=Repeat(cycle+(opposite ? .5f : 0),1);
                float swing=Max(0,phase*2-1);
                float lift=Sin(PI*swing)*move;
                float travel=(phase<.5f ? 1-4*phase : -Cos(PI*swing))*reach*move;
                bool front=i<2;
                float height=lift*(lion ? .068f : .045f);
                float pitch=-16*lift;
                if (lion)
                {
                    // Bring the wide sculpted stance under the shoulders in
                    // motion. Reach with both front paws during the pounce.
                    travel+=front ? -.112f*move+.147f*hit-.025f*brace-.073f*hurt : .044f*move+.07f*hit;
                    height+=front ? .039f*hit+.024f*hurt : .015f*hit;
                    if (front) pitch-=14*hit;
                }
                else
                {
                    travel+=.047f*hit-.028f*brace;
                    if (front)
                    {
                        travel-=.044f*move+.007f*hurt;
                        height+=.029f*brace;
                    }
                }
                legs[i].Step(model,travel,height,pitch);
            }
        }

        void Lion(float time,float move,float beat,float brace,float hit,float hurt)
        {
            float breath=Sin(3.6f*time);
            float sway=Sin(2*PI*cycle)*move;
            torso.Move(.013f*sway,.004f*breath+.011f*beat-.044f*brace+.014f*hit,
                -.057f*brace+.132f*hit-.046f*hurt);
            torso.Turn(2*beat-6*brace+3*hit-5*hurt,5*sway,3*sway+5*hurt);
            chest.Turn(-2*breath+16*brace-13*hit-7*hurt,-7*sway+7*brace,-4*sway);
            skull.Turn(2*breath-20*brace+18*hit-10*hurt,7*Sin(1.7f*time)-8*brace,3*breath-9*hurt);
            for (int j=0;j<tail.Length;j++)
            {
                float wave=Sin(3.3f*time-.64f*j);
                tail[j].Turn(3*Cos(4*time-.5f*j)+6*brace-7*hit,
                    (8+4*move)*wave+3*sway,5*wave+3*hurt);
            }
        }

        void Serpent(float time,float move,float brace,float hit,float hurt)
        {
            float coil=Sin(3.2f*time);
            float ripple=Sin(7*time)*move;
            torso.Move(.018f*coil+.046f*ripple,0,.014f*Cos(7*time)*move);
            torso.Turn(0,4*coil+7*ripple,0);
            chest.Turn(3*coil-22*brace+25*hit-10*hurt,4*coil,7*coil+7*ripple);
            neck.Turn(4*Cos(3.2f*time)-11*brace+17*hit,-7*brace+8*hit,
                -9*Sin(3.2f*time-.9f)-10*ripple+14*hurt);
            crest.Turn(8*brace-13*hit,5*coil,4*Sin(3.2f*time-1.6f));
            skull.Turn(6*coil+28*brace-15*hit-12*hurt,-9*coil-6*ripple,4*coil);
            foreach (var rib in hood)
            {
                float fan=Sign(rib.rest.x-crest.rest.x)*(4*coil+22*brace-16*hit);
                rib.Turn(0,fan,fan*.46f);
            }
            // Follow the flick of the blue tail tip with a travelling wave.
            for (int j=0;j<tail.Length;j++)
                tail[j].Turn(0,(8+5*move)*Sin(4*time-.8f*j),
                    tail[2].side*(4+3*Sin(5*time-j)+6*brace));
        }

        void Scarab(float time,float move,float beat,float brace,float hit,float hurt)
        {
            float sway=Sin(2*PI*cycle)*move;
            float breath=Sin(4.1f*time);
            torso.Move(.012f*sway,.004f*breath+.008f*beat-.015f*brace,
                -.048f*brace+.086f*hit-.038f*hurt);
            torso.Turn(2*beat-9*brace+8*hit-7*hurt,4*sway,4*sway+9*hurt);
            chest.Turn(1.6f+1.5f*breath+7*brace-2*hit,0,0);
            skull.Turn(4*breath-10*brace+7*hit,5*Sin(2*time),0);
            for (int j=0;j<2;j++)
            {
                float sign=jaws[j].side;
                jaws[j].Turn(0,sign*(6+4*breath+29*brace-12*hit),0);
                feelers[j].Turn(11*Sin(9*time+j)-22*brace-8*hit,
                    sign*(13*Sin(6*time+2*j)+22*brace-14*hit),0);
            }
        }

        internal sealed class Joint
        {
            internal readonly Transform node;
            internal readonly Vector3 rest;
            internal readonly float side;
            readonly Quaternion frame, inverse, bind;
            readonly Matrix4x4 offset;
            readonly Vector3 origin;

            internal Joint(Transform model,Transform node)
            {
                this.node=node;
                rest=model.InverseTransformPoint(node.position);
                side=Sign(rest.x);
                frame=Quaternion.Inverse(model.rotation)*node.rotation;
                inverse=Quaternion.Inverse(frame);
                bind=node.localRotation;
                origin=node.localPosition;
                offset=node.parent.worldToLocalMatrix*model.localToWorldMatrix;
            }

            internal void Move(float x,float y,float z) =>
                node.localPosition=origin+offset.MultiplyVector(new Vector3(x,y,z));

            internal void Turn(float x,float y,float z) =>
                node.localRotation=bind*inverse*Quaternion.Euler(x,y,z)*frame;

            internal void Aim(Quaternion root,Quaternion change) =>
                node.rotation=root*change*frame;
        }

        internal sealed class Leg
        {
            readonly Joint hip, knee, paw, hock;
            readonly Vector3 upper, lower, pole, ankle;
            readonly float thigh, shin;

            internal Leg(Joint hip,Joint knee,Joint paw,Joint hock)
            {
                this.hip=hip;
                this.knee=knee;
                this.paw=paw;
                this.hock=hock;
                ankle=(hock??paw).rest;
                upper=knee.rest-hip.rest;
                lower=ankle-knee.rest;
                pole=Vector3.ProjectOnPlane(upper,ankle-hip.rest).normalized;
                thigh=upper.magnitude;
                shin=lower.magnitude;
            }

            internal void Step(Transform model,float travel,float height,float pitch)
            {
                // Solve the knee in the original bend plane. The rear hock
                // extends the chain below it. Keep paws level during stance.
                var start=model.InverseTransformPoint(hip.node.position);
                var goal=ankle+new Vector3(0,height,travel);
                var axis=goal-start;
                float span=Clamp(axis.magnitude,Abs(thigh-shin)+.0001f,thigh+shin-.0001f);
                axis.Normalize();
                float along=(span*span+thigh*thigh-shin*shin)/(2*span);
                float rise=Sqrt(Max(0,thigh*thigh-along*along));
                var elbow=axis*along+Vector3.ProjectOnPlane(pole,axis).normalized*rise;
                var root=model.rotation;
                hip.Aim(root,Quaternion.FromToRotation(upper,elbow));
                knee.Aim(root,Quaternion.FromToRotation(lower,axis*span-elbow));
                hock?.Aim(root,Quaternion.Euler(pitch*.5f,0,0));
                paw.Aim(root,Quaternion.Euler(pitch,0,0));
            }
        }
    }
}

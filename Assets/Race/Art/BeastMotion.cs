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

        // Convert ground travel to bind-space lengths after the actor has
        // been scaled. A hatchling takes more steps over the same floor tile.
        internal static float Travel(Transform model,float distance,float dt,float move,float speed)
        {
            if (move<=0) return 0;
            float ground=distance<0 ? dt*move*speed : distance;
            return ground/Max(.001f,Abs(model.lossyScale.x));
        }

        public void Play(float time, float dt, float run, float cast, float recovery, float hurt, float distance=-1)
        {
            // Reach contact on release and let the guard unwind over recovery.
            float hit=cast>0 ? SmoothStep(0,1,InverseLerp(.72f,1,cast)) : 1-SmoothStep(0,1,recovery);
            float brace=cast>0 ? SmoothStep(0,1,cast/.65f)-hit : 0;
            float move=run*(1-brace-hit);
            float ground=Travel(model,distance,dt,move,id==4 ? 1.8f : 3.7f);
            if (id==4)
            {
                cycle=Repeat(cycle+ground/.79f,1);
                Serpent(time,move,brace,hit,hurt);
                return;
            }
            // A planted paw travels two reaches in half a cycle.
            bool lion=id==1;
            float reach=lion ? .14f : .128f;
            cycle=Repeat(cycle+ground/(4*reach),1);
            float beat=Sin(4*PI*cycle)*move;
            float flight=cast>0 ? 0 : recovery;
            float fold=lion ? Arc(flight,0,.55f) : 0;
            float extend=lion ? Arc(flight,.34f,.90f) : 0;
            if (lion) Lion(time,move,beat,brace,hit,hurt,fold,extend);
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
                float height=lift*(lion ? .082f : .063f);
                float pitch=lift*(lion ? 16-36*swing : -14);
                float lateral;
                if (lion)
                {
                    // Bring the wide sculpted stance under the shoulders in
                    // motion. Reach with both front paws during the pounce.
                    lateral=(front ? -.034f : -.017f)*move+.024f*lift;
                    travel+=front ? -.127f*move+.147f*hit-.025f*brace-.073f*hurt : .047f*move+.07f*hit;
                    height+=front ? .039f*hit+.024f*hurt : .015f*hit;
                    // Push off with the hind paws, collect them beneath the
                    // hips and put the reaching forepaws down first. Lifting
                    // the wrist keeps the forward target inside the IK span.
                    if (front)
                    {
                        travel+=-.115f*fold+.066f*extend;
                        height+=.108f*fold+.073f*extend;
                        lateral-=.032f*fold+.020f*extend;
                        pitch+=24*fold-16*extend-14*hit;
                    }
                    else
                    {
                        float push=Arc(flight,0,.43f), tuck=Arc(flight,.24f,1);
                        travel+=-.07f*push+.119f*tuck;
                        height+=.04f*push+.097f*tuck;
                        pitch+=21*push-28*tuck;
                    }
                }
                else
                {
                    // Sweep the middle tarsi out around their neighbours.
                    lateral=(i==2 || i==3 ? .045f : .021f)*lift;
                    travel+=.047f*hit-.028f*brace+(i>=4 ? .032f*move : 0);
                    if (front)
                    {
                        travel-=.078f*move+.007f*hurt;
                        height+=.029f*brace;
                    }
                }
                legs[i].Step(model,travel,height,pitch,lateral);
            }
        }

        static float Arc(float t,float start,float end) => Sin(PI*InverseLerp(start,end,t));

        void Lion(float time,float move,float beat,float brace,float hit,float hurt,float fold,float extend)
        {
            float breath=Sin(3.6f*time);
            float sway=Sin(2*PI*cycle)*move, reach=Cos(2*PI*cycle)*move;
            // The reaching shoulder advances against the opposite haunch.
            // Counter-rotate the mane so the eyes stay on the target.
            torso.Move(.013f*sway,.004f*breath+.014f*beat-.015f*move-.044f*brace+.014f*hit,
                -.057f*brace+.132f*hit-.046f*hurt);
            torso.Turn(2*beat-6*brace+3*hit-5*hurt-3*fold+4*extend,5*reach,3*sway+5*hurt);
            chest.Turn(-2*breath-3*beat+16*brace-13*hit-7*hurt,-13*reach+7*brace,-6*sway);
            skull.Turn(2*breath+2*beat-20*brace+18*hit-10*hurt,
                7*Sin(1.7f*time)*(1-move)+6*reach-8*brace,3*breath+2*sway-9*hurt);
            for (int j=0;j<tail.Length;j++)
            {
                float wave=Sin(3.3f*time-.64f*j);
                float flick=Sin(2*PI*cycle-.53f*j)*move;
                tail[j].Turn(3*Cos(4*time-.5f*j)+3*flick+6*brace-7*hit,
                    8*wave+5*flick-2*reach,5*wave+3*hurt);
            }
        }

        void Serpent(float time,float move,float brace,float hit,float hurt)
        {
            float coil=Sin(3.2f*time);
            // Push a lateral bend from the hood down the raised neck,
            // through the grounded coils and out to the fine tail tip.
            float wave=2*PI*cycle;
            float high=Sin(wave)*move, mid=Sin(wave-.93f)*move, low=Sin(wave-1.86f)*move;
            torso.Move(.018f*coil+.026f*low,0,0);
            torso.Turn(0,4*coil+8*low,0);
            chest.Turn(3*coil+6*move-22*brace+25*hit-10*hurt,4*coil+9*mid,7*coil+10*mid);
            neck.Turn(4*Cos(3.2f*time)-11*brace+17*hit,7*high-7*brace+8*hit,
                -9*Sin(3.2f*time-.9f)-11*mid+6*high+14*hurt);
            crest.Turn(-3*move+8*brace-13*hit,5*coil-6*low,4*Sin(3.2f*time-1.6f)-6*high);
            skull.Turn(6*coil-3*move+28*brace-15*hit-12*hurt,-9*coil-9*mid-4*high,4*coil);
            foreach (var rib in hood)
            {
                float fan=Sign(rib.rest.x-crest.rest.x)*(4*coil+9*move+22*brace-16*hit)+5*high;
                rib.Turn(0,fan,fan*.46f);
            }
            // Follow the flick of the blue tail tip with a travelling wave.
            for (int j=0;j<tail.Length;j++)
                tail[j].Turn(0,8*Sin(4*time-.8f*j)+(10+2*j)*Sin(wave-2.8f-.85f*j)*move,
                    tail[2].side*(4+3*Sin(5*time-j)+6*brace));
        }

        void Scarab(float time,float move,float beat,float brace,float hit,float hurt)
        {
            float sway=Sin(2*PI*cycle)*move, reach=Cos(2*PI*cycle)*move;
            float breath=Sin(4.1f*time);
            torso.Move(.012f*sway,.004f*breath+.008f*beat-.015f*brace,
                -.048f*brace+.086f*hit-.038f*hurt);
            torso.Turn(2*beat-9*brace+8*hit-7*hurt,-3*reach,-3*sway+9*hurt);
            chest.Turn(1.6f+1.5f*breath+2*beat+7*brace-2*hit,4*reach,2*sway);
            skull.Turn(4*breath-10*brace+7*hit,5*Sin(2*time)+3*reach,2*sway);
            for (int j=0;j<2;j++)
            {
                float sign=jaws[j].side;
                jaws[j].Turn(0,sign*(6+4*breath+5*sway+29*brace-12*hit),0);
                feelers[j].Turn(11*Sin(9*time+j)+8*sign*reach-22*brace-8*hit,
                    sign*(13*Sin(6*time+2*j)+9*move+22*brace-14*hit)+7*sway,0);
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

            internal void Step(Transform model,float travel,float height,float pitch,float lateral=0)
            {
                // Solve the knee in the original bend plane. The rear hock
                // extends the chain below it. Keep paws level during stance.
                var start=model.InverseTransformPoint(hip.node.position);
                var goal=ankle+new Vector3(hip.side*lateral,height,travel);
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

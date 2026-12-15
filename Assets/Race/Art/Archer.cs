using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        const string OliveCloth = "6A7037", Laurel = "464B29", Honey = "D68C25",
            Quilt = "A96220", Buckskin = "784529", Walnut = "462622",
            Loam = "51412E", Sienna = "C98965", Clay = "A5644B";

        static readonly Vector3 BowHand = V(-.532f,1.46f,.423f);
        static readonly Vector3 FreeHand = V(.407f,1.231f,.116f);
        static readonly Vector3 WestShoulder = V(-.266f,1.966f,0);
        static readonly Vector3 EastShoulder = V(.266f,1.966f,0);
        static readonly Vector3 WestElbow = V(-.435f,1.607f,.041f);
        static readonly Vector3 EastElbow = V(.442f,1.595f,-.06f);
        static readonly Vector3 HairTie = V(.036f,2.501f,-.135f);

        static Piece[] Archer()
        {
            var coat = new Carving(true);
            var head = new Carving(true);
            var cloak = new Carving(true);
            var bow = new Carving(true);
            var hair = new Carving(true);
            ArcherTunic(coat);
            ArcherCloak(coat,cloak);
            ArcherQuiver(coat);
            ArcherPortrait(head,hair);
            LaurelBow(bow);
            return new[] {
                new Piece(coat,"Quilted saffron doublet",V(0,1.33f,0)),
                new Piece(head,"Sunfall scout",V(0,2.123f,.015f)),
                new Piece(cloak,"Olive travelling cloak",V(0,2.043f,-.16f),true),
                ArcherSleeve(true), ArcherSleeve(false),
                ArcherBoot(-1), ArcherBoot(1),
                new Piece(bow,"The gilded bough",BowHand),
                new Piece(hair,"High ponytail",HairTie)
            };
        }

        // The two sleeve meshes are weighted once when the shared model is built.
        // Each instance supplies its own transforms, as for the three-bone mantle.
        static void PrepareArcher(ArtRig r, Piece[] model, Material shared)
        {
            Transform Sleeve(Piece part, Vector3 joint)
            {
                Transform arm = new GameObject(part.mesh.name).transform;
                arm.SetParent(r.chest,false);
                arm.localPosition = part.pivot-r.chestHome;
                Transform elbow = new GameObject("Elbow").transform;
                elbow.SetParent(arm,false);
                elbow.localPosition = joint-part.pivot;
                var skin = arm.gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = part.mesh;
                skin.sharedMaterial = shared;
                skin.bones = new[] {arm, elbow};
                skin.rootBone = arm;
                skin.quality = SkinQuality.Bone2;
                skin.localBounds = new Bounds(Vector3.zero, Vector3.one*2.14f);
                return arm;
            }
            r.left = Sleeve(model[3], WestElbow);
            r.right = Sleeve(model[4], EastElbow);
            r.bow = model[7].Attach(r.left.GetChild(0),WestElbow,shared);
            r.ponytail = model[8].Attach(r.head,model[1].pivot,shared);
        }

        static Piece ArcherSleeve(bool west)
        {
            var m = new Carving(true);
            Vector3 start = west ? WestShoulder : EastShoulder;
            Vector3 elbow = west ? WestElbow : EastElbow;
            Vector3 hand = west ? BowHand : FreeHand;
            Vector3 upper = elbow-start, lower = hand-elbow;
            Vector3 At(float t) => elbow+t*lower;
            var radial = Vector3.Cross(lower,Vector3.right).normalized;
            var normal = Vector3.Cross(radial,lower).normalized;
            m.Rod(Linen,start,elbow,.115f,.106f,12);
            Bead(m,Ivory,start,.119f,.122f,.13f);
            // Gathered linen above a rolled cuff.
            for (int i=0;i<4;i++)
            {
                float t=.203f+i*.186f;
                m.Rod(i%2==0 ? Ivory : "E8CDA5",start+upper*t,start+upper*(t+.261f),
                    .093f+.007f*i,.128f-.004f*i,11);
            }
            m.Rod(Linen,At(-.084f),At(.126f),.111f,.13f,11);
            m.Rod(Ivory,At(.058f),At(.202f),.137f,.116f,12);
            m.Rod(Sienna,At(.148f),hand,.085f,.062f,10);
            m.Rod(Walnut,At(.303f),At(.903f),.094f,.064f,12);
            for (int k=0; k<3; k++)
            {
                float f=.314f+k*.21f;
                float w=.098f-k*.011f;
                m.Rod(k==1 ? Buckskin : Leather,At(f),At(f+.145f),w,w-.006f,10);
                m.Rod(k==1 ? Bronze : Gilt,At(f),At(f+.028f),w+.002f,w+.002f,10,.08f);
            }
            Seam(m,Buckskin,t=>At(.35f+.42f*t)+(.095f-t*.015f)*
                (normal*Cos(t*PI*3)+radial*Sin(t*PI*3)),.012f,19);
            if (west)
            {
                Bead(m,Sienna,hand+V(.019f,-.002f,-.036f),.076f,.104f,.066f);
                for(int i=0;i<4;i++)
                {
                    var finger = hand+V(-.051f,.072f-i*.043f,-.02f);
                    m.Rod(Sienna,finger,finger+V(.015f,-.008f,.071f),.022f,.02f,7);
                    m.Rod(Sienna,finger+V(.015f,-.008f,.071f),finger+V(.076f,-.02f,.064f),.021f,.016f,7);
                }
                m.Rod(Sienna,hand+V(.092f,.01f,-.029f),hand+V(.022f,.091f,.052f),.027f,.021f,8);
            }
            else
            {
                Bead(m,Sienna,hand,.061f,.099f,.069f);
                for(int i=0;i<4;i++)
                {
                    Vector3 p=hand+V(.007f,-.05f,.057f-i*.031f);
                    var knuckle=p+V(-.02f,-.072f+.008f*Abs(i-1),.024f);
                    m.Rod(Sienna,p,knuckle,.019f,.016f,7);
                    m.Rod(Sienna,knuckle,knuckle+V(-.033f,-.016f,0),.016f,.013f,6);
                }
                m.Rod(Sienna,hand+V(-.029f,.032f,.032f),hand+V(-.068f,-.047f,.106f),.026f,.017f);
            }
            var piece = new Piece(m,west ? "Bow sleeve" : "Free sleeve",start,true);
            Vector3[] p0 = piece.mesh.vertices;
            var weights = new BoneWeight[p0.Length];
            var bisector = (upper.normalized+lower.normalized).normalized;
            for (int i=0;i<p0.Length;i++)
            {
                float weight = SmoothStep(0,1,.5f + Vector3.Dot(p0[i]-upper,bisector)/.156f);
                weights[i] = new BoneWeight {boneIndex0=0,boneIndex1=1,weight0=1-weight,weight1=weight};
            }
            piece.mesh.bindposes = new[] {Matrix4x4.identity,Matrix4x4.Translate(-upper)};
            piece.mesh.boneWeights = weights;
            return piece;
        }

        // Solve in chest coordinates so a twisting torso never loses its hand
        // attachments. The pole is the preferred outside bend for each elbow.
        static Quaternion ArcherReach(Transform arm,Vector3 shoulder,Vector3 joint,Vector3 hand,
            Vector3 target,Vector3 pole)
        {
            Vector3 upper=joint-shoulder, lower=hand-joint, delta=target-shoulder;
            float d=Clamp(delta.magnitude,Abs(upper.magnitude-lower.magnitude)+.003f,
                          upper.magnitude+lower.magnitude-.003f);
            Vector3 line=delta.normalized;
            float along=(d*d+upper.sqrMagnitude-lower.sqrMagnitude)/(2*d);
            Vector3 offset=Vector3.ProjectOnPlane(pole,line).normalized;
            Vector3 bend=line*along + offset*Sqrt(Max(.0001f,upper.sqrMagnitude-along*along));
            var shoulderPose=Quaternion.FromToRotation(upper,bend);
            var forearmPose=Quaternion.FromToRotation(lower,d*line-bend);
            arm.localRotation=shoulderPose;
            arm.GetChild(0).localRotation=Quaternion.Inverse(shoulderPose)*forearmPose;
            return forearmPose;
        }

        static void AnimateArcher(ArtRig r,float time,float run,float cast,float hurt,float power)
        {
            float dt=Clamp(time-r.lastPhase,0,.1f);
            r.lastPhase=time;
            r.running=MoveTowards(r.running,run,10*dt);
            run=r.running;
            r.gait+=14.1f*dt*run;
            float swing=Sin(r.gait)*run, lift=Cos(r.gait)*run;
            float breath=Sin(3.31f*time), wind=Sin(4.1f*time-.3f);
            float beat=Sin(PI*Pow(Clamp01(cast),1.7f));
            float fan=Sin(PI*Pow(Clamp01(power),1.41f));
            float pose=Max(beat,fan);
            float sweep=fan*Sin(2*PI*(1-power));
            float lean=run*8-12*hurt-4*fan;
            float yaw=6*swing+pose*20+13*sweep;
            r.chest.localPosition=r.chestHome+V(.018f*swing,.013f*breath+.052f*Abs(lift)-.046f*hurt,.017f*pose);
            r.chest.localRotation=Quaternion.Euler(lean,yaw,-2*swing+5*hurt-4*sweep);
            r.head.localRotation=Quaternion.Euler(-4-.73f*lean+1.15f*breath,-yaw*.82f,wind*1.9f);
            r.ponytail.localRotation=Quaternion.Euler(4*breath+11*run+10*Sin(r.gait-.83f)*run+
                10*fan,7*wind-10*swing-10*pose,3*wind+4*pose);

            Vector3 bowRest=BowHand+V(0,.012f*breath+.05f*run,.11f*swing);
            Vector3 bowTarget=Vector3.Lerp(bowRest,V(-.368f-.097f*sweep,1.964f+.049f*fan,.773f),pose);
            Quaternion forearm=ArcherReach(r.left,WestShoulder,WestElbow,BowHand,bowTarget,V(-.52f,-.85f,-.74f));
            r.bow.localRotation=Quaternion.Inverse(forearm)*
                Quaternion.Euler(-lean+5*swing+4*pose,-54f+37*pose,5+9*run+16*pose+22*sweep);
            Vector3 freeRest=FreeHand+V(.053f*run,.071f*run,-.206f*swing);
            Vector3 freeTarget=Vector3.Lerp(freeRest,V(.116f+.063f*sweep,2.045f,.277f-.037f*fan),pose);
            ArcherReach(r.right,EastShoulder,EastElbow,FreeHand,freeTarget,
                V(.73f+.88f*pose,-.073f*run,-.92f+.51f*pose));
            r.mantle.localRotation=Quaternion.Euler(-lean*.54f, -3*swing, -2*wind);
            r.mid.localRotation=Quaternion.Euler(5*wind+11*run+7*pose,3*swing-7*pose,4*breath+3*fan);
            r.hem.localRotation=Quaternion.Euler(6+5*breath+26*run+11*pose,
                6*wind-11*pose,6*Sin(r.gait-1.34f)*run+4*wind);
            Leg(r.footL,r.leftHome,swing,lift);
            Leg(r.footR,r.rightHome,-swing,-lift);
        }
    }
}

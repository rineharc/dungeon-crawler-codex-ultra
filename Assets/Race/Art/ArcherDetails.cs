using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        const string Buckskin = "784529", Walnut = "462622";
        static readonly Vector3 BowHand = V(-.532f,1.46f,.423f);
        internal static readonly Vector3 DrawRest = V(0,0,-.349f);

        internal static void EquipArcher(ArtRig rig)
        {
            const string key = "Sunfall equipment";
            if (!Library.TryGetValue(key, out var parts) || !parts[0].mesh)
            {
                var cloak = new Carving(true);
                var quiver = new Carving(true);
                var bow = new Carving(true);
                var thread = new Carving(true);
                ArcherCloak(cloak);
                ArcherQuiver(quiver);
                LaurelBow(bow,thread);
                parts = new[] {
                    new Piece(cloak,"Olive travelling cloak",V(0,2.043f,-.16f),true),
                    new Piece(quiver,"Sunfall quiver",V(0,2.03f,0)),
                    new Piece(bow,"The gilded bough",BowHand),
                    Bowstring(thread)
                };
                Library[key] = parts;
            }

            var shared = Weave;
            rig.mantle = parts[0].Drape(rig,shared);
            rig.quiver = parts[1].Attach(rig.chest,parts[1].pivot,shared);
            rig.bow = parts[2].Attach(rig.left,BowHand,shared);
            rig.draw = Stage.Node("Draw",rig.bow,DrawRest);
            var skin = Stage.Node(parts[3].mesh.name,rig.bow).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = parts[3].mesh;
            skin.sharedMaterial = shared;
            skin.bones = new[] { rig.bow, rig.draw };
            skin.rootBone = rig.bow;
            skin.localBounds = new Bounds(V(0,0,-.6f), V(3,3,3));
        }

        // Only the middle of the thread moves independently of the bow.
        // Each player animates its sockets while sharing the same mesh.
        static Piece Bowstring(Carving thread)
        {
            var piece = new Piece(thread,"Sun thread",BowHand,true);
            var points = piece.mesh.vertices;
            var weights = new BoneWeight[points.Length];
            for (int i=0;i<points.Length;i++)
                weights[i] = new BoneWeight { boneIndex0=Abs(points[i].y)<.04f ? 1 : 0, weight0=1 };
            piece.mesh.boneWeights = weights;
            piece.mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.Translate(-DrawRest) };
            return piece;
        }

        static void LaurelBow(Carving m, Carving thread)
        {
            // Fine ivory and gilt ornament pick out the double curve in silhouette.
            m.Rod(Walnut,BowHand-Vector3.up*.22f,BowHand+Vector3.up*.22f,.033f,.033f,10);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 Arc(float t) => BowHand+V(.02f*s*t,s*(.151f+1.077f*t),
                    .115f*Sin(t*PI*1.897f)-.235f*t+.031f*Sin(9*t));
                Seam(m,Buckskin,Arc,.041f,32,0,.37f);
                Seam(m,Gilt,t=>Arc(t)+Vector3.forward*(.034f-.021f*t),.009f,24,.25f,.46f);
                for(int j=0;j<6;j++)
                {
                    float t=.029f+j*.019f;
                    m.Rod(j==0 || j==5 ? Gilt : Ivory,Arc(t),Arc(t+.019f),.046f,.046f,8,.06f);
                }
                Seam(m,Gilt,t=>Arc(.887f+.113f*t),.025f,6,.12f,.59f);
                Bead(m,Gleam,Arc(.91f),.026f,.039f,.03f,.16f,8);
                m.Kite(Gilt,Arc(.971f),Arc(1)+V(0,s*.037f,.03f),V(.032f,0,0),.028f,.56f,.18f);
                thread.Rod(Linen,Arc(.907f),BowHand+DrawRest,.006f,.006f,5,.34f);
            }
        }

        static void ArcherQuiver(Carving m)
        {
            Vector3 a=V(.048f,1.335f,-.393f), b=V(.386f,2.018f,-.287f);
            Vector3 Body(float t) => Vector3.LerpUnclamped(a,b,t);
            // The two leather tabs bridge the cloak and the shoulder strap
            // when the upper body turns away from the viewer.
            foreach (float y in new[]{.2f,.88f})
            {
                var anchor=Body(y);
                var seam=V(.08f,anchor.y+.09f,.17f);
                m.Panel(Walnut,1,5,(u,v) => Vector3.Lerp(anchor,seam,v)
                    +V(0,(u-.5f)*.093f+.023f*Sin(PI*v),0),0,true);
            }
            m.Rod(Walnut,a,b,.103f,.144f,12);
            m.Rod(Buckskin,Body(.09f),Body(.874f),.118f,.146f,12);
            m.Rod(Sole,Body(.917f),Body(1.024f),.16f,.16f,14);
            foreach (float y in new[]{.047f,.196f,.881f,.99f})
            {
                float r=.117f+.046f*y;
                m.Rod(Gilt,Body(y),Body(y+.032f),r,r,12,.18f);
            }
            for (int i=0;i<7;i++)
            {
                float angle=i*2.4f;
                var radial=V(Cos(angle),-.32f*Cos(angle),Sin(angle));
                Vector3 end=Body(1.39f+.047f*Sin(angle))+radial*.147f;
                Vector3 foot=b+radial*.085f;
                m.Rod(Walnut,foot,end,.013f,.011f,6);
                Vector3 d=Vector3.Lerp(foot,end,.391f);
                m.Kite(i%3==0 ? Linen : Ivory,d,end,V(.039f,-.015f,0),.015f,.771f);
                m.Kite(Linen,d,end,V(0,0,.04f),.013f,.749f);
            }
        }
    }
}

#if STARFALL_QA
using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        static void CheckGuardians()
        {
            var root=new GameObject("Guardian QA");
            try
            {
                var melee=CheckGuardian("melee",7,root.transform);
                var ranged=CheckGuardian("ranged",5,root.transform);
                Require(ranged.x>melee.x,"ranged wingspan");
                Debug.Log($"STARFALL QA guardians passed • melee {melee:F2} • ranged {ranged:F2}");
            }
            finally
            {
                root.SetActive(false);
                Destroy(root);
            }
        }

        static Vector3 CheckGuardian(string kind,int count,Transform root)
        {
            var actor=Art.Create(kind,root).GetComponent<ArtRig>();
            var idle=Art.Create(kind,root).GetComponent<ArtRig>();
            Require(actor && idle && actor!=idle && actor.renderers.Length==count &&
                idle.renderers.Length==count,kind+" rig");
            if (kind=="melee")
                Require(actor.footL && actor.footR && actor.footL.position.y>.75f &&
                    actor.footR.position.y>.75f,"melee hip pivots");
            for (int i=0;i<count;i++)
            {
                var mesh=actor.renderers[i].GetComponent<MeshFilter>()?.sharedMesh;
                Require(mesh && mesh.vertexCount>0 && mesh==idle.renderers[i].GetComponent<MeshFilter>()?.sharedMesh,
                    kind+" shared mesh");
            }

            // The second guardian stays idle at the same phase. Breathing and
            // hovering alone must not pass the motion checks.
            int frame=0;
            string transformError=kind+" transform",shaderError=kind+" shader",flashError=kind+" damage flash and restore";
            float Pose(float run=0,float cast=0,float hurt=0)
            {
                float time=++frame/30f;
                Art.Animate(actor.transform,time,run,cast,hurt);
                Art.Animate(idle.transform,time,0,0,0);
                Require(actor.flare.activeSelf==(cast>0) && !idle.flare.activeSelf,kind+" warning flare");
                float angle=0;
                for (int i=0;i<count;i++)
                {
                    var part=actor.renderers[i];
                    var reference=idle.renderers[i];
                    var mat=part.sharedMaterial;
                    Require(mat && mat.shader && mat.shader.isSupported && mat.passCount>0 &&
                        !mat.shader.name.Contains("InternalErrorShader"),shaderError);
                    Require((mat!=reference.sharedMaterial)==(hurt>.48f),flashError);
                    var matrix=part.transform.localToWorldMatrix;
                    for (int j=0;j<16;j++) Require(Finite(matrix[j]),transformError);
                    // The dial gains travel while charging. Compare its speed
                    // after recovery below, since its angle stays ahead of idle.
                    if (kind!="ranged" || part.transform!=actor.mantle)
                        angle=Mathf.Max(angle,Quaternion.Angle(part.transform.rotation,reference.transform.rotation));
                }
                return angle;
            }

            Pose();
            var bounds=actor.renderers[0].bounds;
            foreach (var part in actor.renderers) bounds.Encapsulate(part.bounds);
            var size=bounds.size;
            Require(Finite(size.sqrMagnitude) && size.y>2.1f && size.y<3.6f &&
                size.x>1 && size.x<6 && size.z>0 && size.z<4,kind+" idle bounds "+size);

            float stride=0,windup=0;
            for (int i=0;i<18;i++) stride=Mathf.Max(stride,Pose(run:1));
            Require(stride>3,kind+" run");
            for (int i=0;i<10;i++) Pose();
            for (int i=1;i<=18;i++) windup=Mathf.Max(windup,Pose(cast:i/18f));
            Require(windup>8,kind+" windup");
            float DialLead() => Quaternion.Angle(actor.mantle.localRotation,idle.mantle.localRotation);
            float lead=DialLead();
            for (int i=0;i<15;i++) Pose();
            Require(Pose()<1,kind+" recovery");
            if (kind=="ranged") Require(lead>15 && Mathf.Abs(lead-DialLead())<.1f,"dial recovery speed");
            Pose(hurt:1);
            Pose();
            return size;
        }
    }
}
#endif

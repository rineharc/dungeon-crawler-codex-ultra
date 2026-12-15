using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Starfall
{
    // The trial owns the marker, its interaction radius and its consumed state.
    // Only the model and the light above its plinth move.
    internal sealed class CourtRelic : MonoBehaviour
    {
        static readonly int Phase=Shader.PropertyToID("_Phase");
        static readonly int Emission=Shader.PropertyToID("_EmissionColor");
        static readonly int Albedo=Shader.PropertyToID("_BaseColor");
        static Material spring;

        Transform model, active, jewel, dial;
        Transform[] glints;
        MeshRenderer[] surfaces;
        MeshRenderer ripples;
        PortalVeil veil;
        MaterialPropertyBlock tint;
        Vector3 home, socket;
        float lastPose=float.NaN, spentAt, dialAngle;
        bool spent;

        internal static CourtRelic Spawn(string kind, Transform parent, string color)
        {
            string asset=kind switch {
                "switch"=>"Seal", "upgrade"=>"Blessing", "heal"=>"Healing", "exit"=>"Portal",
                _=>throw new ArgumentException("Unknown court marker "+kind)
            };
            var prefab=Resources.Load<GameObject>("Sunfall/Relics/"+asset);
            if (!prefab) throw new InvalidOperationException("Missing Sunfall "+asset);
            var relic=Stage.Node(asset,parent).gameObject.AddComponent<CourtRelic>();
            relic.Setup(prefab,kind,color);
            relic.Pose(0,false);
            return relic;
        }

        void Setup(GameObject prefab,string kind,string color)
        {
            model=Instantiate(prefab,transform,false).transform;
            model.name="Model";
            active=Stage.Node("Active",transform);
            // Sit just above the floor inlay. The arch frames the back of the exit circle.
            home=new Vector3(0,.032f,kind=="exit" ? .58f : 0);
            model.localPosition=active.localPosition=home;
            surfaces=model.GetComponentsInChildren<MeshRenderer>();
            tint=new MaterialPropertyBlock();
            switch (kind)
            {
                case "exit":
                    // Match the clear aperture of the imported ring.
                    veil=new PortalVeil(active,new Vector3(0,2.376f,-.035f),1.447f);
                    break;
                case "switch":
                    dial=model.Find("Dial");
                    Look.Glow(active,Vector3.up*1.08f,color,.83f);
                    break;
                case "upgrade":
                    jewel=model.Find("Jewel");
                    socket=jewel.localPosition;
                    Look.Glow(active,Vector3.up*1.68f,color,1.1f);
                    break;
                case "heal":
                    // Reuse the actual scalloped water surface for the ripple pass.
                    if (!spring) spring=new Material(Resources.Load<Shader>("Sunfall/Spring")) {name="Spring"};
                    var pool=model.Find("Pool").GetComponent<MeshFilter>();
                    var layer=Stage.Node("Ripples",active);
                    layer.gameObject.AddComponent<MeshFilter>().sharedMesh=pool.sharedMesh;
                    ripples=layer.gameObject.AddComponent<MeshRenderer>();
                    ripples.sharedMaterial=spring;
                    ripples.shadowCastingMode=ShadowCastingMode.Off;
                    break;
            }
            if (veil==null)
            {
                glints=new Transform[dial ? 2 : 7];
                for (int i=0;i<glints.Length;i++)
                    glints[i]=Stage.Gem(active,i%3==2 ? "FFF7CD" : color,Vector3.zero,Vector3.one,1.75f);
            }
            LightSurface(false);
        }

        void LightSurface(bool used)
        {
            tint.Clear();
            tint.SetVector(Albedo,used ? new Vector4(.54f,.48f,.43f,1) : new Vector4(1.49f,1.37f,1.28f,1));
            tint.SetColor(Emission,used ? Color.black : Color.white*(jewel ? .86f : .48f));
            foreach (var part in surfaces) part.SetPropertyBlock(tint);
            tint.Clear();
        }

        internal void Pose(float time,bool used)
        {
            if (time==lastPose && spent==used) return;
            lastPose=time;
            if (veil!=null) { veil.Pose(time); return; }
            if (used!=spent)
            {
                spent=used;
                spentAt=time;
                if (dial) dialAngle=dial.localEulerAngles.y;
                active.gameObject.SetActive(!spent);
                LightSurface(spent);
                model.localPosition=home;
            }
            if (spent)
            {
                // Settle below the stonework, leaving just the inlay underfoot.
                float depth=jewel ? 2.4f : dial ? 1.12f : 1.52f;
                float drop=SmoothStep(0,1,(time-spentAt)/.48f);
                model.localPosition=home-Vector3.up*(depth*drop);
                if (dial) dial.localRotation=Quaternion.Euler(0,dialAngle+90*drop,0);
                return;
            }
            if (jewel)
            {
                jewel.localRotation=Quaternion.Euler(0,time*42,0);
                jewel.localPosition=socket+Vector3.up*(.16f+.08f*Sin(time*3.5f));
            }
            if (dial) dial.localRotation=Quaternion.Euler(0,time*24,0);
            if (ripples)
            {
                tint.SetFloat(Phase,time);
                ripples.SetPropertyBlock(tint);
            }
            for (int i=0;i<glints.Length;i++)
            {
                float age=Repeat(time*.62f+i*.381966f,1);
                float a=dial ? i*PI+time*1.35f : i*2.4f-time*.87f;
                float r=dial ? .48f : jewel ? .47f : .13f+.41f*age;
                float y=dial ? 1.07f : jewel ? 1.25f+age*1.2f : 1.39f+1.7f*age*(1-age);
                float size=dial ? .085f : .069f*Sin(PI*age);
                var tr=glints[i];
                tr.localPosition=new Vector3(r*Cos(a),y,r*Sin(a));
                tr.localScale=new Vector3(size,size*1.78f,size);
                tr.localRotation=Quaternion.Euler(0,110*time+30*i,0);
            }
        }
    }
}

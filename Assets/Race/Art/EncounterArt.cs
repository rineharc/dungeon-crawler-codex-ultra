using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    // A single optical cue for usable objects. The red dial has its own
    // countdown and footprint. Neither the ring nor the mesh owns collision.
    internal sealed class EncounterArt
    {
        static readonly float[] Size={1.5f,2.3f,1.9f,2.16f,2.57f,2.31f,1.68f,2.64f,2.13f,2.49f};
        readonly Trial.Encounter item;
        readonly Transform root,body,active,spark;
        readonly Vector3 home;
        readonly float size,heading;
        readonly Renderer surface;
        readonly PortalVeil veil;
        float consumed=-1;

        internal EncounterArt(Trial.Encounter item,Transform parent)
        {
            this.item=item;
            int id=item.id;
            root=Stage.Node("Encounter "+id,parent,parent.InverseTransformPoint(Stage.At(item.pos)));
            size=Size[id-11];
            heading=id==11 || id==12 ? 155 : 180;
            home=Vector3.up*(id==13 ? -.054f : id==14 ? -.235f : .025f);
            body=Expansion.Place(id,root,home,heading,size);
            surface=body.GetComponentInChildren<Renderer>();
            if (id==18) veil=new PortalVeil(body,new Vector3(0,.49f,0),.31f,corrupted:true);
            active=Stage.Node("Inlay",root);
            var stone=new Stonework();
            string color=id==14 ? Stage.Red : id==17 || id==18 ? "D293FF" : Stage.Gold;
            float radius=id==14 ? 1.26f : 1.31f;
            stone.Ring(Vector3.up*.045f,radius,.033f,color,48,.58f);
            stone.Ring(Vector3.up*.04f,radius+.068f,.046f,"A97544",48,0);
            stone.Attach(active,false);
            spark=Stage.Gem(active,color,Vector3.zero,new Vector3(.09f,.16f,.09f),1.3f);
            Look.Glow(spark,Vector3.zero,color,.64f);
        }

        internal void Pose(float phase)
        {
            if (item.used && consumed<0)
            {
                consumed=phase;
                active.gameObject.SetActive(false);
                var spent=new MaterialPropertyBlock();
                spent.SetVector("_BaseColor",new Vector4(.54f,.49f,.46f,1));
                surface.SetPropertyBlock(spent);
            }
            if (!root.gameObject.activeInHierarchy) return;
            int id=item.id;
            veil?.Pose(phase);
            float turn=0,lift=0;
            if (item.used)
            {
                float f=SmoothStep(0,1,(phase-consumed)/.44f);
                if (id==13) lift=-f*.067f;
                else if (id==15) turn=90*f;
                else if (id==16 || id==17 || id==18 || id==11)
                {
                    turn=(id==16 ? 35 : 115)*f;
                    body.localScale=Vector3.one*(size*(1-f));
                    lift=(id==16 ? -.26f : .38f)*Sin(PI*f);
                    if (f>=1) root.gameObject.SetActive(false);
                }
            }
            else
            {
                if (id==17) { turn=phase*38; lift=.27f+.07f*Sin(phase*2.3f); }
                if (id==14 && item.warning>0)
                {
                    turn=(.85f-item.warning)*400;
                    lift=.052f*(1+Sin(phase*24));
                    active.localScale=Vector3.one*(1+.09f*Sin(phase*24));
                }
                float angle=phase*1.6f+id;
                spark.localPosition=new Vector3(Cos(angle)*1.27f,.19f+.06f*Sin(3*angle),Sin(angle)*1.27f);
                spark.localRotation=Quaternion.Euler(0,angle*115,0);
            }
            body.localPosition=home+Vector3.up*lift;
            body.localRotation=Quaternion.Euler(0,heading+turn,0);
        }
    }
}

using UnityEngine;

namespace Starfall
{
    public sealed class Chamber : MonoBehaviour
    {
        public string designId;
        public string[] tiles;
        public string accent;
        static readonly string[] Slabs = {"465878","506484","4B6080","506989","455B7D","536889"};
        static readonly string[] Caps = {"2C3959","304564","293858","2A395C"};
        static readonly string[] Growth = {"fern","fern","crystal","rubble","fern","rubble"};

        void OnDrawGizmosSelected()
        {
            if (tiles == null || Application.isPlaying) return;
            for (int row = 0; row < tiles.Length; row++)
            for (int x = 0; x < tiles[row].Length; x++)
            {
                bool open = tiles[row][x]=='.';
                Gizmos.color = open ? new Color(.22f,.66f,.66f) : new Color(.15f,.19f,.3f);
                Gizmos.DrawCube(transform.TransformPoint((x-6)*2,0,(6-row)*2),new Vector3(1.94f,open?.04f:1,1.94f));
            }
        }

        public void Build(Trial t, int i)
        {
            var mesh = new Stonework();
            var rng = new System.Random(i * 231 + 7);
            Vector2Int offset = Trial.Cell(t.Center(i));
            mesh.Block(new Vector3(0,-.18f,0),25.93f,25.93f,4.4f,"1F2842",.14f);
            for (int y = -6; y <= 6; ++y)
            for (int x = -6; x <= 6; ++x)
            {
                var p = new Vector3(2*x,0,2*y);
                int ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                bool rim = ax == 6 || ay == 6;
                bool port = rim && (ax == 2 || ay == 2);
                if (t.floor.Contains(offset + new Vector2Int(x,y)))
                {
                    mesh.Block(p,1.966f,1.966f,.25f,Slabs[rng.Next(Slabs.Length)],.046f);
                    // Small chips by the seams and brass corner pins break up long galleries.
                    if (ax>0 && ay>0 && rng.Next(5)==0)
                    {
                        float side=rng.Next(2)==0?-1:1;
                        mesh.Block(p+new Vector3(.74f*side,.01f,.72f),.16f,.19f,.02f,"394C66",0,0,36);
                        mesh.Block(p+new Vector3(.58f*side,.01f,.63f),.07f,.08f,.02f,"304362",0,0,13);
                    }
                    if (ax==1 && ay==1)
                        mesh.Block(p+new Vector3(-.8f*x,.014f,-.8f*y),.16f,.16f,.05f,accent,.02f,.15f,45);
                    if (ax==0 && ay==0)
                    {
                        mesh.Ring(p+Vector3.up*.019f,1.61f,.045f,accent,24,.11f);
                        mesh.Ring(p+Vector3.up*.018f,1.48f,.034f,accent,8,.13f);
                        mesh.Ring(p+Vector3.up*.017f,.92f,.055f,accent,4,.22f);
                    }
                    if ((ax==0 && ay%2==0 || ay==0 && ax%2==0))
                    {
                        mesh.Ring(p+Vector3.up*.012f,.29f,.052f,accent,4,.12f);
                        mesh.Ring(p+Vector3.up*.014f,.105f,.1f,accent,4,.25f);
                    }
                    if (rim || (ax == 5 && ay == 1) || (ay == 5 && ax == 1))
                        mesh.Block(p+Vector3.up*.01f,ax>=5?.11f:1.94f,ax>=5?1.94f:.11f,.025f,accent,0,.22f);
                    continue;
                }

                float h = (rim ? .94f : .67f) + rng.Next(3)*.09f;
                mesh.Block(p + Vector3.up*(h-.2f),1.96f,1.96f,h+.25f,"263450",.085f);
                mesh.Block(p + Vector3.up*h,1.96f,1.96f,.28f,Caps[rng.Next(Caps.Length)],.07f);
                if (port || (ax == 6 && ay == 6) || (!rim && rng.Next(15)==0))
                {
                    string prop = port ? "brazier" : "pillar";
                    var detail = Art.Create(prop, transform);
                    detail.localPosition = p + Vector3.up*h;
                    detail.localScale = Vector3.one * (port ? .82f : .72f);
                }
                else if (rng.Next(100) < (rim ? 31 : 48))
                {
                    var detail = Art.Create(Growth[rng.Next(Growth.Length)],transform);
                    detail.localPosition = p + Vector3.up*h;
                    detail.localRotation = Quaternion.Euler(0,rng.Next(360),0);
                    detail.localScale *= .65f + rng.Next(55)*.01f;
                }
            }
            mesh.Attach(transform);
        }
    }
}

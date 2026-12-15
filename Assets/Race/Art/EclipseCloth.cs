using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        // Both the star chart and the seams sample the cut of the cloth itself.
        // u follows the weft, v measures distance from collar to hem.
        static void StarChart(Carving cape)
        {
            Vector3 Cut(float u, float v)
            {
                float q = 2*u-1;
                float fold = Sin(25*u+v*1.4f) + .5f*Sin(47*u-2*v);
                float wind = v*v;
                float scallop = .072f*Sin(17*u)+.034f*Cos(41*u);
                float x = q*(.365f + .166f*wind) - .182f*wind + .026f*Sin(v*5f);
                float y = 2.059f-.085f*q*q - v*(1.70f-.143f*q+scallop);
                float z = -.203f - v*.172f - wind*.382f + q*q*(.19f+.134f*v)
                          + fold*(.024f+.021f*v) + q*.063f*wind;
                return V(x,y,z);
            }
            cape.Panel(Silk,40,13,Cut,0,true);
            // A separate windward tail leaves a sliver of daylight and flutters
            // over the left half of the longer garment.
            Vector3 Tail(float u, float v)
            {
                float drift = v*v;
                return Cut(u*.46f,v*.91f) + V(-.212f*drift*(1-u),u*.192f*v,-.062f+.14f*u-.018f*Sin(u*9))
                       + V(0,.075f,-.059f)*drift;
            }
            cape.Panel(Fold,15,12,Tail,0,true);
            Seam(cape,Ochre,t=>Tail(.035f,t),.009f,17,.15f);
            Seam(cape,Thread,t=>Tail(t,.984f),.01f,18,.23f);
            Seam(cape,Thread,t=>Tail(.983f,t),.01f,12,.21f);
            Seam(cape,Thread,t=>Cut(t,.99f),.013f,40,.3f);
            Seam(cape,Ochre,t=>Cut(t,.945f),.006f,36,.19f);
            Seam(cape,Thread,t=>Cut(.987f,t),.012f,14,.24f);
            Seam(cape,Ochre,t=>Cut(.936f,t),.006f,14,.13f);

            // Bright guide stars form a large angular network at play distance.
            // Each segment follows the folds, including those over the tail.
            Vector3 MapPoint(float u, float v)
            {
                float z = Cut(u,v).z;
                Vector3 p = Cut(u,v);
                return V(p.x,p.y,z-.035f);
            }
            Vector2[] stars = {
                new Vector2(.17f,.85f), new Vector2(.29f,.673f), new Vector2(.55f,.537f),
                new Vector2(.456f,.762f), new Vector2(.69f,.876f), new Vector2(.77f,.641f),
                new Vector2(.879f,.796f), new Vector2(.845f,.426f), new Vector2(.667f,.348f),
                new Vector2(.425f,.404f)
            };
            void Line(int a, int b)
            {
                Seam(cape, Thread,t => {
                    Vector2 p = Vector2.Lerp(stars[a],stars[b],t);
                    return MapPoint(p.x,p.y);
                },.008f,10,.24f);
            }
            Line(0,1); Line(1,2); Line(1,3); Line(2,3); Line(3,4); Line(4,5); Line(3,5);
            Line(4,6); Line(5,7); Line(7,8); Line(8,2); Line(8,9);
            for(int i=0;i<stars.Length;i++)
            {
                var star = stars[i];
                Compass(cape,MapPoint(star.x,star.y), i==2 || i==5 ? .068f : .035f);
            }
            for(int i=0;i<19;i++)
            {
                float u = .11f+(i*17%19)*.044f;
                float v = .386f+(i*13%17)*.032f;
                Vector3 p = MapPoint(u,v);
                cape.Kite(Foil,p-V(0,.016f,0),p+V(0,.016f,0),V(.01f,0,0),.011f,.5f,.23f);
            }
        }
    }
}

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

        static void Robes(Carving chest, Carving skirt)
        {
            // Underdress and fitted bodice. The teal overskirt opens diagonally,
            // revealing the ivory pleats and a dark boot as she moves.
            Vector3 Pleat(float u, float v, float shell)
            {
                float a = u*2*PI;
                float flute = (.016f*Cos(13*a+.7f*v)+.013f*Sin(8*a-1.65f*v))*(1-v*.83f);
                float width = .217f + .244f*(1-v) + flute + shell;
                float height = .11f + .032f*Sin(7*a) + .079f*Max(0,Cos(a-.411f));
                float trail = (1-v)*(1-v);
                return V(Sin(a)*width,Lerp(height,1.538f,v),Cos(a)*(width*.866f)-.127f*trail);
            }
            skirt.Panel(Ivory,58,11,(u,v)=>Pleat(u,v,0));
            Seam(skirt,Linen,t=>Pleat(t,.054f,.002f),.009f,60);
            Vector3 Wrap(float u,float v)
            {
                float angle = Lerp(.112f-.123f*v,.926f-.96f*v,u) + v*u*.953f;
                Vector3 p = Pleat(angle,v,.029f);
                return p + V(.018f, (.121f+.169f*u)*(1-v),0);
            }
            skirt.Panel(Silk,49,11,Wrap,0,true);
            Seam(skirt,Thread,t=>Wrap(t,.012f),.009f,51,.15f);
            Seam(skirt,Thread,t=>Wrap(.996f,t),.011f,18,.24f);
            Seam(skirt,Thread,t=>Wrap(.006f,t),.009f,18,.23f);
            Seam(skirt,Ochre,t=>Wrap(.962f,t),.006f,16,.18f);
            for(int i=0;i<6;i++)
            {
                float y = .13f+i*.092f;
                Compass(skirt,Wrap(.946f-i*.012f,y)+V(-.008f,0,.011f),.021f);
            }

            chest.Turn(Ivory,16,S(1.436f,.203f,.157f),S(1.842f,.286f,.204f,.012f));
            chest.Turn(Ivory,16,S(1.842f,.286f,.204f,.012f),S(2.029f,.297f,.154f));
            chest.Turn(Shade,12,S(1.974f,.11f,.101f),S(2.256f,.084f,.089f,.029f));
            // Asymmetric shawl with a pointed back panel, parallel lines of gilt
            // and a four-point clasp resting on her casting shoulder.
            Vector3 Yoke(float u, float v)
            {
                float a = .153f+u*(2*PI-.306f);
                float back = Max(0,-Cos(a));
                float point = back*(1-Abs(Sin(a)));
                float rib = .015f*Sin(12*a+v*5) + .022f*Sin(14*v+back*2);
                float spread = v*(2-v);
                return V(Sin(a)*(.192f+spread*.267f+rib),
                         2.113f-v*(.335f+.218f*point+.11f*Cos(a)*Cos(a))+.032f*Sin(v*6+1.2f),
                         Cos(a)*(.157f+spread*.148f+rib)-back*.097f*spread);
            }
            chest.Panel(Fold,44,12,Yoke,0,true);
            foreach (float side in new[] {-1f,1f})
            {
                Bead(chest,Silk,V(.24f*side,1.97f,0),.14f,.093f,.121f);
                Seam(chest,Ochre,t=>V(.212f*side,2.029f-.31f*t,.161f+.078f*t),.007f,7,.18f);
            }
            Seam(chest,Thread,t=>Yoke(t,.977f),.014f,49,.27f);
            Seam(chest,Ochre,t=>Yoke(t,.85f),.007f,49,.19f);
            Seam(chest,CyanEdge,t=>Yoke(t,.63f),.021f,48);
            Seam(chest,Thread,t=>Yoke(t,.52f),.009f,48,.18f);
            for(int i=0;i<14;i++)
                Compass(chest,Yoke(.342f+i*.0243f,.918f)-V(0,0,.018f),i==6?.052f:.022f);
            Compass(chest,V(.217f,1.947f,.25f),.091f);
            chest.Turn(Leather,16,S(1.465f,.247f,.19f),S(1.594f,.244f,.205f));
            foreach (float y in new[]{1.478f,1.561f})
                chest.Turn(Ochre,16,S(y,.247f,.206f),S(y+.013f,.248f,.208f));
            chest.Turn(Leather,4,S(1.49f,.095f,.031f,.202f),S(1.568f,.095f,.031f,.202f));
            Loop(chest,V(0,1.527f,.224f),V(.077f,0,0),V(0,.055f,0),.011f);
            // Hanging miniature armillary.
            Vector3 c = V(.229f,1.184f,.246f);
            chest.Rod(Ochre,V(.197f,1.534f,.135f),c,.014f,.008f,6);
            Loop(chest,c,V(.103f,0,0),V(0,.102f,0),.009f);
            Loop(chest,c,V(.103f,0,0),V(0,.017f,.079f),.009f);
            Loop(chest,c,V(.023f,0,.058f),V(0,.106f,0),.008f);
            chest.Rod(Thread,c,c-V(0,.293f,0),.009f,.014f,6,.17f);
        }

        static void Portrait(Carving head)
        {
            // Jaw, cheekbones and forehead are independent sections to keep an
            // adult profile, with the chin lifted a little above the collar.
            Section[] face = { S(2.195f,.045f,.066f,.113f), S(2.231f,.093f,.119f,.075f),
                S(2.294f,.125f,.143f,.053f), S(2.359f,.139f,.154f,.043f),
                S(2.414f,.139f,.154f,.042f), S(2.496f,.127f,.135f,.04f), S(2.543f,.07f,.072f,.03f) };
            head.Panel(Skin,22,6,(u,v)=>face[RoundToInt(v*6)].At(u*PI*2));
            head.Rod(Shade,V(0,2.357f,.187f),V(0,2.29f,.225f),.014f,.023f,7);
            head.Kite("944742",V(-.039f,2.264f,.19f),V(.039f,2.264f,.19f),V(0,.011f,0),.014f,.5f);

            Bead(head,Hair,V(0,2.383f,-.018f),.157f,.168f,.127f);
            for(int side=-1;side<=1;side+=2)
            {
                float s=side;
                Bead(head,Hair,V(.059f*s,2.351f,.183f),.041f,.012f,.014f,0,8);
                head.Rod(Tress,V(.022f*s,2.38f,.191f),V(.089f*s,2.394f,.16f),.008f,.011f,5);
                Seam(head,Hair,t=>V(s*(.011f+.151f*Sin(t*2.06f)),
                     2.511f-.473f*t*t,.132f-.126f*t*t+.037f*Sin(t*5)),.049f,14,0,.74f);
                Seam(head,Tress,t=>V(s*(.031f+.108f*Sin(t*2.2f)+.016f*Sin(15*t)),
                     2.493f-.42f*t,.151f+.021f*Cos(t*6)),.014f,18,0,.18f);
            }
            Vector3 Cowl(float u, float v)
            {
                float a = (.91f-.22f*v)*(1-v*v*v);
                float angle = Lerp(a,2*PI-a,u);
                float dome = Sqrt(1-v*v*.999f);
                float w = .241f - .034f*Sin(v*PI*1.5f)+.012f*Sin(angle*7+v);
                return V(w*Sin(angle)*dome,
                         2.03f+v*.585f+.043f*Cos(angle)*(1-v),
                         -.104f*(1-v)+Cos(angle)*(.276f+.015f*Cos(angle*6))*dome);
            }
            head.Panel(Silk,32,15,Cowl,0,true);
            Seam(head,Thread,t=>Cowl(.006f,t),.008f,19,.15f);
            Seam(head,Thread,t=>Cowl(.994f,t),.008f,19,.15f);
            Seam(head,CyanEdge,t=>Cowl(.054f,t),.007f,20,.1f);
            Seam(head,CyanEdge,t=>Cowl(.946f,t),.007f,20,.1f);
            Seam(head,Ochre,t=>Cowl(.5f,t),.006f,15,.08f);
        }
    }
}

using UnityEngine;

namespace Starfall
{
    public sealed class Chamber : MonoBehaviour
    {
        public string designId;
        public string[] tiles;
        public string accent;
        const string Brass="D09C57", Gold="FFDC91", Bronze="845931";
        static readonly Vector2Int[] Sides={Vector2Int.left,Vector2Int.up,Vector2Int.right,Vector2Int.down};
        static readonly string[] Leaves={"D68E37","FFCA60","8E733C","BC8938","E8AC4C"};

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

        public void Build(Trial t,int i)
        {
            var rng=new System.Random(i*231+7);
            var rock=new Ashlar(rng);
            var brass=new Stonework();
            bool light=QualitySettings.GetQualityLevel()==0;
            float Rand() => (float)rng.NextDouble();
            Vector2Int offset=Trial.Cell(t.Center(i));
            bool Clear(int x,int y) => t.floor.Contains(offset+new Vector2Int(x,y));
            Vector3 Up(float h) => Vector3.up*h;
            void Prop(string type,Vector3 at,float size,float angle)
            {
                if (light && size<.68f && type!="pillar") return;
                var tr=Art.Create(light?type+"-light":type,transform);
                tr.localPosition=at;
                tr.localScale=Vector3.one*size;
                tr.localRotation=Quaternion.Euler(0,angle,0);
                if (type=="brazier") Look.Glow(tr,Vector3.up*1.14f,"FF9B37",1.62f,true);
                if (size<.65f || (light && type!="pillar"))
                    tr.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var borders=new bool[4];
            for (int g=0;g<t.gates.Length;g++)
            {
                Vector2 delta=t.gates[g]-t.Center(i);
                for (int d=0;d<4;d++) if (delta==13*Sides[d]) borders[d]=true;
            }
            var scenery=CourtScenery.Dress(transform,t.map,i,borders,brass,light);

            // One deep foundation under the separate ashlar courses. It also
            // supplies the dark mortar seen in the gaps between floor tiles.
            rock.Block(Up(-.12f),25.99f,25.99f,6,.06f,new Color(.22f,.15f,.095f));
            for (int y=-6;y<=6;y++)
            for (int x=-6;x<=6;x++)
            {
                var p=new Vector3(2*x,0,2*y);
                int ax=Mathf.Abs(x), ay=Mathf.Abs(y);
                bool rim=ax==6 || ay==6;
                if (Clear(x,y))
                {
                    int walls=0;
                    for(int d=0;d<4;d++)
                    {
                        var n=Sides[d];
                        if (Clear(x+n.x,y+n.y)) continue;
                        walls|=1<<d;
                        var intoWall=new Vector3(n.x,0,n.y);
                        var across=Vector3.Cross(intoWall,Vector3.up);
                        // Rubble, leaf drifts and weeds settle at the base of the walls.
                        int litter=rng.Next(4,17);
                        for(int j=0;j<litter;j++)
                        {
                            float reach=Rand();
                            var b=p+intoWall*(.97f-.62f*reach*reach)+across*(Rand()*2-1);
                            float length=.035f+Rand()*.18f;
                            Vector3 dir=Quaternion.Euler(0,360*Rand(),0)*Vector3.forward*length;
                            b.y=.009f+Rand()*.01f;
                            brass.Inlay(b-dir*.5f,b+dir*.12f,.01f,length*.48f,Leaves[rng.Next(5)]);
                            brass.Inlay(b+dir*.12f,b+dir*.5f,length*.48f,.003f,Leaves[rng.Next(5)]);
                        }
                        if (Rand()<.34f)
                            Prop(Rand()<.82f?"fern":"rubble",p+intoWall*.92f+across*(Rand()-.5f),.36f+.4f*Rand(),Rand()*360);
                    }

                    Color tint=Color.Lerp(new Color(.51f,.35f,.245f),new Color(.682f,.526f,.40f),Rand());
                    rock.Block(p,1.987f,1.987f,.20f,.023f+Rand()*.024f,tint,0,walls);
                    if (Rand()<.21f)
                    {
                        // Hairline fractures that taper as they leave the joint.
                        Vector3 a=p+new Vector3(Rand()*1.7f-.85f,.004f,.97f);
                        for(int j=0;j<4;j++)
                        {
                            Vector3 b=a+new Vector3((Rand()-.5f)*.38f,0,-.08f-Rand()*.21f);
                            brass.Inlay(a,b,.034f-j*.008f,.027f-j*.008f,"916E50");
                            a=b;
                        }
                    }
                    if (ax==0 || ay==0)
                    {
                        var dir=ax==0?Vector3.forward:Vector3.right;
                        var c=p+Up(.011f);
                        float inset=(x+y)%2==0?.31f:0;
                        if (inset>0)
                        {
                            brass.Ring(c,.34f,.074f,Bronze,4,0);
                            brass.Ring(c+Up(.004f),.305f,.045f,Gold,4,.24f);
                            brass.Ring(c+Up(.002f),.11f,.108f,Brass,4,.19f);
                        }
                        for(int s=-1;s<=1;s+=2)
                        {
                            brass.Inlay(c+dir*s*inset,c+dir*s,.032f,.032f,Brass,.07f);
                            if (rim) brass.Inlay(c+dir*s*.33f,c+dir*s*.96f,.009f,.136f,Gold,.19f);
                        }
                    }
                    continue;
                }

                // Dressed wall blocks vary in height, with fractured caps and
                // loose courses on the internal ruins rather than identical posts.
                bool port=(x==6 && ay==2 && Clear(x,y/2)) || (y==6 && ax==2 && Clear(x/2,y));
                bool corner=ax==6 && ay==6;
                bool arcade=(ax==6 && ay<6 && borders[x<0?0:2]) || (ay==6 && ax<6 && borders[y<0?3:1]);
                float h=arcade?1.335f:port?.76f:(rim?.99f:.60f)+.52f*Rand();
                bool dressed=rim && scenery.Contains(new Vector2Int(x,y));
                if (dressed) h=CourtScenery.Parapet;
                Color stone=Color.Lerp(new Color(.36f,.226f,.132f),new Color(.54f,.39f,.27f),Rand());
                rock.Block(p+Up(.25f),1.995f,1.995f,.52f,.032f,stone*.72f);
                rock.Block(p+Up(h-.20f),1.975f,1.975f,h-.435f,.058f,stone);
                rock.Block(p+Up(h),1.984f,1.984f,.216f,.048f,stone*1.25f);
                if (dressed) continue;
                float pick=Rand();
                if (port)
                {
                    Prop("brazier",p+Up(h)+(x==6?Vector3.left:Vector3.back)*.38f,.95f,0);
                    brass.Ring(p+Up(h+.01f),.79f,.049f,Brass,24,.07f);
                }
                else if (arcade)
                {
                    if (pick<.73f) Prop("fern",p+Up(h),.7f+Rand()*.44f,Rand()*360);
                }
                else if (corner || ((x==6 && ay==4) || (y==6 && ax==4)) || (!rim && pick<.115f))
                    Prop("pillar",p+Up(h),rim?.78f+pick*.38f:.72f,Rand()*120);
                else
                {
                    if (pick<.53f)
                    {
                        float length=.75f+Rand()*.96f, tilt=Rand()*31-15.5f;
                        float cap=.17f+pick*.68f;
                        rock.Block(p+Up(h+cap),length,1.38f,cap+.03f,.072f,stone,tilt);
                        h+=cap;
                    }
                    if (pick<.34f || pick>.72f)
                        Prop(pick>.95f?"crystal":pick<.22f?"rubble":"fern",p+Up(h),.85f+.68f*Rand(),Rand()*360);
                }
                // Creepers hug the edge in irregular groups, softening the
                // broken outline without filling the walkable lanes.
                if (!light && !port && (pick<.32f || pick>.81f))
                {
                    for (int d=0;d<4;d++)
                    {
                        var n=Sides[d];
                        if (!Clear(x+n.x,y+n.y)) continue;
                        var direction=new Vector3(n.x,0,n.y);
                        var ivy=Art.Create("ivy",transform);
                        ivy.localPosition=p+direction*.96f+Up(h);
                        ivy.localRotation=Quaternion.LookRotation(direction);
                        ivy.localScale=new Vector3(.78f+.23f*pick,h,1);
                        break;
                    }
                }
            }
            if (Clear(0,0)) Dial(brass,Vector3.up*.019f,accent);
            rock.Attach(transform);
            brass.Attach(Stage.Node("Meridian inlay",transform),false);
        }

        static void Dial(Stonework m,Vector3 c,string enamel)
        {
            m.Ring(c,2.43f,.035f,Bronze,72,0);
            m.Ring(c,2.38f,.068f,Gold,72,.11f);
            m.Ring(c,1.94f,.034f,Brass,64,.04f);
            m.Ring(c,1.57f,.048f,Bronze,48,0);
            m.Ring(c,1.51f,.044f,Gold,48,.16f);
            m.Ring(c,.56f,.078f,Brass,32,0);
            for(int i=0;i<48;i++)
            {
                var d=Quaternion.Euler(0,i*7.5f,0)*Vector3.forward;
                m.Inlay(c+d*2.31f,c+d*(i%3==0?2.05f:2.21f),.031f,.021f,Bronze);
                if (i%6!=0) continue;
                var at=c+Vector3.up*.003f;
                m.Inlay(at+d*.56f,at+d*(i%12==0?2.43f:1.43f),.24f,.001f,Brass,.11f);
                m.Inlay(at+d*.63f+Vector3.up*.002f,at+d*1.36f+Vector3.up*.002f,.085f,.003f,Gold,.22f);
                m.Ring(at+d*1.94f,.105f,.095f,enamel,4,.16f);
            }
        }
    }
}

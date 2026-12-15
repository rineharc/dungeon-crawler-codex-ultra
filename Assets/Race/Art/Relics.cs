using System;
using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        static Carving Prop(string kind)
        {
            var m = new Carving();
            switch (kind)
            {
                case "pillar": BrokenColumn(m); break;
                case "brazier": OfferingFire(m); break;
                case "fern": GoldenOlive(m); break;
                case "crystal": Calcite(m); break;
                case "rubble": FallenDrum(m); break;
                case "ivy": Creeper(m); break;
                case "pillar-light":
                    Course(m,Court.Ochre,0,-.04f,.29f,1.45f,1.45f,0,.09f);
                    m.Turn(Court.Lime,10,S(.26f,.66f,.66f),S(.52f,.55f,.55f));
                    m.Turn(Court.Sand,12,S(.49f,.5f,.5f),S(2.39f,.46f,.46f));
                    m.Turn(Court.Cream,7,S(2.38f,.46f,.46f),S(2.67f,.27f,.23f,.1f,-.1f));
                    m.Turn(Court.Bronze,12,S(1.52f,.51f,.51f),S(1.575f,.51f,.51f));
                    break;
                case "brazier-light":
                    Course(m,Court.Sand,0,0,.22f,.87f,.87f);
                    m.Turn(Court.Bronze,8,S(.21f,.32f,.32f),S(.58f,.23f,.23f));
                    m.Turn(Court.Gilt,10,S(.57f,.21f,.21f),S(.85f,.53f,.53f));
                    m.Turn(Flame,7,S(.84f,.44f,.44f),S(1.38f,0,0,0,.12f),1);
                    break;
                case "fern-light":
                    for (int n=0;n<3;n++)
                    {
                        var d=Quaternion.Euler(0,n*130,0)*Vector3.forward;
                        Sprig(m,Vector3.zero,d*(.64f-.16f*n),.51f+n*.19f,n);
                    }
                    break;
                case "rubble-light":
                    m.Rod(Court.Sand,V(-.59f,.25f,-.28f),V(.48f,.31f,.17f),.25f,.28f,8);
                    m.Turn(Court.Lime,5,S(0,.29f,.24f,-.34f,.35f),S(.31f,.16f,.11f,-.28f,.32f));
                    break;
                case "crystal-light": Calcite(m); break;
                default: throw new ArgumentException("Unknown Starfall prop " + kind, nameof(kind));
            }
            return m;
        }

        static void Creeper(Carving m)
        {
            var rng=new System.Random(27);
            float Rand() => (float)rng.NextDouble();
            string[] palette={"4B542A","6C712F","82813A","927526","B27D22","DA9835","EDB94D","FCCA61"};
            for (int j=0;j<9;j++)
            {
                float x=j*.19f-.76f, fall=.24f+.72f*Rand();
                var a=V(x,.038f,-.35f);
                int count=5+(int)(fall*8);
                for(int k=1;k<=count;k++)
                {
                    float u=(float)k/count;
                    float drop=Mathf.Max(0,(u-.24f)*1.27f);
                    var b=V(x+.09f*Mathf.Sin(j+u*7),.051f-drop*fall,.16f-.49f*Mathf.Max(0,1-u*4));
                    m.Rod("715328",a,b,.018f,.014f,3);
                    for (int side=-1;side<=1;side+=2)
                    {
                        float size=(.11f+.14f*Rand())*(1.15f-.48f*u);
                        var d=V(side*(.52f+.55f*Rand()),Rand()*.78f-.62f,.26f+Rand());
                        var across=V(-d.z,.31f,d.x).normalized;
                        int tone=(int)(Rand()*4)+(int)(3.95f*(1-u));
                        m.Kite(palette[tone],b,b+d*size,across*size*.51f,.032f,.43f,.055f);
                    }
                    a=b;
                }
            }
        }

        static void BrokenColumn(Carving m)
        {
            Course(m, Court.Ochre, 0, -.035f, .159f, 1.49f, 1.46f, 0, .055f);
            Course(m, Court.Lime, 0, .159f, .263f, 1.45f, 1.42f, 0, .1f);
            m.Turn(Court.Sand, 14, S(.25f,.686f,.686f), S(.34f,.616f,.616f));
            m.Turn(Court.Patina, 14, S(.34f,.601f,.601f), S(.4f,.591f,.591f));
            m.Turn(Court.Copper, 14, S(.399f,.597f,.597f), S(.438f,.6f,.6f));
            m.Turn(Court.Cream, 14, S(.438f,.645f,.645f), S(.556f,.555f,.555f));

            // The two drums have a thin bedding joint and a stepped fracture at the
            // crown. Raised reeds leave channels of darker stone between the ribs.
            m.Turn(Court.Ochre, 12, S(.55f,.476f,.476f), S(1.568f,.452f,.452f));
            m.Turn(Court.Joint, 12, S(1.568f,.463f,.463f), S(1.6f,.46f,.46f));
            m.Turn(Court.Ochre, 12, S(1.6f,.453f,.453f), S(2.36f,.423f,.423f));
            m.Turn(Court.Sand, 9, S(2.36f,.442f,.442f), S(2.55f,.334f,.34f,.074f,-.038f));
            m.Turn(Court.Lime, 7, S(2.495f,.337f,.288f,.113f,-.064f), S(2.746f,.222f,.138f,.194f,-.095f));
            string[] faces = { "C3A57D",Court.Lime,"C6A783",Court.Cream,"C9AD89",Court.Lime };
            for (int i = 0; i < 12; ++i)
            {
                float a = i * Mathf.PI/6;
                Vector3 axis = V(Mathf.Cos(a),0,Mathf.Sin(a));
                float broken = 2.52f + .19f*axis.z + .087f*Mathf.Sin(5*a + .4f);
                Vector3 p = axis*.42f + Vector3.up*broken;
                m.Rod(faces[i%6], axis*.47f+Vector3.up*.55f,axis*.448f+Vector3.up*1.567f,.109f,.102f,6);
                m.Rod(faces[(i+2)%6],axis*.447f+Vector3.up*1.596f,p,.101f,.089f,6);
                m.Rod(Court.Cream,p,p-axis*.028f+Vector3.up*(.031f+(i%4)*.021f),.089f,.046f,5);
            }
            // A volunteer olive shoot has taken root in the crack above the plinth.
            Sprig(m,V(-.38f,.261f,-.53f),V(-.36f,0,-.12f),.57f,0);
            Sprig(m,V(-.38f,.261f,-.53f),V(.27f,0,-.145f),.31f,1);
        }

        static void OfferingFire(Carving m)
        {
            Course(m, Court.Sand, 0, -.035f, .12f, .885f, .885f, 0, .04f);
            Course(m, Court.Cream, 0, .12f, .192f, .851f, .851f, 0, .087f);
            m.Turn(Court.Patina, 10, S(.192f,.365f,.365f), S(.262f,.307f,.307f));
            m.Turn(Court.Gilt, 10, S(.262f,.314f,.314f), S(.294f,.318f,.318f));
            m.Turn(Court.Bronze, 10, S(.294f,.282f,.282f), S(.443f,.196f,.196f));
            m.Turn(Court.Copper, 10, S(.443f,.224f,.224f), S(.51f,.25f,.25f));
            m.Turn(Court.Patina, 12, S(.51f,.224f,.224f), S(.784f,.514f,.514f));
            for (int i = 0; i < 12; ++i)
            {
                float a = i*Mathf.PI/6;
                var axis = V(Mathf.Sin(a),0,Mathf.Cos(a));
                m.Kite(i%2==0 ? Court.Copper : Court.Bronze,axis*.223f+Vector3.up*.483f,
                    axis*.526f+Vector3.up*.793f,V(axis.z,0,-axis.x)*.078f,.067f,.64f);
            }
            m.Turn(Court.Gilt, 12, S(.783f,.538f,.538f), S(.834f,.537f,.537f));
            m.Turn(Court.Bronze, 12, S(.834f,.501f,.501f), S(.857f,.471f,.471f));
            m.Turn("C7470F", 12, S(.857f,.426f,.426f), S(.908f,.337f,.337f), .87f);

            // Flicks of amber curve in the same direction above a bed of embers.
            for (int i = 0; i < 7; ++i)
            {
                float a = i*2.39996f, r = .303f-i*.042f;
                var ember = V(r*Mathf.Cos(a),.878f,r*Mathf.Sin(a));
                float height = .262f + .067f*i + .056f*Mathf.Sin(i*4.1f);
                float w = .075f+i*.011f;
                var curl = ember + V(.056f*Mathf.Cos(i),height*.43f,-.037f);
                var tip = ember + V(.102f,height,.04f*Mathf.Sin(i));
                m.Rod(i < 3 ? "FF821A" : "FFCE48",ember,curl,w*1.18f,w,5,1);
                m.Rod(i < 3 ? "FFA127" : "FFF49C",curl,tip,w,0,5,1);
                if (i < 4)
                {
                    Vector3 spark = tip + V(.027f,.07f+i*.047f,-.085f);
                    m.Kite("FFE179", spark, spark+V(.022f,.076f,0),Vector3.right*.018f,.019f,.37f,1);
                }
            }
        }

        static void GoldenOlive(Carving m)
        {
            // Leaves grow in opposite pairs on shoots of different lengths.
            for (int i = 0; i < 6; ++i)
            {
                float a = i*2.39996f;
                Vector3 reach = V(Mathf.Cos(a),0,Mathf.Sin(a))*(.71f-.075f*i);
                Sprig(m, V(0,-.036f,0), reach, .39f+.111f*i, i);
            }
        }

        static void Sprig(Carving m, Vector3 root, Vector3 reach, float height, int index)
        {
            var across = V(-reach.z,0,reach.x).normalized;
            var fork = root + .47f*reach + (.672f*height)*Vector3.up;
            var end = root + reach + Vector3.up*height;
            m.Rod("664925",root,fork,.029f,.019f,3);
            m.Rod("9C692B",fork,end,.019f,.007f,3);
            float size = (reach.magnitude+height)*.174f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 basePoint = i==0 ? Vector3.Lerp(root,fork,.63f) : Vector3.Lerp(fork,end,(i-1)*.464f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 d = (across*side + reach.normalized*(.46f+i*.264f)).normalized;
                    Vector3 point = basePoint + size*(d+Vector3.up*(.22f+.28f*Mathf.Cos(i+index+side)));
                    string tint = i==0 ? (index%2==0 ? "827435" : "9F782A") :
                        (index+side+i)%3==0 ? "E6AC3E" : (index+i)%2==0 ? "D99425" : "F6C663";
                    m.Kite(tint,basePoint,point,V(d.z,.172f,-d.x)*(size*.304f),size*.109f,.49f);
                }
            }
            m.Kite(index%2==0 ? "FFD77A" : "E8AF3B", Vector3.Lerp(fork,end,.84f),
                end+(reach.normalized+Vector3.up*.56f)*size*.75f,across*(size*.218f),.018f,.467f);
        }

        static void Calcite(Carving m)
        {
            m.Turn(Court.Ochre,7,S(-.04f,.643f,.52f),S(.207f,.568f,.4f));
            m.Turn(Court.Sand,7,S(.207f,.568f,.4f),S(.292f,.403f,.298f,-.028f,-.07f));
            // Honey-stained quartz with irregular terminations and pale cleavage planes.
            for (int i = 0; i < 6; i++)
            {
                float a = i*2.39996f, r = .337f-.063f*i;
                var root = V(r*Mathf.Cos(a),.187f,r*Mathf.Sin(a));
                var shaft = V(.29f*Mathf.Cos(a),.32f+.104f*i,.226f*Mathf.Sin(a));
                float width = .104f+.016f*i;
                var breakPoint = root+shaft;
                var tip = breakPoint + shaft.normalized*(width*1.55f);
                m.Rod(i%2==0 ? "A87743" : "BA904F",root,breakPoint,width*.89f,width,6);
                m.Rod(i%2==0 ? "EEC381" : "FBE1AA",breakPoint,tip,width,0,6,.17f);
                m.Kite("FFE8B0",root+Vector3.back*width*.92f,tip,Vector3.right*width*.27f,width*.196f,.7f,.26f);
            }
            m.Turn(Court.Lime,6,S(-.02f,.343f,.225f,-.334f,.203f),S(.211f,.203f,.185f,-.278f,.276f));
        }

        static void FallenDrum(Carving m)
        {
            m.Turn(Court.Sand, 5, S(-.035f,.502f,.367f,.305f,-.149f), S(.278f,.374f,.28f,.338f,-.206f));
            m.Turn(Court.Lime, 5, S(-.031f,.246f,.239f,-.297f,.537f), S(.164f,.157f,.154f,-.273f,.497f));
            m.Turn(Court.Ochre, 6, S(-.02f,.18f,.152f,-.518f,-.288f), S(.094f,.122f,.071f,-.492f,-.317f));
            // A section of the fluted column, knocked off its axis and lying on its side.
            Vector3 a = V(-.581f,.226f,-.266f), b = V(.258f,.32f,.082f);
            Vector3 axis = (b-a).normalized;
            var u = Vector3.Cross(axis,Vector3.up).normalized;
            var v = Vector3.Cross(axis,u);
            m.Rod(Court.Ochre,a,b,.201f,.216f,9);
            m.Rod(Court.Lime,b,b+axis*.088f,.224f,.182f,9);
            m.Rod(Court.Sand,b+axis*.088f,b+axis*.097f,.134f,.131f,9);
            for (int i = 0; i < 9; i++)
            {
                float angle = i*Mathf.PI*2/9;
                var radial = (u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*.199f;
                m.Rod(i%2==0 ? Court.Lime : Court.Sand,
                    a+radial+axis*(Mathf.Sin(i*4)*.087f),b+radial,.049f,.057f,4);
            }
            Sprig(m, V(-.135f,.036f,-.268f),V(.312f,0,-.32f),.318f,2);
        }
    }
}

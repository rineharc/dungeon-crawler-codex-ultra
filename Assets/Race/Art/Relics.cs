using System;
using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        const string Slate = "394466", Stone = "536283", Marble = "90A3B4", Verdigris = "418B87",
                     Moss = "6CAA78", Leaf = "A6D97D", Forest = "226B68";

        static Carving Prop(string kind)
        {
            var m = new Carving();
            switch (kind)
            {
                case "pillar":
                    m.Turn(Slate, 8, S(-.04f,.87f,.87f), S(.31f,.83f,.83f));
                    m.Turn(Marble, 8, S(.31f,.83f,.83f), S(.44f,.68f,.68f));
                    m.Turn(Verdigris, 8, S(.44f,.659f,.659f), S(.606f,.625f,.625f));
                    m.Turn(Stone, 8, S(.606f,.61f,.61f), S(2.156f,.572f,.572f));
                    m.Turn(Slate, 8, S(2.143f,.61f,.61f), S(2.236f,.66f,.66f));
                    m.Turn(Brass, 8, S(2.236f,.678f,.678f), S(2.32f,.681f,.681f));
                    m.Turn(Marble, 8, S(2.32f,.69f,.69f), S(2.533f,.848f,.848f));
                    m.Turn(Stone, 8, S(2.533f,.848f,.848f), S(2.7f,.785f,.785f));
                    m.Turn(Verdigris, 8, S(2.7f,.675f,.675f), S(2.711f,.675f,.675f));
                    m.Kite(Brass,V(-.523f,2.722f,0),V(.523f,2.722f,0),V(0,0,.243f),.051f,.5f);
                    m.Kite(Brass,V(0,2.722f,-.523f),V(0,2.722f,.523f),V(.243f,0,0),.051f,.5f);
                    for (int i = 0; i < 4; ++i)
                    {
                        Vector3 n = Quaternion.Euler(0,i*90,0)*Vector3.forward;
                        Vector3 u = Vector3.Cross(Vector3.up, n);
                        m.Kite(Slate, n*.585f + Vector3.up*.69f, n*.543f + Vector3.up*2.094f, u*.173f,.056f);
                        m.Kite(Verdigris, n*.638f + Vector3.up*.807f, n*.588f + Vector3.up*1.914f, u*.066f,.023f);
                    }
                    for (int i = 0; i < 3; ++i)
                    {
                        float x = -.46f+.195f*i;
                        m.Kite(i == 1 ? Leaf : Moss, V(x,2.724f,-.36f), V(x,2.62f,-.851f), V(.151f,0,0),.09f);
                        m.Kite(i == 1 ? Forest : Moss, V(x,2.698f,-.78f), V(x+.08f,2.11f-.21f*i,-.767f),
                               V(.136f,0,0),.083f,.31f);
                    }
                    break;
                case "brazier":
                    m.Turn(Slate, 8, S(-.04f,.491f,.491f), S(.199f,.343f,.343f));
                    m.Turn(Stone, 8, S(.199f,.343f,.343f), S(.519f,.234f,.234f));
                    m.Turn(Brass, 8, S(.519f,.234f,.234f), S(.748f,.504f,.504f));
                    m.Turn(Gold, 8, S(.748f,.504f,.504f), S(.854f,.503f,.503f));
                    m.Turn(Ember, 8, S(.854f,.432f,.432f), S(.906f,.385f,.385f), .78f);
                    m.Kite(Flame,V(0,.741f,0), V(.124f,1.438f,-.118f), V(.233f,0,0),.24f,.36f,1);
                    m.Kite(Star,V(0,.843f,.237f), V(-.162f,1.253f,.096f), V(.128f,0,0),.121f,.39f,1);
                    m.Kite(Ember,V(.226f,.824f,.052f), V(.317f,1.207f,.008f), V(.09f,0,0),.15f,.32f,.8f);
                    break;
                case "fern":
                    for (int i = 0; i < 11; ++i)
                    {
                        float a = i * 2.399963f; // Golden angle
                        Vector3 dir = V(Mathf.Cos(a),0,Mathf.Sin(a));
                        Vector3 side = V(-dir.z,0,dir.x);
                        float spread = .705f - i*.048f;
                        float height = .19f + i*.071f;
                        Vector3 tip = dir*spread + Vector3.up*height;
                        m.Kite(i < 5 ? Forest : Moss, Vector3.zero, tip, side*.118f, .089f,.5f);
                        if (i % 2 == 1)
                            m.Kite(Leaf, tip*.32f + Vector3.up*.085f, tip+Vector3.up*.01f,
                                   side*.056f, .037f,.3f);
                    }
                    break;
                case "crystal":
                    m.Turn(Slate,6,S(-.023f,.61f,.504f), S(.288f,.43f,.369f));
                    for (int i = -1; i <= 1; ++i)
                    {
                        float s = i, h = i == 0 ? 1.411f : i == -1 ? .916f : .709f;
                        Vector3 p = V(.22f*s,.129f,.093f*s), q = V(.47f*s,h*.759f,-.08f);
                        m.Rod(i == 0 ? Jade : Wing, p, q, .138f,.216f,5,.14f);
                        m.Rod(i == 0 ? Tide : Verdigris, q,q+(q-p)*.37f,.216f,0,5,.36f);
                    }
                    break;
                case "rubble":
                    m.Turn(Slate, 6, S(-.02f,.561f,.458f,0,-.137f), S(.32f,.395f,.311f,.043f,-.189f));
                    m.Turn(Stone, 6, S(.32f,.395f,.311f,.043f,-.189f), S(.517f,.218f,.207f,.075f,-.141f));
                    m.Turn(Verdigris, 5, S(-.028f,.369f,.332f,.187f,.308f), S(.324f,.217f,.171f,.206f,.356f));
                    m.Turn(Stone, 5, S(-.032f,.193f,.201f,-.349f,.062f), S(.121f,.087f,.102f,-.327f,.13f));
                    m.Kite(Moss,V(-.136f,0,-.22f),V(-.595f,.48f,-.353f),V(0,.094f,.072f),.08f);
                    m.Kite(Leaf,V(-.136f,0,-.22f),V(-.253f,.326f,-.556f),V(.071f,0,.027f),.05f);
                    break;
                default:
                    throw new ArgumentException("Unknown Starfall prop " + kind, nameof(kind));
            }
            return m;
        }
    }
}

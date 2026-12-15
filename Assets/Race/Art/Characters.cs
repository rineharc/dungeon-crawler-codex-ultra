using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        const string Night = "17203C", Brass = "D8893D",
                     Gold = "FFCE6E", Bone = "FFF2CE", Jade = "008B91",
                     Tide = "0BCFCA", Wing = "176D8C", Ash = "483452",
                     Coal = "271C39", Rust = "A02A45", Coral = "F04B42", Ember = "FF8546",
                     Flame = "FFCD73", Star = "FFFFCB";

        static Piece[] Character(string kind)
        {
            if (kind == "mage") return Eclipse();

            var body = new Carving();
            var head = new Carving();
            var cape = new Carving();
            var left = new Carving();
            var right = new Carving();
            if (kind == "ranged")
            {
                Warden(body, head, cape);
                Pinion(left, -1);
                Pinion(right, 1);
                return new[]
                {
                    new Piece(body, "Pendulum", V(0, 1.12f, 0)),
                    new Piece(head, "Sun eye", V(0, 1.37f, 0)),
                    new Piece(cape, "Orrery", V(0, 1.47f, -.12f)),
                    new Piece(left, "West pinion", V(-.34f, 1.31f, 0)),
                    new Piece(right, "East pinion", V(.34f, 1.31f, 0))
                };
            }

            var footL = new Carving();
            var footR = new Carving();
            Sentinel(body, head, cape);
            Limb(left, footL, -1);
            Limb(right, footR, 1);
            float shoulder = .425f, ankle = .24f;
            return new[]
            {
                new Piece(body, "Tunic", V(0, .68f, 0)),
                new Piece(head, "Visor", V(0, 1.29f, 0)),
                new Piece(cape, "Mantle", V(0, 1.19f, -.21f)),
                new Piece(left, "Left sleeve", V(-shoulder, 1.16f, 0)),
                new Piece(right, "Right sleeve", V(shoulder, 1.16f, 0)),
                new Piece(footL, "Left boot", V(-ankle, .24f, 0)),
                new Piece(footR, "Right boot", V(ankle, .24f, 0))
            };
        }

        static void Limb(Carving arm, Carving boot, int side)
        {
            float x = .465f*side;
            float radius = .195f;
            float z = .188f;
            arm.Rod(Coal, V(x,1.21f,0), V(x,.73f,z), radius, radius*.87f);
            arm.Turn(Rust, 6, S(1.042f,radius*1.22f,radius*1.2f,0,x),
                     S(1.259f,radius,radius,0,x));
            arm.Turn(Coral, 6, S(1.24f,radius*1.09f,radius,0,x),
                     S(1.31f,radius*.65f,radius*.61f,0,x));
            arm.Rod(Rust, V(x,.86f,z*.57f), V(x,.685f,z), radius,radius*1.25f);
            arm.Rod(Ember, V(x,.745f,z*.95f), V(x,.708f,z), radius*1.27f,radius*1.25f);
            arm.Rod(Ash, V(x,.707f,z), V(x,.50f,z*1.54f), radius*1.21f,radius*.85f);
            arm.Kite(Ember, V(x,.59f,.464f), V(x,.93f,.321f), V(.112f,0,0), .059f,.5f,.53f);
            x = .24f*side;
            float width = .185f;
            boot.Turn(Coal, 6, S(0,width,width+.055f,.042f,x), S(.167f,width,width+.042f,.037f,x));
            boot.Turn(Rust, 6, S(.162f,width,width+.042f,.037f,x), S(.223f,width,width,0,x));
            boot.Turn(Night, 6, S(.216f,width,width,0,x), S(.56f,width*.77f,width*.86f,0,x));
        }

        static void Sentinel(Carving body, Carving mask, Carving mane)
        {
            // Heavy pursuer. The furnace slit, brow and short sweeping horns
            // echo the wedges of its broad, planted feet and fists.
            body.Turn(Coal, 7, S(.342f,.41f,.28f), S(.83f,.323f,.271f));
            body.Turn(Rust, 7, S(.688f,.374f,.31f), S(1.15f,.476f,.398f));
            body.Turn(Ash, 7, S(.79f,.368f,.349f), S(1.28f,.51f,.43f));
            body.Turn(Coral, 7, S(1.19f,.524f,.456f), S(1.31f,.436f,.381f));
            body.Kite(Ember, V(0,.643f,.31f), V(0,1.216f,.436f), V(.131f,0,0), .1f,.61f,.78f);
            mask.Turn(Coal, 8, S(1.13f,.28f,.22f,.215f), S(1.638f,.41f,.383f,.124f));
            mask.Turn(Coral, 8, S(1.61f,.469f,.442f,.116f), S(1.868f,.326f,.325f,.03f));
            mask.Turn(Rust, 8, S(1.868f,.326f,.325f,.03f), S(1.956f,.153f,.185f,-.035f));
            mask.Kite(Ember, V(0,1.56f,.555f), V(0,2.006f,-.17f), V(.153f,0,0), .155f,.58f,.67f);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side;
                mask.Kite(Flame, V(.022f*x,1.413f,.549f), V(.317f*x,1.597f,.448f),
                          V(0,.091f,-.038f), .057f,.44f,1);
                Vector3 root = V(.345f*x,1.607f,.127f), mid = V(.592f*x,1.837f,.103f);
                mask.Rod(Brass, root, mid, .165f,.119f,5);
                mask.Rod(Bone, mid, V(.545f*x,2.153f,-.085f), .119f,0,5);
                mane.Kite(Rust, V(.112f*x,.507f,-.23f), V(.361f*x,1.763f,-.538f),
                          V(.209f,0,0), .18f,.66f);
                mane.Kite(Coral, V(.211f*x,.826f,-.531f), V(.381f*x,1.693f,-.571f),
                          V(.14f,0,0), .09f,.6f,.25f);
            }
            mane.Kite(Ember, V(0,1.274f,-.30f), V(0,2.081f,-.541f), V(.172f,0,0), .174f,.52f,.25f);
        }

        static void Warden(Carving body, Carving eye, Carving dial)
        {
            body.Turn(Ash, 6, S(.286f,0,0), S(.85f,.263f,.222f));
            body.Turn(Brass, 6, S(.85f,.285f,.262f), S(.924f,.29f,.262f));
            body.Turn(Coral, 6, S(.924f,.29f,.262f), S(1.238f,.163f,.166f));
            body.Kite(Flame, V(0,.52f,.142f), V(0,1.17f,.228f), V(.086f,0,0), .081f,.6f,.92f);

            Vector3 axis = V(0,.368f,.93f), center = V(0,1.481f,0);
            Vector3 At(float n) => center + axis*n;
            eye.Rod(Rust, At(-.28f), At(.072f), .227f,.49f,8);
            eye.Rod(Ember, At(.072f), At(.196f), .49f,.425f,8,.29f);
            eye.Rod(Coal, At(.196f), At(.228f), .388f,.341f,8);
            eye.Rod(Flame, At(.229f), At(.346f), .292f,.226f,8,.9f);
            eye.Rod(Star, At(.346f), At(.385f), .226f,.177f,8,1);
            eye.Kite(Coal, At(.39f) - V(0,.2f,-.077f), At(.39f) + V(0,.2f,-.077f),
                     V(.058f,0,0), .039f,.5f);

            eye.Kite(Coral, V(0,1.087f,-.203f), V(0,1.758f,-.301f),
                     V(.217f,0,0), .115f,.51f,.46f);
            eye.Kite(Flame, V(0,1.241f,-.311f), V(0,1.677f,-.354f),
                     V(.075f,0,0), .067f,.51f,.88f);

            // Six burnished ticks orbit behind the eye, with gaps for the sky.
            for (int i = 0; i < 6; ++i)
            {
                float a = i * Mathf.PI / 3;
                Vector3 d = V(Mathf.Cos(a),Mathf.Sin(a),0), t = V(-d.y,d.x,0);
                Vector3 hub = V(0,1.47f,-.12f);
                dial.Kite(Gold, hub+d*.477f, hub+d*.743f, t*.102f,.062f,.4f,.41f);
                dial.Rod(Brass, hub+d*.513f-t*.26f,hub+d*.513f+t*.26f,.044f,.044f,4);
            }
        }

        static void Pinion(Carving wing, int s)
        {
            wing.Kite(Coral, V(.342f*s,1.134f,0), V(.878f*s,1.806f,-.02f),
                      V(.104f*s,-.094f,.026f),.114f,.412f,.41f);
            wing.Kite(Flame,V(.443f*s,1.276f,.125f), V(.853f*s,1.765f,.017f),
                      V(.042f*s,-.045f,0), .043f,.372f,.98f);
            wing.Kite(Rust, V(.35f*s,1.18f,.037f), V(.746f*s,.73f,-.106f),
                      V(.094f*s,.104f,0), .12f,.45f);
        }
    }
}

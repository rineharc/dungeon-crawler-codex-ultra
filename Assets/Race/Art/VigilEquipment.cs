using UnityEngine;

namespace Starfall
{
    public static partial class Art
    {
        // The original prop was baked diagonally in the old character mesh.
        // Match its local axis to the knuckle line of the imported hand once.
        internal static Quaternion VigilGrip(Quaternion bindFrame) =>
            bindFrame * Quaternion.AngleAxis(-12,Vector3.up) * Quaternion.AngleAxis(-32,Vector3.forward) *
            Quaternion.FromToRotation(new Vector3(.232f,-1.289f,.36f),Vector3.forward);

        /// <summary>
        /// Attach the Vigil props to hand sockets. Their local axes match the
        /// original Warrior's bind pose (+Z forward, +Y up). Either socket may
        /// be omitted. The parent sockets own all animation and scaling.
        /// </summary>
        public static void EquipVigil(Transform swordSocket, Transform shieldSocket)
        {
            if (!swordSocket && !shieldSocket) return;

            const string key = "Vigil equipment";
            if (!Library.TryGetValue(key, out Piece[] parts) || !parts[0].mesh || !parts[1].mesh)
            {
                var sword = new Carving(true);
                var shield = new Carving(true);
                Vigil.Sword(sword,gripScale:.63f);
                Vigil.KiteShield(shield);

                // Use Sword's hand point and Limbs' left palm. The shield's
                // rear ornament projects toward the palm from the strap.
                parts = new[] {
                    new Piece(sword, "Silver arc", V(.575f, 1.326f, .169f)),
                    new Piece(shield, "Vigil star", V(-.514f, 1.439f, .192f))
                };
                Library[key] = parts;
            }

            var shared = Weave;
            Attach(swordSocket, parts[0]);
            Attach(shieldSocket, parts[1]);

            void Attach(Transform socket, Piece part)
            {
                if (!socket || socket.Find(part.mesh.name)) return;
                // Attach subtracts the offset from the baked pivot.
                var prop = part.Attach(socket, part.pivot, shared);
                prop.gameObject.layer = socket.gameObject.layer;
            }
        }
    }
}

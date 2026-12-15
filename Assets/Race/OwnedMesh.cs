using UnityEngine;

namespace Starfall
{
    public class OwnedMesh : MonoBehaviour
    {
        [System.NonSerialized] public Mesh mesh;
        void OnDestroy() { if (mesh) Destroy(mesh); }
    }
}

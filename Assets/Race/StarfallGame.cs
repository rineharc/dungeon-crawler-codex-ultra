using UnityEngine;
using UnityEngine.InputSystem;

namespace Starfall
{
    public sealed partial class StarfallGame : MonoBehaviour
    {
        public Camera view;
        public InputActionAsset controls;
        public TextAsset catalogSource;
        public string server = "http://127.0.0.1:8080";
    }
}

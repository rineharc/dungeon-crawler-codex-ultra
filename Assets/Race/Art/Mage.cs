using UnityEngine;

namespace Starfall
{
    public sealed class Mage : ScriptableObject
    {
        public GameObject prefab;
        public AnimationClip idle, walk, run, cast;
        public const float Height=2.60f;

        internal static Transform Spawn(Transform parent)
        {
            var source=Resources.Load<Mage>("Sunfall/Mage");
            if (!source || !source.prefab || !source.idle || !source.walk || !source.run || !source.cast)
                throw new System.InvalidOperationException("Missing Eclipse Mage model or clips");

            var actor=Stage.Node("mage",parent);
            var rig=actor.gameObject.AddComponent<ArtRig>();
            rig.kind="mage";
            var model=Instantiate(source.prefab,actor,false);
            model.transform.localScale=Vector3.one*(Height/TripoMotion.ReferenceHeight);
            var avatar=model.GetComponentInChildren<Animator>();
            rig.mageClips=source;
            rig.mage=new MageMotion(model.transform,avatar,Height,rig);
            rig.CaptureMaterials();
            return actor;
        }
    }
}

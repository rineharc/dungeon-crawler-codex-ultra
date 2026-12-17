using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public sealed class Warden : ScriptableObject
    {
        public GameObject prefab;

        internal static Transform Spawn(Transform parent)
        {
            var source=Resources.Load<Warden>("Sunfall/Warden");
            if (!source || !source.prefab)
                throw new System.InvalidOperationException("Missing Sunfall Warden prefab");

            var actor=Stage.Node("ranged",parent);
            var rig=actor.gameObject.AddComponent<ArtRig>();
            rig.kind="ranged";
            rig.chest=Instantiate(source.prefab,actor,false).transform;
            rig.mantle=rig.chest.Find("Orbit");
            rig.head=rig.chest.Find("Ruby");
            rig.left=rig.chest.Find("WingL");
            rig.right=rig.chest.Find("WingR");
            if (!rig.chest.Find("Frame") || !rig.mantle || !rig.head || !rig.left || !rig.right)
                throw new System.InvalidOperationException("Incomplete Sunfall Warden dial or wings");

            rig.BindGuardian(new WardenMotion(rig),rig.head,Vector3.zero,1.12f);
            var fill=new MaterialPropertyBlock();
            fill.SetVector("_BaseColor",new Vector4(1.52f,1.40f,1.28f,1));
            foreach (var part in rig.renderers) part.SetPropertyBlock(fill);
            return actor;
        }
    }

    // Each imported mesh pivots about its own hub. Only the dial assembly
    // hovers, so neither the compass nor the warning lane follows the tilt.
    internal sealed class WardenMotion : IGuardianMotion
    {
        readonly ArtRig rig;
        readonly Vector3 rubyScale;
        float orbitLead;

        internal WardenMotion(ArtRig rig)
        {
            this.rig=rig;
            rubyScale=rig.head.localScale;
            Play(0,0,0,0,1,0);
        }

        public void Play(float time, float dt, float run, float cast, float recovery, float hurt, float distance=-1)
        {
            float rise=Sin(3.1f*time), drift=Sin(1.55f*time+.4f);
            // Spend the first quarter of recovery folding the wings back.
            // The ruby contracts with that motion before the body settles.
            float wind=SmoothStep(0,1,cast);
            float fold=SmoothStep(0,1,recovery/.25f);
            float charge=cast>0 ? wind : 1-fold;
            float kick=fold*(1-SmoothStep(0,1,InverseLerp(.25f,1,recovery)));
            // Show the nearer face to the high camera as the guardian turns.
            float tilt=18*rig.transform.forward.z+10*run-14*hurt+7*charge-13*kick;
            rig.chest.localPosition=new Vector3(.06f*drift,1.67f+.094f*rise+.17f*charge-.06f*kick,
                -.13f*kick-.06f*hurt);
            rig.chest.localRotation=Quaternion.Euler(tilt,3*rise,5*drift+7*hurt);

            // Store extra travel instead of multiplying the absolute phase.
            // This keeps the orbit moving forward when the charge falls away.
            orbitLead=Repeat(orbitLead+146*wind*dt,360);
            rig.mantle.localRotation=Quaternion.Euler(0,0,24*time+orbitLead);
            rig.head.localRotation=Quaternion.Euler(0,0,-18*time);
            rig.head.localScale=rubyScale*(1+.022f*rise+.12f*charge-.09f*kick);
            float fan=6*Sin(time*4.1f)+18*charge-13*kick-6*hurt;
            float sweep=10+12*run-8*charge+10*kick;
            rig.left.localRotation=Quaternion.Euler(-7*run,-sweep,-fan);
            rig.right.localRotation=Quaternion.Euler(-7*run,sweep,fan);
        }
    }
}

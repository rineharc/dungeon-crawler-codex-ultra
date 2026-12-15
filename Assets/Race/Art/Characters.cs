using static UnityEngine.Mathf;

namespace Starfall
{
    internal interface IGuardianMotion
    {
        void Play(float time, float dt, float run, float cast, float recovery, float hurt);
    }

    public static partial class Art
    {
        const string Brass = "D8893D", Flame = "FFCD73";
        const string Iron = "41353A", Bronze = "855033", Gilt = "D49A50", Gleam = "FFDB8F";

        static void AnimateGuardian(ArtRig rig, float phase, float dt, float run, float cast, float hurt)
        {
            // Invisible enemies may have spent several seconds outside the court.
            dt = Min(dt,.1f);
            rig.running = MoveTowards(rig.running,run,8*dt);

            // The trial supplies the fraction of the warning already elapsed.
            // A falling edge marks release. Only the follow-through uses a timer.
            if (rig.winding && cast==0) rig.released=phase;
            rig.winding=cast>0;
            if (rig.flare.activeSelf!=rig.winding) rig.flare.SetActive(rig.winding);
            float recovery=Clamp01((phase-rig.released)/.32f);
            rig.guardian.Play(phase,dt,rig.running,cast,recovery,hurt);
        }
    }
}

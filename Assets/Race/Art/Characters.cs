using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        const string Brass = "D8893D", Flame = "FFCD73";
        const string Obsidian = "231D26", Iron = "41353A", Bronze = "855033",
                     Gilt = "D49A50", Gleam = "FFDB8F", Garnet = "60172A",
                     Vermilion = "AE2D2A", Fire = "FF5122", Sunfire = "FFDA85";

        static Piece[] Character(string kind) =>
            kind == "mage" ? Eclipse() : kind == "ranged" ? Warden() : Sentinel();

        static void AnimateGuardian(ArtRig rig, float phase, float run, float cast, float hurt)
        {
            float dt = Clamp(phase-rig.lastPhase,0,.1f);
            rig.lastPhase = phase;
            rig.running = MoveTowards(rig.running, run, 8*dt);

            // The trial supplies the fraction of the warning already elapsed.
            // A falling edge marks release. Only the follow-through uses a timer.
            if (rig.winding && cast == 0) rig.released = phase;
            rig.winding = cast > 0;
            float recoil = 1 - SmoothStep(0,1,(phase - rig.released)/.32f);
            float charge = SmoothStep(0,1,cast);
            if (rig.flare.activeSelf != rig.winding) rig.flare.SetActive(rig.winding);
            if (rig.kind == "ranged")
                Hover(rig,phase,dt,rig.running,charge,recoil,hurt);
            else
                March(rig,phase,dt,rig.running,charge,recoil,hurt);
        }

        static void Hover(ArtRig r, float t, float dt, float run, float charge, float recoil, float hurt)
        {
            float rise = Sin(3.1f*t), drift = Sin(1.55f*t+.4f);
            // Tip the near face up toward the overhead view. The dial is
            // double-sided, so the ruby also reads when flying north.
            float tilt = 18*r.transform.forward.z + 10*run - 14*hurt + 7*charge - 13*recoil;
            r.chest.localPosition = r.chestHome + V(.06f*drift,.094f*rise+.17f*charge,-.13f*recoil);
            r.chest.localRotation = Quaternion.Euler(tilt, 3*rise, 5*drift);

            // Accumulate the extra dial travel so it never rewinds on release.
            r.gait = Repeat(r.gait + 146*charge*dt,360);
            r.mantle.localRotation = Quaternion.Euler(0,0,t*24+r.gait);
            r.head.localRotation = Quaternion.Euler(0,0,-t*18);
            r.head.localScale = Vector3.one*(1+.022f*rise+.10f*charge-.09f*recoil);
            float fan = 6*Sin(t*4.1f) + 21*charge - 14*recoil;
            float sweep = 11 + 9*run - 9*charge + 8*recoil;
            r.left.localRotation = Quaternion.Euler(-7*run,-sweep,-fan);
            r.right.localRotation = Quaternion.Euler(-7*run,sweep,fan);
        }

        static void March(ArtRig r, float t, float dt, float run, float charge, float strike, float hurt)
        {
            r.gait += 10.5f*dt*run;
            float swing = Sin(r.gait)*run, lift = Cos(r.gait)*run;
            float breath = Sin(2.65f*t);
            float lean = 9*run - 10*charge + 16*strike - 13*hurt;
            float turn = 8*swing - 19*charge + 16*strike;
            r.chest.localPosition = r.chestHome + V(.032f*swing,
                .012f*breath+.05f*Abs(lift)-.055f*strike, .095f*strike-.05f*hurt);
            r.chest.localRotation = Quaternion.Euler(lean,turn,-3*swing);
            r.head.localRotation = Quaternion.Euler(-.67f*lean + 2*breath,-.83f*turn,2*swing);
            r.mantle.localRotation = Quaternion.Euler(8+3*breath+14*run+.5f*Abs(lean),-turn*.6f,4*swing);

            // Brace the left arm and lift the right gauntlet before driving it forward.
            r.left.localRotation = Quaternion.Euler(24*swing-35*charge+9*strike,4*charge,-3-13*charge);
            r.right.localRotation = Quaternion.Euler(-24*swing-117*charge-71*strike,12*charge-8*strike,3+14*charge);
            Leg(r.footL, r.leftHome, swing, lift);
            Leg(r.footR, r.rightHome,-swing,-lift);
        }

        static void Leg(Transform leg, Vector3 hip, float swing, float lift)
        {
            leg.localRotation = Quaternion.Euler(-19*swing,0,0);
            leg.localPosition = hip + Vector3.up*(.085f*Max(lift,0));
        }
    }
}

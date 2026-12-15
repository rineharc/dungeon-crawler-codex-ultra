using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public static partial class Art
    {
        static void AnimateEclipse(ArtRig rig, float time, float run, float cast, float hurt, float power)
        {
            float dt = Clamp(time-rig.lastPhase,0,.1f);
            rig.lastPhase = time;
            rig.running = MoveTowards(rig.running,run,dt*9);
            run = rig.running;
            rig.gait += 14.4f*dt*run;
            float swing = Sin(rig.gait)*run;
            float lift = Cos(rig.gait)*run;
            float breath = Sin(3.2f*time);
            float gust = Sin(4.1f*time+.18f);
            float trail = Sin(rig.gait-.7f)*run;
            float step = Abs(lift);
            // Cast is the remaining fraction of the bolt cooldown. Recover the
            // free hand after a quick forward gesture, never rotating the staff
            // about the shoulder so far that its foot goes through the ground.
            float nova = Sin(PI*power);
            float release = Max(Sin(PI*Pow(cast,2)),nova);
            float lean = 8*run - 12*hurt + 6*release;
            rig.chest.localPosition = rig.chestHome + V(.026f*swing,.012f*breath+.068f*step-.035f*hurt,0);
            rig.chest.localRotation = Quaternion.Euler(lean, 6*swing-14*release, -2*swing+hurt*4);
            rig.head.localRotation = Quaternion.Euler(-lean*.61f+breath*1.9f-4, -4*swing+10*release, 2*gust);

            rig.left.localRotation = Quaternion.Euler(-4*swing+2*breath-9*release, -5*swing,-6*run-3*release-25*nova);
            rig.right.localRotation = Quaternion.Euler(28*swing*(1-release)-87*release, 2*gust-8*release,
                                                       2+9*release-3*breath+53*nova);
            rig.staff.localRotation = Quaternion.Euler(5*swing+11*release-2*breath, 3*gust, 6*run-2*release+24*nova);
            rig.orb.localScale = Vector3.one*(1+.055f*gust+.245f*release+.65f*nova);
            rig.skirt.localRotation = Quaternion.Euler(-lean+3*run+2*step, -9*swing+12*release, 4*swing);
            rig.mantle.localRotation = Quaternion.Euler(-.58f*lean, -4*swing, -2*gust);
            rig.mid.localRotation = Quaternion.Euler(3*gust+7*run+4*release, 4*trail, 6*trail+2*breath);
            rig.hem.localRotation = Quaternion.Euler(3+4*breath+16*run+4*step+8*release, 6*gust,
                                                     4*gust+8*Sin(rig.gait-1.3f)*run);
            Stride(rig.footL,rig.leftHome,swing,lift);
            Stride(rig.footR,rig.rightHome,-swing,-lift);
        }
    }
}

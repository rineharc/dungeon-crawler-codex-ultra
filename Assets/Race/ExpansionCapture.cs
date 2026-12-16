#if STARFALL_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        IEnumerator ExpansionCapture(bool movie)
        {
            Directory.CreateDirectory("captures/court");
            selectedHero=Hero.Mage;
            ApplyQuality(false);
            Begin(Dungeon.Generate(catalog,42),Mode.Random);
            while (busy) yield return null;
            Go(Page.Playing);
            Require(trial.objects.Count==10,"10 encounters");
            if (!movie)
            {
                foreach (var item in trial.objects)
                {
                    trial.player=item.pos+new Vector2(-2,-.65f);
                    trial.facing=Vector2.right;
                    trial.Step(1/60f,1000,default);
                    stage.Update(.04f);
                    yield return Snap($"court/object-{item.id}");
                    if (item.id is 13 or 14)
                    {
                        trial.player=item.pos;
                        trial.Step(1/60f,1017,default);
                        trial.player=item.pos+Vector2.right*2;
                        for (int tick=1;tick<=58;tick++)
                        {
                            trial.Step(1/60f,1017+tick*1000/60,default);
                            stage.Update(1/60f);
                            if (tick==26 || tick==58) yield return Snap($"court/device-{item.id}-{tick}");
                        }
                        Require(item.used,"floor trigger "+item.id);
                    }
                }
                foreach (int i in new[]{0,1,2,4,5,6,10,13,15,16,17})
                {
                    trial.player=trial.Center(i)+Vector2.up*6;
                    if (!trial.Clear(trial.player)) trial.player=trial.Center(i);
                    trial.Step(1/60f,3000,default);
                    stage.Update(.04f);
                    yield return Snap($"court/room-{i:D2}");
                }
            }
            // Pair close-ups on the gate aisle use exactly the actors and
            // wind-up timings loaded by the seeded run.
            var roster=trial.foes;
            Begin(Dungeon.Tutorial(catalog),Mode.Lesson);
            while (busy) yield return null;
            Go(Page.Playing);
            artCapture=true;
            var gate=trial.gates[0];
            trial.player=gate-Vector2.up*19;
            foreach (var enemy in trial.foes) enemy.hp=0;
            stage.Update(.02f);
            const int fps=24, duration=4*fps;
            int[] pairs={1,4,2,3,5,6,7,8,9,10};
            for (int j=0;j<5;j++)
            {
                var display=Stage.Node("Guardian study",null);
                var bodies=new Transform[2];
                var actors=new Trial.Foe[2];
                for(int i=0;i<2;i++)
                {
                    int id=pairs[2*j+i];
                    actors[i]=roster.Find(e=>e.model==id);
                    Require(actors[i]!=null,"seed 42 missing "+id);
                    bodies[i]=Expansion.Spawn(actors[i],display);
                }
                for (int f=0;f<duration;f++)
                {
                    float time=f/(float)fps;
                    float arc=Mathf.Sin(time*Mathf.PI/4);
                    for (int i=0;i<2;i++)
                    {
                        var mob=actors[i];
                        var body=bodies[i];
                        int sign=i==0 ? -1 : 1;
                        float walking=Mathf.Clamp(time-.4f,0,.92f);
                        float z=3.05f+(mob.ranged ? 1.8f : 3.7f)*walking;
                        float x=(j==0 ? 1.44f : j==2 ? 1.35f : 1.6f)*sign;
                        body.position=Stage.At(gate+new Vector2(x,-z));
                        body.rotation=Quaternion.Euler(0,180+sign*(17+9*arc),0);
                        float release=2.56f+i*.47f;
                        float wind=time>=release ? 0 : Mathf.Clamp01(1-(release-time)/mob.Delay);
                        Art.Animate(body,time,walking>0 && walking<.92f ? 1 : 0,wind,0);
                    }
                    float height=j==0 ? 1.05f : j==4 ? 1.71f : j==2 ? 1.52f : 1.41f;
                    float travel=Mathf.SmoothStep(0,j==3 ? 1.74f : j==1 || j==2 ? 3.32f : 2.57f,(time-.25f)/1.3f);
                    view.orthographicSize=(j==4 ? 2.23f : j==2 ? 2.14f : 1.97f)+.08f*arc;
                    view.transform.rotation=Quaternion.Euler(j==0 || j==2 ? 24 : 17,5-10*arc,0);
                    view.transform.position=Stage.At(gate-Vector2.up*(3.05f+travel),height)-view.transform.forward*34;
                    if (movie || f is 7 or 24 or 55 or 62 or 72 or 88)
                        yield return Snap($"court/pair-{j*duration+f:D4}");
                }
                display.gameObject.SetActive(false);
                Destroy(display.gameObject);
            }
            Debug.Log("STARFALL COURT CAPTURE PASS");
            Application.Quit();
        }
    }
}
#endif

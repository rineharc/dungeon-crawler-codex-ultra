#if STARFALL_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        // Observe a real pursuit. Only the player receives movement input.
        // In particular, do not force a running pose or steer the guardian.
        IEnumerator TravelCapture(bool movie)
        {
            Directory.CreateDirectory("captures/travel");
            ApplyQuality(false);
            selectedHero=Hero.Mage;
            mode=Mode.Random;
            var map=Dungeon.Generate(catalog,42);
            // At the frame cap, subtracting nine 1/60 s substeps leaves a
            // tiny remainder. It used to erase the preceding nine steps.
            float dt=movie ? 1/24f : .15f;
            int frames=movie ? 36 : 10;
            for (int id=1;id<=10;id++)
            {
                stage?.Dispose();
                trial=new Trial(catalog,map,selectedHero);
                var mob=trial.foes.Find(e=>e.model==id);
                trial.foes.Clear();
                trial.foes.Add(mob);
                var center=trial.Center(17);
                var start=center+Vector2.up*6;
                mob.pos=start;
                trial.player=start-Vector2.up*(mob.ranged || id==10 ? 12.6f : 10.6f);
                Require(trial.Clear(start) && trial.Clear(trial.player) && trial.Visible(start,trial.player),
                    "pursuit lane "+id);
                stage=new Stage(view,trial);
                Go(Page.Playing);
                yield return null;
                var actor=GameObject.Find(Expansion.Names[id]).GetComponent<ArtRig>();
                var bones=actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                Transform Bone(string name) => Array.Find(bones,b=>b.name==name);
                // Measure the feet relative to each other, so neither root
                // movement nor a breathing torso can satisfy the gait check.
                var (a,b)=id switch {
                    1 or 5 => ("Paw0","Paw1"),
                    2 or 3 or 7 => ("Left_Foot","Right_Foot"),
                    4 => ("Skull","Tail2"), 6 => ("TipL","Body"),
                    8 => ("FinL","Body"), 9 => ("Shard0","Body"),
                    _ => ("FootL","FootR")
                };
                var left=Bone(a);
                var right=Bone(b);
                Require(left && right,"travel joints "+id);
                Vector3 Span() => actor.transform.InverseTransformVector(left.position-right.position);
                var bounds=new Bounds();
                var retreat=mob.ranged ? .25f : id is 3 or 10 ? .35f : .55f;
                var input=new Command { move=Vector2.down*retreat };
                for (int f=0;f<frames;f++)
                {
                    trial.StepFrame(dt,Mathf.RoundToInt((f+1)*dt*1000),input);
                    view.transform.rotation=Quaternion.Euler(48,0,0);
                    stage.Update(dt);
                    Require(actor.running>.05f && !mob.attacking,"sliding during pursuit "+id+" frame "+f);
                    if (f==0) bounds=new Bounds(Span(),Vector3.zero);
                    else bounds.Encapsulate(Span());
                    if (!movie && f==4) yield return Snap($"travel/game-{id:D2}");
                    if (movie || f is 1 or 3 or 5 or 7)
                    {
                        float height=id switch { 1=>.9f, 5=>.62f, 6 or 10=>1.89f, 3 or 8 or 9=>1.58f, _=>1.2f };
                        view.orthographicSize=Mathf.Max(1.45f,height*1.47f);
                        view.transform.rotation=Quaternion.Euler(22,-70,0);
                        view.transform.position=Stage.At(mob.pos,height)-view.transform.forward*34;
                        yield return Snap($"travel/step-{(id-1)*frames+f:D3}");
                    }
                }
                float travel=Vector2.Distance(mob.pos,start);
                float range=id is 4 or 6 or 8 or 9 ? bounds.size.magnitude : bounds.size.z;
                Debug.Log($"STARFALL TRAVEL {id} ground={travel:F3} joint range={range:F3}");
                Require(travel>2 && Mathf.Abs(travel-mob.walked)<.01f && range>.12f,"travel range "+id);
                var pose=Span();
                trial.stasis=1;
                trial.StepFrame(dt,1600,input);
                stage.Update(dt);
                Require((Span()-pose).magnitude<.001f,"stasis changed gait "+id);
            }
            Debug.Log("STARFALL TRAVEL PASS");
            Application.Quit();
        }
    }
}
#endif

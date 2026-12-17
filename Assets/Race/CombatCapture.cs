#if STARFALL_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        // Hold the room and approach distance constant for comparing warnings.
        // After placement, combat and feedback are driven by normal commands.
        IEnumerator CombatCapture(bool movie)
        {
            Directory.CreateDirectory("captures/combat");
            ApplyQuality(false);
            var map=Dungeon.Generate(catalog,42);
            int crits=0,kills=0,reflections=0;
            const int fps=24, frames=84;
            for (int id=1;id<=10;id++)
            {
                selectedHero=id switch { 2 or 7=>Hero.Warrior, 4 or 8 or 10=>Hero.Archer, _=>Hero.Mage };
                mode=Mode.Random;
                stage?.Dispose();
                trial=new Trial(catalog,map,selectedHero);
                var mob=trial.foes.Find(e=>e.model==id);
                Require(mob!=null,"missing guardian "+id);
                trial.foes.Clear();
                trial.foes.Add(mob);
                Vector2 center=trial.Center(21);
                trial.player=center+new Vector2(-2,-2);
                mob.pos=center+new Vector2(2,1);
                trial.facing=(mob.pos-trial.player).normalized;
                Require(trial.Clear(mob.pos) && trial.Clear(trial.player) && trial.Visible(trial.player,mob.pos),"duel tiles");
                stage=new Stage(view,trial);
                ClearNumbers();
                trial.impact+=(foe,amount,critical)=>{
                    DamageNumber(foe,amount,critical);
                    if (critical) crits++;
                    if (foe.hp==0) kills++;
                };
                trial.effect=(cue,at)=>{
                    if (cue=="reflect") reflections++;
                    Effect(cue,at);
                };
                Go(Page.Playing);
                flash=tipDuration=0;
                bool warned=false,active=false;
                for (int f=0; f<frames; f++)
                {
                    float time=f/(float)fps;
                    var command=new Command();
                    // Dodge across the pounce, leave the pool and burst out of
                    // the time field. Stand in the roots to test the dash escape.
                    if (id is 1 or 4 && time>.39f && time<1.02f)
                        command.move=Vector2.up;
                    if (id==10 && f==34 || id==7 && f==33)
                    {
                        command.move=id==7 ? (mob.pos-trial.player).normalized : Vector2.right;
                        command.dash=true;
                    }
                    if (id==2 && f==16) command.skill=true;
                    if (id==5 && f==24) command.skill=true;
                    if (id==8 && f==37) command.skill=true;
                    if (id==10 && time>1.98f && time<2.42f)
                        command.move=(mob.pos-trial.player).normalized;
                    command.fire=time>(id switch { 3=>1.45f, 9=>1.05f, 10=>2.17f, 5=>1.3f, _=>1.56f });
                    for (int part=0;part<3;part++)
                    {
                        trial.Step(1f/(3*fps),(f*3+part+1)*1000/(3*fps),command);
                        command.skill=command.dash=false;
                    }
                    warned|=mob.wind>0;
                    active|=trial.hazards.Exists(h=>h.age>=0);
                    flash=Mathf.Max(0,flash-1f/fps);
                    tipDuration-=1f/fps;
                    stage.Update(1f/fps);
                    if (f==12 || f==30) stage.Update(0);
                    if (movie || f is 11 or 21 or 29 or 37 or 51 or 63 or 71 or 79)
                    {
                        // Keep the same camera angle. Include a normal play
                        // frame per encounter alongside the close-ups.
                        if (!movie && f==11) yield return Snap($"combat/game-{id:D2}");
                        view.orthographicSize=5.8f;
                        var focus=Stage.At(center+Vector2.down*.2f,1.12f);
                        view.transform.position+=focus-Stage.At(trial.player,1.75f);
                        yield return Snap($"combat/frame-{(id-1)*frames+f:D4}");
                    }
                }
                Require(warned && active && !trial.Ended,"guardian cast and survival "+id);
                if (id==5) Require(trial.foes.Count==3,"two displayed hatchlings");
                Debug.Log($"STARFALL DUEL {id} {selectedHero.name} hp={trial.hp} enemy={mob.hp} foes={trial.foes.Count}");
                yield return null;
            }
            Require(crits>0 && kills>0 && reflections>0,"combat feedback");
            Debug.Log($"STARFALL COMBAT CAPTURE PASS {crits} crits {kills} defeats {reflections} reflections");
            Application.Quit();
        }
    }
}
#endif

#if STARFALL_QA
using System.Collections;
using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        ArtRig CheckPlayable(Hero hero)
        {
            ArtRig actor=null;
            foreach (var rig in FindObjectsByType<ArtRig>(FindObjectsInactive.Exclude))
            {
                if (rig.kind=="melee" || rig.kind=="ranged") continue;
                Require(!actor && rig.kind==hero.model,"one selected hero");
                actor=rig;
            }
            Require(actor && actor.transform.position==Stage.At(trial.player),"hero spawn");
            int count=hero==Hero.Archer ? 9 : hero==Hero.Warrior ? 7 : 10;
            Require(actor.renderers.Length==count && actor.mid && actor.hem,"hero rig "+hero.name);
            foreach (var r in actor.renderers)
            {
                Mesh mesh;
                if (r is SkinnedMeshRenderer skin)
                {
                    Require(skin.bones.Length==(r.transform==actor.mantle ? 3 : 2),"hero skin");
                    mesh=skin.sharedMesh;
                }
                else mesh=r.GetComponent<MeshFilter>().sharedMesh;
                Require(mesh && mesh.vertexCount>0 && r.sharedMaterial.shader.isSupported &&
                    Finite(r.bounds.size.sqrMagnitude) && r.bounds.size.magnitude>0,"hero part "+r.name);
            }
            return actor;
        }

        // The two extra actors are only for comparing proportions under the
        // same light. Each individual gameplay shot uses the selected player.
        IEnumerator Lineup()
        {
            var center=trial.gates[0]-Vector2.up*4.55f;
            int stone=System.Array.FindIndex(trial.map.markers,m=>m.kind=="upgrade");
            bool used=trial.used[stone];
            var facing=trial.facing;
            var player=trial.player;
            var angle=view.transform.rotation;
            var extras=new GameObject("Hero study");
            try
            {
                artCapture=true;
                trial.used[stone]=true;
                trial.player=center;
                var mage=Art.Create("mage",extras.transform);
                var archer=Art.Create("archer",extras.transform);
                mage.position=Stage.At(center-Vector2.right*2.48f);
                archer.position=Stage.At(center+Vector2.right*2.55f);
                Look.Glow(mage.GetComponent<ArtRig>().orb,Vector3.zero,"5AE9FF",.86f);
                foreach (bool front in new[]{true,false})
                {
                    trial.facing=front?new Vector2(-.17f,-1).normalized:Vector2.up;
                    mage.rotation=Quaternion.Euler(0,front?157:0,0);
                    archer.rotation=Quaternion.Euler(0,front?203:0,0);
                    Art.Animate(mage,.5f,0,0,0);
                    Art.Animate(archer,.5f,0,0,0);
                    stage.Update(0);
                    view.orthographicSize=2.38f;
                    view.transform.rotation=Quaternion.Euler(16,0,0);
                    view.transform.position=Stage.At(center,1.47f)-view.transform.forward*34;
                    yield return Snap(front?"trio":"trio-back");
                }
            }
            finally
            {
                extras.SetActive(false);
                Destroy(extras);
                artCapture=false;
                trial.used[stone]=used;
                trial.player=player;
                trial.facing=facing;
                view.transform.rotation=angle;
                stage.Update(0);
            }
        }

        IEnumerator CheckHeroes()
        {
            var map=trial.map;
            Home();
            Go(Page.Seed);
            NewMap(42);
            Back();
            Require(page==Page.Seed && trial==null && !busy && pendingMap==null,"cancel hero selection");
            Home();
            foreach (var hero in Hero.All)
            {
                PickHero(map,Mode.Lesson);
                yield return null;
                yield return new WaitForEndOfFrame();
                Require(focus==System.Array.IndexOf(Hero.All,selectedHero),"last hero focus");
                Require(PointClick(buttons[System.Array.IndexOf(Hero.All,hero)].rect.center),"select hero");
                while (busy) yield return null;
                Require(page==Page.Count && trial.hero==hero && trial.map==map &&
                    PlayerPrefs.GetString("starfall.hero")==hero.model,"hero enters selected map");
                Go(Page.Playing);
                var rig=CheckPlayable(hero);
                if (hero==Hero.Warrior) yield return Lineup();
                var t=trial;
                t.player=t.Center(3)+new Vector2(-.38f,1.5f);
                var target=t.foes.Find(e=>!e.ranged);
                t.facing=(target.pos-t.player).normalized;
                stage.Update(0);
                var start=rig.right.rotation;
                int ticks=hero==Hero.Mage?16:hero==Hero.Warrior?11:10;
                for (int i=0;i<ticks;i++)
                {
                    t.Step(1/60f,7000+i*1000/60,new Command{
                        skill=i==0, fire=i==0 && hero==Hero.Warrior, aim=t.facing
                    });
                    stage.Update(1/60f);
                }
                Require(t.skillRecharge>5 && t.power>0 && Quaternion.Angle(start,rig.right.rotation)>2,"skill motion");
                CheckPlayable(hero);
                yield return Snap(hero.skillCue);
                Pause();
                PickHero(map,mode);
                Back();
                Require(page==Page.Pause && trial==t,"cancel restart");
                Begin(map,mode);
                while (busy) yield return null;
                Require(trial!=t && trial.hero==hero && trial.skillRecharge==0 && !trial.Upgraded,"retry "+hero.name);
                CheckPlayable(hero);
                Home();
            }
            Debug.Log("STARFALL QA HEROES PASS: selection, loadouts, live skill poses and resets");
        }
    }
}
#endif

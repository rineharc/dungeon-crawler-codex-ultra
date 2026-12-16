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
            var animator=actor.GetComponentInChildren<Animator>();
            Require(animator && animator.avatar && animator.avatar.isValid && animator.isHuman &&
                !animator.enabled,"playable "+hero.name+" avatar");
            Require(actor.left==animator.GetBoneTransform(HumanBodyBones.LeftHand) &&
                actor.right==animator.GetBoneTransform(HumanBodyBones.RightHand) &&
                actor.footL==animator.GetBoneTransform(HumanBodyBones.LeftFoot) &&
                actor.footR==animator.GetBoneTransform(HumanBodyBones.RightFoot),hero.name+" limb bindings");
            if (hero==Hero.Warrior)
            {
                var grip=actor.right.Find("Right grip");
                Require(actor.renderers.Length==3 && grip &&
                    System.Array.Exists(actor.renderers,r=>r.transform.parent==grip) &&
                    System.Array.Exists(actor.renderers,r=>r.transform.parent.name=="Left grip"),"Warrior gear");
            }
            else if (hero==Hero.Mage)
                Require(actor.renderers.Length==4 && actor.staff && actor.staff.IsChildOf(actor.left) &&
                    actor.orb && actor.orb.IsChildOf(actor.staff) && actor.mantle && actor.mid && actor.hem,
                    "Mage staff, moonstone and mantle");
            else Require(actor.renderers.Length==5 && actor.bow && actor.bow.parent==actor.left &&
                actor.draw && actor.draw.parent==actor.bow && actor.bow.GetComponentInChildren<SkinnedMeshRenderer>() &&
                actor.quiver && actor.quiver.parent==actor.chest && actor.mantle && actor.mid && actor.hem,
                "Archer bow, string, quiver and cloak");
            foreach (var r in actor.renderers)
            {
                Require(r && r.enabled && r.gameObject.activeInHierarchy,"active hero part");
                Mesh mesh;
                if (r is SkinnedMeshRenderer skin)
                {
                    mesh=skin.sharedMesh;
                    int expectedBones=r.transform==actor.mantle ? 3 :
                        hero==Hero.Archer && r.transform.IsChildOf(actor.bow) ? 2 : 67;
                    Require(mesh && skin.bones.Length==expectedBones && skin.bones.Length==mesh.bindposeCount &&
                        System.Array.TrueForAll(skin.bones,b=>b),"hero skin");
                }
                else mesh=r.GetComponent<MeshFilter>().sharedMesh;
                Require(mesh && mesh.vertexCount>0 && r.sharedMaterial.shader.isSupported &&
                    Finite(r.bounds.size.sqrMagnitude) && r.bounds.size.magnitude>0,"hero part "+r.name);
            }
            return actor;
        }

        // Drive the selected player along First Light's clear central aisle.
        // Measure the feet relative to each other so world travel cannot pass.
        IEnumerator WarriorTravel(ArtRig actor)
        {
            var skin=CheckBody(actor);
            var steel=skin.sharedMaterial;
            var grip=actor.right.Find("Right grip");
            var offset=grip.localPosition;
            var rotation=grip.localRotation;
            const float dt=1/60f;
            int frame=0;
            void Tick(Command input)
            {
                trial.Step(dt,++frame*1000/60,input);
                stage.Update(dt);
                Require(actor.transform.position==Stage.At(trial.player),"Warrior root drift");
                Require(grip.localPosition==offset && Quaternion.Angle(grip.localRotation,rotation)<.1f,
                    "Warrior grip drift");
            }
            float walk=0, run=0;
            foreach (bool running in new[]{false,true})
            {
                var move=Vector2.down*(running ? 1 : .34f);
                var start=trial.player;
                float left=0, right=0;
                for (int i=0;i<90;i++)
                {
                    Tick(new Command { move=move });
                    float rise=actor.footL.position.y-actor.footR.position.y;
                    left=Mathf.Max(left,rise);
                    right=Mathf.Max(right,-rise);
                    if (i==43) yield return Snap(running ? "warrior-run" : "warrior-walk");
                }
                Require(Vector2.Distance(trial.player,start+move*(Trial.Speed*90*dt))<.01f,"Warrior travel");
                if (running) run=Mathf.Min(left,right);
                else walk=Mathf.Min(left,right);
            }
            Require(walk>.08f && run>walk+.05f,$"Warrior foot lift walk {walk:F2}, run {run:F2}");
            var before=trial.player;
            for (int i=0;i<30;i++)
            {
                Tick(new Command { dash=i==0, move=i==0 ? Vector2.up : Vector2.zero, aim=Vector2.down });
                if (i==5) yield return Snap("warrior-dash");
            }
            Require(trial.player.y-before.y>4 && trial.dash==0 && trial.recharge>0,"Warrior retreating dash");

            Vector3 LocalFoot(Transform foot) => actor.transform.InverseTransformPoint(foot.position);
            var lead=LocalFoot(actor.footL);
            var support=LocalFoot(actor.footR);
            Require(support.x-lead.x>.4f && lead.z-support.z>.16f,"Warrior standing stance");
            float startHeight=actor.right.position.y, lift=0, advance=0, stepLift=0;
            for (int i=0;i<40;i++)
            {
                Tick(new Command { fire=i==0 });
                lift=Mathf.Max(lift,actor.right.position.y-startHeight);
                var step=LocalFoot(actor.footL)-lead;
                advance=Mathf.Max(advance,step.z);
                stepLift=Mathf.Max(stepLift,step.y);
                Require(Vector3.Distance(LocalFoot(actor.footR),support)<.015f,"Warrior support foot slipped");
                if (i==9) yield return Snap("cleave");
            }
            Require(lift>.25f && advance>.2f && stepLift>.06f && trial.cast==0 &&
                Vector3.Distance(LocalFoot(actor.footL),lead)<.015f,"Warrior Cleave step and recovery");
            trial.hurt=.9f;
            for (int i=0;i<60;i++) Tick(default);
            Require(skin.sharedMaterial==steel,"Warrior material after hit flash");
            Debug.Log($"STARFALL QA Warrior walk {walk:F2}, run {run:F2}, Cleave {lift:F2}, step {advance:F2}, rise {stepLift:F2}, dash and gear passed");
        }

        static SkinnedMeshRenderer CheckBody(ArtRig actor)
        {
            var body=System.Array.Find(actor.renderers,r=>r is SkinnedMeshRenderer skin && skin.bones.Length==67)
                as SkinnedMeshRenderer;
            Require(body,actor.kind+" body");
            var mat=body.sharedMaterial;
            Require(mat && mat.shader.name=="Universal Render Pipeline/Lit" && mat.GetTexture("_BaseMap"),
                actor.kind+" body material");
            Require(!mat.GetTexture("_BumpMap") && !mat.GetTexture("_MetallicGlossMap") &&
                mat.GetFloat("_Metallic")==0 && mat.GetFloat("_Smoothness")==.5f,
                actor.kind+" matching base color only");
            return body;
        }

        // Check what the built player actually uploads, including changes to
        // already-loaded skins when switching graphics profiles.
        static void CheckBodyTextures(ArtRig actor,bool light)
        {
            Require(QualitySettings.GetQualityLevel()==(light?0:1),"hero graphics profile");
            var map=CheckBody(actor).sharedMaterial.GetTexture("_BaseMap") as Texture2D;
            int limit=HeroMipLimit(light);
            const int size=8192;
            Require(map && map.width==size && map.height==size && map.mipmapCount>1 &&
                map.activeMipmapLimit==limit,$"{actor.kind} _BaseMap expected {size}px with mip limit {limit}");
            Debug.Log($"STARFALL QA {(light?"Light":"Detailed")} {actor.kind} _BaseMap {map.graphicsFormat} {size}px -> {size>>limit}px");
        }

        // The two extra actors are only for comparing proportions under the
        // same light. Each individual gameplay shot uses the selected player.
        IEnumerator Lineup(ArtRig warrior)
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
                var trio=new[]{mage.GetComponent<ArtRig>(),warrior,archer.GetComponent<ArtRig>()};
                Debug.Log($"STARFALL QA max texture {SystemInfo.maxTextureSize}px, graphics memory {SystemInfo.graphicsMemorySize} MB");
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
                    if (!front) continue;
                    view.orthographicSize=.64f;
                    view.transform.rotation=Quaternion.Euler(8,0,0);
                    foreach (var actor in trio)
                    {
                        CheckBodyTextures(actor,false);
                        view.transform.position=actor.head.position-Vector3.up*.12f-view.transform.forward*34;
                        yield return Snap(actor.kind+"-portrait");
                    }
                }
                foreach (bool light in new[]{true,false})
                {
                    ApplyQuality(light);
                    yield return null;
                    foreach (var actor in trio) CheckBodyTextures(actor,light);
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
                var rig=hero==Hero.Archer ? CheckRangedHero(hero,"entering play") : CheckPlayable(hero);
                if (hero==Hero.Warrior)
                {
                    yield return Lineup(rig);
                    yield return WarriorTravel(rig);
                }
                else if (hero==Hero.Archer)
                {
                    trial.player=trial.gates[0]-Vector2.up*5.5f;
                    stage.Update(0);
                    yield return Study();
                }
                var t=trial;
                t.player=t.Center(3)+new Vector2(-.38f,1.5f);
                var target=t.foes.Find(e=>!e.ranged);
                int health=target.hp;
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
                if (hero==Hero.Warrior) Require(t.cast>0 && target.hp<health,"Cleave during Aegis");
                CheckPlayable(hero);
                yield return Snap(hero.skillCue);
                Pause();
                PickHero(map,mode);
                Back();
                Require(page==Page.Pause && trial==t,"cancel restart");
                Begin(map,mode);
                while (busy) yield return null;
                Require(trial!=t && trial.hero==hero && trial.skillRecharge==0 && !trial.Upgraded,"retry "+hero.name);
                if (hero==Hero.Archer) CheckRangedHero(hero,"retry");
                else CheckPlayable(hero);
                Home();
            }
            Debug.Log("STARFALL QA HEROES PASS: selection, loadouts, live skill poses and resets");
        }
    }
}
#endif

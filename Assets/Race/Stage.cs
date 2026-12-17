using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Starfall
{
    public sealed class Stage
    {
        public const string Mint = "51F4DE", Gold = "FFBE50", Red = "FF583D";
        public static readonly string[] Seals = { "SUN", "TWIN", "STAR", "MOON" };
        public static readonly string[] Colors = { Gold, "D8B3FF", Mint, "F6BCEA" };
        public static Vector3 At(Vector2 p,float h=0) => new Vector3(p.x,h,p.y);
        readonly Camera camera;
        readonly Transform root, hero, valley;
        readonly Transform[] rooms, locks;
        readonly List<ArtRig> actors=new();
        readonly List<Transform> warnings=new();
        readonly CombatFeedback feedback;
        readonly AbilityArt abilities;
        internal float Clock => phase;
        readonly CourtRelic[] relics;
        readonly EncounterArt[] encounters;
        float foePhase;
        static readonly int Focus = Shader.PropertyToID("_StarfallFocus");
        readonly List<Transform> shots = new List<Transform>();
        readonly List<Transform> arrows = new List<Transform>();
        readonly Transform bow;
        readonly HeroEffects heroEffects;
        readonly List<Transform> trails = new List<Transform>();
        readonly List<Transform> drops = new List<Transform>();
        readonly List<Vector3> velocities = new List<Vector3>();
        readonly Trial t;
        List<Vector2> path;
        float pulseStart,phase;
        Vector2 previous;

        public static Transform Node(string label,Transform parent,Vector3 position = default)
        {
            var tr = new GameObject(label).transform;
            tr.SetParent(parent,false);
            tr.localPosition = position;
            return tr;
        }
        public static Transform Gem(Transform parent, string color, Vector3 p, Vector3 size, float emission=1)
        {
            var tr = Node("Prism",parent);
            tr.localPosition = p;
            tr.localScale = size;
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh = Look.Prism;
            var mesh = tr.gameObject.AddComponent<MeshRenderer>();
            mesh.sharedMaterial = Look.Mat(color,emission);
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            return tr;
        }
        public static void Foot(Transform actor, bool mage)
        {
            var stone = new Stonework();
            if (mage)
            {
                // A fine brass sight underfoot leaves the cast shadow visible.
                stone.Ring(Vector3.up*.04f,.73f,.028f,"88572F",40,0);
                stone.Ring(Vector3.up*.041f,.70f,.025f,"F7DE9F",40,.21f);
                stone.Inlay(new Vector3(0,.042f,.71f),new Vector3(0,.042f,1.02f),.22f,.005f,Mint,.55f);
            }
            else
            {
                stone.Ring(Vector3.up*.04f,.56f,.055f,"622732",32,0);
                stone.Ring(Vector3.up*.042f,.536f,.02f,"E48447",32,.19f);
            }
            stone.Attach(Node("Compass",actor),false);
        }

        static Transform Warning(Transform parent, bool ranged)
        {
            var warning = Node("Telegraph",parent);
            var lines = new Stonework();
            var p = Vector3.up*.08f;
            if (ranged)
            {
                // Keep the original 24 marks and widening lane. Each point
                // indicates the locked direction even after the player dodges.
                for (int j=0; j<24; ++j)
                {
                    Vector3 tail = p + Vector3.forward*(.305f+j*.55f);
                    Vector3 tip = tail + Vector3.forward*.39f;
                    lines.Inlay(tail,tip,.156f,.036f,"842232",.24f);
                    lines.Inlay(tail+Vector3.up*.003f,tip+Vector3.up*.003f,.124f,.01f,Red,1);
                }
            }
            else
            {
                // The outer edge remains the exact damage radius.
                lines.Ring(p,2.45f,.19f,"802234",64,.2f);
                lines.Ring(p+Vector3.up*.004f,2.43f,.132f,Red,64,1);
                for (int j=0; j<24; ++j)
                {
                    var ray = Quaternion.Euler(0,j*15,0)*Vector3.forward;
                    lines.Inlay(p+ray*2.26f,p+ray*(j%3==0 ? 1.88f : 2.08f),.18f,0,Red,1);
                }
            }
            lines.Attach(warning,false);
            return warning;
        }
        public Stage(Camera camera, Trial trial)
        {
            this.camera = camera;
            t = trial;
            root = Node("The suspended court",null);
            Look.Sunlight(camera);
            valley=Look.Ravine(root);
            rooms = new Transform[t.map.rooms.Length];
            for (int i = 0; i < rooms.Length; i++)
            {
                var id = t.map.rooms[i].id;
                var prefab = Resources.Load<Chamber>("Rooms/"+id);
                if (!prefab || prefab.designId != id) throw new Exception("Missing chamber: "+id);
                var room = Object.Instantiate(prefab,At(t.Center(i)),Quaternion.identity,root);
                room.Build(t,i);
                rooms[i] = room.transform;
            }

            hero = Art.Create(t.hero.model,root);
            if (t.advanced) hero.GetComponent<ArtRig>().flashThreshold=.91f;
            if (t.hero==Hero.Archer) bow=hero.GetComponent<ArtRig>().bow;
            heroEffects = new HeroEffects(root,t);
            if (t.hero==Hero.Mage) Look.Glow(hero.GetComponent<ArtRig>().orb,Vector3.zero,"5AE9FF",.86f);
            Foot(hero,true);
            if (t.advanced)
            {
                feedback=new CombatFeedback(root,t);
                abilities=new AbilityArt(root,t);
                t.impact+=feedback.Impact;
            }
            AddGuardians();

            locks = new Transform[t.gates.Length];
            for (int i = 0; i < locks.Length; i++)
            {
                var j = t.map.joins[t.map.gates[i].join];
                var gate = locks[i] = Node("Seal "+Seals[i],root,At(t.gates[i]));
                if (t.Center(j.a).x != t.Center(j.b).x) gate.localRotation = Quaternion.Euler(0,90,0);
                Art.BuildGate(gate,Colors[i]);
                var gallery=Node("Arcade",root,gate.position);
                gallery.localRotation=gate.localRotation;
                Art.BuildGallery(gallery);
            }
            relics = new CourtRelic[t.used.Length];
            for (int i=0; i<relics.Length; i++)
            {
                string kind=t.map.markers[i].kind;
                if (kind=="melee" || kind=="ranged") continue;
                var baseNode = Node(kind,root,At(t.Point(i)));
                var stone = new Stonework();
                string color = kind=="switch" ? Colors[t.LockFor(i)] : kind=="upgrade" ? "CC97FF" : Mint;
                float radius = kind=="exit" ? 1.9f : 1.24f;
                stone.Ring(Vector3.up*.026f,radius,.046f,"AE753C",48,0);
                stone.Ring(Vector3.up*.028f,radius-.09f,.032f,color,48,.22f);
                stone.Ring(Vector3.up*.029f,radius-.16f,.042f,"EEC582",4,.14f);
                if (kind!="start") relics[i]=CourtRelic.Spawn(kind,baseNode,color);
                stone.Attach(baseNode);
            }
            encounters=new EncounterArt[t.objects.Count];
            for (int i=0;i<encounters.Length;i++)
                encounters[i]=new EncounterArt(t.objects[i],rooms[Trial.RoomAt(t.map,t.objects[i].pos)]);
            camera.orthographic = true;
            camera.transform.rotation = Quaternion.Euler(48,0,0);
            previous = t.player;
            Update(0);
        }
        // A brood appends at most two foes per Scarab. Existing indices
        // stay stable for hit tracking, animation phases and death effects.
        void AddGuardians()
        {
            while (actors.Count<t.foes.Count)
            {
                var e=t.foes[actors.Count];
                var actor=Expansion.Spawn(e,root);
                // CombatFeedback keeps the body textures visible during impact.
                var rig=actor.GetComponent<ArtRig>();
                if (t.advanced) rig.flashThreshold=1;
                if (e.minion) actor.localScale=Vector3.one*.54f;
                Foot(actor,false);
                actors.Add(rig);
                bool classic=!t.advanced || e.model==0 || e.model==5;
                warnings.Add(classic ? Warning(root,e.ranged) : null);
            }
        }

        public void Dispose()
        {
            if (feedback!=null) t.impact-=feedback.Impact;
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        public void Burst(string kind, Vector2 pos)
        {
            if (kind=="warning") return;
            if (feedback!=null)
            {
                if (kind=="hurt" || kind=="fall") { feedback.Hurt(); return; }
                if (kind=="spark") return;
                if (kind=="shatter" && t.reward==null) return;
                if (kind=="reflect") { feedback.Reflect(pos); return; }
            }
            heroEffects.Begin(kind,pos);
            if (kind==t.hero.attackCue) return;
            if (kind=="switch")
            {
                int i = Array.FindIndex(t.map.markers,m=>m.kind=="switch" &&
                    t.Center(m.room)+new Vector2(m.x,m.y)*2 == pos);
                int g = t.LockFor(i);
                var j = t.map.joins[t.map.gates[g].join];
                var delta = (t.Center(j.b)-t.Center(j.a)).normalized;
                path = Route.Path(t,pos,t.gates[g]-delta) ?? Route.Path(t,pos,t.gates[g]+delta);
                pulseStart=phase;
            }
            string color = kind=="hurt" || kind=="fall" || kind=="shatter" ? Red : kind=="switch" ? Gold : kind==t.hero.skillCue || kind=="spark" ? t.hero.color : Mint;
            for (int i=0; i<9 && drops.Count<80; i++)
            {
                var tr = Gem(root,color,At(pos,.8f),Vector3.one*.155f);
                drops.Add(tr);
                velocities.Add(Quaternion.Euler(0,40*i,0)*new Vector3(0,2+i%3,2+i%4));
            }
        }

        void Effects(float dt)
        {
            for (int i=drops.Count-1; i>=0; i--)
            {
                var tr=drops[i];
                velocities[i] += Vector3.down * (16*dt);
                tr.position += velocities[i]*dt;
                tr.Rotate(240*dt,0,140*dt);
                if (tr.position.y<.07f)
                {
                    Object.Destroy(tr.gameObject);
                    drops.RemoveAt(i);
                    velocities.RemoveAt(i);
                }
            }
            if (path==null) return;
            int head = Mathf.FloorToInt((phase-pulseStart)*16);
            while (trails.Count<12) trails.Add(Gem(root,Gold,Vector3.zero,Vector3.one));
            for (int i=0; i<trails.Count; i++)
            {
                int k=head-i;
                var tr=trails[i];
                tr.gameObject.SetActive(k>=0 && k<path.Count);
                if (!tr.gameObject.activeSelf) continue;
                tr.position=At(path[k],.11f);
                tr.localScale=new Vector3(1.15f-i*.08f,.065f,1.15f-i*.08f);
                tr.localRotation=Quaternion.Euler(0,45,0);
            }
            if (head>path.Count+12) path=null;
        }

        public void Update(float dt, float preview=0)
        {
            phase+=dt;
            feedback?.Update(dt);
            if (t.stasis<=0) foePhase+=dt;
            foreach (var item in encounters) item.Pose(phase);
            Vector2 anchor=Vector2.Lerp(t.player,t.gates[0]-Vector2.up*4,preview);
            camera.orthographicSize=Mathf.Max(8.1f,11.2f/camera.aspect);
            var target=At(anchor,1.75f);
            valley.position=At(anchor*.72f,-9);
            camera.transform.position = target - camera.transform.forward*34;
            if (feedback!=null) camera.transform.position+=feedback.Shake;
            float side = camera.orthographicSize*camera.aspect+14;
            for (int i=0; i<rooms.Length; i++)
            {
                Vector2 d=t.Center(i)-anchor;
                bool visible = Mathf.Abs(d.x)<side && Mathf.Abs(d.y)<32;
                if (rooms[i].gameObject.activeSelf != visible) rooms[i].gameObject.SetActive(visible);
            }
            hero.position=At(t.player);
            Shader.SetGlobalVector(Focus,hero.position+Vector3.up*1.36f);
            hero.rotation=Quaternion.LookRotation(At(t.facing));
            var velocity=dt>0 ? hero.InverseTransformDirection(At(t.player-previous))/dt : Vector3.zero;
            Art.Animate(hero,phase,t.player!=previous?1:0,t.cast/t.hero.interval,t.hurt/.9f,t.power/t.hero.duration,
                velocity,t.dash/Trial.DashTime);
            heroEffects.Update(phase);
            previous=t.player;
            AddGuardians();
            abilities?.Update(foePhase);
            for (int i=0; i<actors.Count; i++)
            {
                var e=t.foes[i];
                var rig=actors[i];
                var tr=rig.transform;
                bool show=!e.hidden && (e.pos-t.player).sqrMagnitude < side*side;
                var warn=warnings[i];
                bool classic=warn && show && e.hp>0 && !e.attacking && e.wind>0;
                if (warn) warn.gameObject.SetActive(classic);
                if (e.hp==0)
                {
                    tr.position=At(e.pos);
                    if (e.facing!=Vector2.zero) tr.rotation=Quaternion.LookRotation(At(e.facing));
                    bool dying=feedback!=null && feedback.Pose(e,tr);
                    tr.gameObject.SetActive(show && dying);
                    continue;
                }
                // Measure ground travel across all simulation steps. Teleports,
                // pounces and dives have their own poses and never count as steps.
                float distance=e.walked-rig.lastWalked;
                rig.lastWalked=e.walked;
                tr.gameObject.SetActive(show);
                if (!show) continue;
                tr.position=At(e.pos,e.lift);
                bool walking=distance>0;
                var forward=e.model!=0 && walking && !e.attacking ? e.heading : e.facing;
                if (forward!=Vector2.zero)
                {
                    var rotation=Quaternion.LookRotation(At(forward));
                    // Face the direction of travel when circling or withdrawing.
                    // Turn back to the locked target during the wind-up.
                    tr.rotation=e.model==0 || !t.advanced || !e.ranged && e.model!=2
                        ? rotation : Quaternion.RotateTowards(tr.rotation,rotation,
                            900*Mathf.Max(0,foePhase+i-rig.lastPhase));
                }
                if (walking || feedback==null || !feedback.Hold(e))
                    Art.Animate(tr,foePhase+i,walking ? 1 : 0,e.wind>0?1-e.wind/e.Delay:0,e.hurt/.16f,
                        distance:distance,leap:e.leap);
                feedback?.Pose(e,tr);
                if (!classic) continue;
                warn.SetPositionAndRotation(tr.position,tr.rotation);
                warn.localScale=e.ranged?new Vector3(1+3*(1-e.wind/e.Delay),1,1):Vector3.one;
            }
            for (int i=0; i<locks.Length; i++) locks[i].gameObject.SetActive(!t.Open(i));
            for (int i=0; i<relics.Length; i++)
            {
                if (relics[i]) relics[i].Pose(phase,t.used[i]);
            }
            int gems=0, shafts=0;
            foreach (var s in t.shots)
            {
                var direction=Quaternion.LookRotation(At(s.velocity));
                if (!s.hostile && t.hero==Hero.Archer)
                {
                    if (shafts==arrows.Count) arrows.Add(HeroEffects.Arrow(root));
                    var arrow=arrows[shafts++];
                    arrow.gameObject.SetActive(true);
                    // Form the light at the moving hand before it joins the
                    // simulated trajectory. Never move the gameplay hitbox.
                    float age=Trial.Shot.PlayerLifetime-s.life;
                    float flight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.12f,age));
                    var origin=bow.position+bow.up*.055f;
                    arrow.localScale=Vector3.one*Mathf.SmoothStep(0,1,age/.075f);
                    arrow.SetPositionAndRotation(Vector3.Lerp(origin,At(s.pos,1),flight),direction);
                    continue;
                }
                if (gems==shots.Count) shots.Add(Gem(root,Mint,Vector3.zero,Vector3.one));
                var tr=shots[gems++];
                tr.gameObject.SetActive(true);
                tr.SetPositionAndRotation(At(s.pos,1),direction*Quaternion.Euler(0,0,(s.hostile ? foePhase : phase)*540));
                tr.localScale=s.hostile ? Vector3.one*.59f : new Vector3(.25f,.25f,1.02f);
                tr.GetComponent<MeshRenderer>().sharedMaterial=Look.Mat(s.hostile ? Red : Mint,1.65f);
            }
            for (int i=gems;i<shots.Count;i++) shots[i].gameObject.SetActive(false);
            for (int i=shafts;i<arrows.Count;i++) arrows[i].gameObject.SetActive(false);
            Effects(dt);
        }
    }
}

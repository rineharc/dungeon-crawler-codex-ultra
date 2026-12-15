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
        readonly Transform[] rooms, actors, warnings, locks, loot;
        static readonly int Focus = Shader.PropertyToID("_StarfallFocus");
        readonly List<Transform> shots = new List<Transform>();
        readonly List<Transform> arrows = new List<Transform>();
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
            heroEffects = new HeroEffects(root,t);
            if (t.hero==Hero.Mage) Look.Glow(hero.GetComponent<ArtRig>().orb,Vector3.zero,"5AE9FF",.86f);
            Foot(hero,true);
            actors = new Transform[t.foes.Count];
            warnings = new Transform[actors.Length];
            for (int i = 0; i < actors.Length; i++)
            {
                var e = t.foes[i];
                actors[i] = Art.Create(e.ranged ? "ranged" : "melee",root);
                Foot(actors[i],false);
                warnings[i] = Warning(root,e.ranged);
            }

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
            loot = new Transform[t.used.Length];
            for (int i=0; i<loot.Length; i++)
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
                if (kind=="exit")
                {
                    for (int side=-1; side<=1; side+=2)
                        Art.Create("pillar",baseNode).localPosition = new Vector3(2.2f*side,0,1);
                    for (int k=0; k<12; k++)
                    {
                        float a = k*Mathf.PI/6;
                        var shard = Gem(baseNode,Mint,new Vector3(Mathf.Sin(a),1.6f+Mathf.Cos(a),0),Vector3.one*.23f);
                        shard.localRotation = Quaternion.Euler(45,k*30,45);
                    }
                }
                else if (kind!="start")
                {
                    stone.Block(Vector3.up*.16f,1.28f,1.28f,.19f,"A57850",.055f,0,45);
                    stone.Block(Vector3.up*.24f,1.12f,1.12f,.115f,"E9C69A",.032f,0,45);
                    stone.Block(Vector3.up*.43f,.98f,.98f,.205f,"6F513D",.04f,0,45);
                    stone.Block(Vector3.up*.49f,1.02f,1.02f,.065f,"F5BB69",.025f,0,45);
                    stone.Block(Vector3.up*.51f,.82f,.82f,.035f,"463A42",.012f,0,45);
                    loot[i] = Gem(baseNode,color,Vector3.up,new Vector3(.74f,1.28f,.74f),.48f);
                    Look.Glow(loot[i],Vector3.zero,color,1.38f);
                }
                stone.Attach(baseNode);
            }
            camera.orthographic = true;
            camera.transform.rotation = Quaternion.Euler(48,0,0);
            previous = t.player;
            Update(0);
        }
        public void Dispose()
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        public void Burst(string kind, Vector2 pos)
        {
            if (kind=="warning") return;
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
            Vector2 anchor=Vector2.Lerp(t.player,t.gates[0]-Vector2.up*4,preview);
            camera.orthographicSize=Mathf.Max(8.1f,11.2f/camera.aspect);
            var target=At(anchor,1.75f);
            valley.position=At(anchor*.72f,-9);
            camera.transform.position = target - camera.transform.forward*34;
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
            for (int i=0; i<actors.Length; i++)
            {
                var e=t.foes[i];
                var tr=actors[i];
                bool show=e.hp>0 && (e.pos-t.player).sqrMagnitude < side*side;
                tr.gameObject.SetActive(show);
                warnings[i].gameObject.SetActive(show && e.wind>0);
                if (!show) continue;
                tr.position=At(e.pos);
                if (e.facing!=Vector2.zero) tr.rotation=Quaternion.LookRotation(At(e.facing));
                Art.Animate(tr,phase+i,e.running?1:0,e.wind>0?1-e.wind/e.Delay:0,e.hurt/.16f);
                if (e.wind<=0) continue;
                var warn=warnings[i];
                warn.SetPositionAndRotation(tr.position,tr.rotation);
                warn.localScale=e.ranged?new Vector3(1+3*(1-e.wind/e.Delay),1,1):Vector3.one;
            }
            for (int i=0; i<locks.Length; i++) locks[i].gameObject.SetActive(!t.Open(i));
            for (int i=0; i<loot.Length; i++)
            {
                if (!loot[i]) continue;
                loot[i].gameObject.SetActive(!t.used[i]);
                loot[i].localPosition=Vector3.up*(1.42f+Mathf.Sin(phase*2+i)*.10f);
                loot[i].localRotation=Quaternion.Euler(0,phase*49,0);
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
                    arrow.SetPositionAndRotation(At(s.pos,1),direction);
                    continue;
                }
                if (gems==shots.Count) shots.Add(Gem(root,Mint,Vector3.zero,Vector3.one));
                var tr=shots[gems++];
                tr.gameObject.SetActive(true);
                tr.SetPositionAndRotation(At(s.pos,1),direction*Quaternion.Euler(0,0,phase*540));
                tr.localScale=s.hostile ? Vector3.one*.59f : new Vector3(.25f,.25f,1.02f);
                tr.GetComponent<MeshRenderer>().sharedMaterial=Look.Mat(s.hostile ? Red : Mint,1.65f);
            }
            for (int i=gems;i<shots.Count;i++) shots[i].gameObject.SetActive(false);
            for (int i=shafts;i<arrows.Count;i++) arrows[i].gameObject.SetActive(false);
            Effects(dt);
        }
    }
}

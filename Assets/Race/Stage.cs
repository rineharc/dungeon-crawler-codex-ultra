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
        readonly Transform root, hero;
        readonly Transform[] rooms, actors, warnings, locks, loot;
        readonly List<Transform> shots = new List<Transform>();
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
            var tr = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            tr.SetParent(parent,false);
            tr.localPosition = p;
            tr.localScale = size;
            var col = tr.GetComponent<Collider>();
            col.enabled = false;
            Object.Destroy(col);
            var mesh = tr.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = Look.Mat(color,emission);
            mesh.shadowCastingMode = ShadowCastingMode.Off;
            return tr;
        }
        public static void Foot(Transform actor, bool mage)
        {
            var stone = new Stonework();
            stone.Ring(Vector3.up*.03f,.68f,.68f,"21263D",16,0);
            if (mage) stone.Ring(Vector3.up*.04f,.77f,.065f,Mint,24);
            stone.Attach(Node("Shadow",actor));
        }
        public Stage(Camera camera, Trial trial)
        {
            this.camera = camera;
            t = trial;
            root = Node("The suspended court",null);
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

            hero = Art.Create("mage",root);
            Foot(hero,true);
            actors = new Transform[t.foes.Count];
            warnings = new Transform[actors.Length];
            for (int i = 0; i < actors.Length; i++)
            {
                var e = t.foes[i];
                actors[i] = Art.Create(e.ranged ? "ranged" : "melee",root);
                Foot(actors[i],false);
                var warning = warnings[i] = Node("Telegraph",root);
                var lines = new Stonework();
                if (e.ranged)
                {
                    for (int j = 0; j < 24; j++)
                        lines.Block(new Vector3(0,.08f,.5f+j*.55f),.13f,.39f,.04f,Red,0,1);
                }
                else lines.Ring(Vector3.up*.08f,2.45f,.14f,Red,32,1);
                lines.Attach(warning);
            }

            locks = new Transform[t.gates.Length];
            for (int i = 0; i < locks.Length; i++)
            {
                var j = t.map.joins[t.map.gates[i].join];
                var gate = locks[i] = Node("Seal "+Seals[i],root,At(t.gates[i]));
                if (t.Center(j.a).x != t.Center(j.b).x) gate.localRotation = Quaternion.Euler(0,90,0);
                var mesh = new Stonework();
                for (int k = -4; k <= 4; k++)
                {
                    float x=k*.66f;
                    mesh.Block(new Vector3(x,1.75f,.02f),.15f,.18f,1.75f,Colors[i],.04f,.75f);
                }
                for (int k = 0; k < 2; k++)
                    mesh.Block(Vector3.up*(.18f+k*1.65f),6,.35f,.19f,"AA7538",.04f);
                mesh.Attach(gate);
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
                stone.Ring(Vector3.up*.026f,radius,.09f,color,32);
                stone.Ring(Vector3.up*.028f,radius-.15f,.065f,color,4);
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
                    stone.Block(Vector3.up*.2f,1.16f,1.16f,.22f,"202E4C",.09f,0,45);
                    loot[i] = Gem(baseNode,color,Vector3.up,new Vector3(.49f,.69f,.49f));
                }
                stone.Attach(baseNode);
            }
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(9.4f,12.5f/camera.aspect);
            camera.transform.rotation = Quaternion.Euler(58,0,0);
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
            if (kind == "warning" || kind == "bolt") return;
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
            string color = kind=="hurt" || kind=="fall" || kind=="shatter" ? Red : kind=="switch" ? Gold : Mint;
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
            var target=At(anchor,.65f);
            camera.transform.position = target - camera.transform.forward*34;
            float side = camera.orthographicSize*camera.aspect+14;
            for (int i=0; i<rooms.Length; i++)
            {
                Vector2 d=t.Center(i)-anchor;
                bool visible = Mathf.Abs(d.x)<side && Mathf.Abs(d.y)<32;
                if (rooms[i].gameObject.activeSelf != visible) rooms[i].gameObject.SetActive(visible);
            }
            hero.position=At(t.player);
            hero.rotation=Quaternion.LookRotation(At(t.facing));
            Art.Animate(hero,phase,t.player!=previous?1:0,t.cast/Trial.CastTime,t.hurt/.9f);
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
                loot[i].localPosition=Vector3.up*(1.14f+Mathf.Sin(phase*3+i)*.16f);
                loot[i].localRotation=Quaternion.Euler(25,phase*65,45);
            }
            while (shots.Count<t.shots.Count) shots.Add(Gem(root,Mint,Vector3.zero,Vector3.one));
            for (int i=0; i<shots.Count; i++)
            {
                var tr=shots[i];
                tr.gameObject.SetActive(i<t.shots.Count);
                if (!tr.gameObject.activeSelf) continue;
                var s=t.shots[i];
                tr.SetPositionAndRotation(At(s.pos,1),Quaternion.LookRotation(At(s.velocity))*Quaternion.Euler(0,0,phase*540));
                tr.localScale = s.hostile ? Vector3.one*.59f : new Vector3(.25f,.25f,1.02f);
                tr.GetComponent<MeshRenderer>().sharedMaterial=Look.Mat(s.hostile ? Red : Mint,1.65f);
            }
            Effects(dt);
        }
    }
}

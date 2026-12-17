#if UNITY_EDITOR
using UnityEngine;
using System;
using System.IO;
using System.Linq;
using Object = UnityEngine.Object;

namespace Starfall
{
    public partial class CourtExport
    {
        // Capture the actual Unity motion drivers with their cloth and weapon
        // children. Store the floor distance corresponding to a complete stride.
        void SampleGameClips(ArtRig rig,Body body,Hero hero,int enemy,Action<string,float,Action<float,float,float>> sample)
        {
            if(hero!=null)
            {
                void Pose(float time,float dt,float speed=0,float cast=0,float skill=0,float dash=0)
                {
                    var v=Vector3.forward*speed;
                    if(rig.mage!=null)rig.mage.Play(rig.mageClips,time,dt,v,dash,cast,skill,0);
                    else if(rig.warrior!=null)rig.warrior.Play(rig.warriorClips,time,dt,v,dash,cast,skill,0);
                    else rig.archer.Play(rig.archerClips,time,dt,v,dash,cast,skill,0);
                }
                (float run,float walk,float height)=hero==Hero.Mage ? (6.375f,3.181f,Mage.Height) :
                    hero==Hero.Warrior ? (6.286f,3.137f,Warrior.Height) : (6.152f,3.070f,Archer.Height);
                body.stride=run*height/TripoMotion.ReferenceHeight;
                body.walkStride=walk*height/TripoMotion.ReferenceHeight;
                sample("idle",4.3f,(a,t,d)=>Pose(t,d));
                sample("attack",hero.interval,(a,t,d)=>Pose(t,d,cast:1-a));
                sample("skill",hero.duration,(a,t,d)=>Pose(t,d,skill:1-a));
                sample("dash",Trial.DashTime,(a,t,d)=>Pose(t,d,dash:1-a));
                for(int k=0;k<16;k++)Pose(k/60f,1/60f,2);
                sample("walk",body.walkStride/2,(a,t,d)=>Pose(t,d,2));
                for(int k=0;k<16;k++)Pose(k/60f,1/60f,Trial.Speed);
                sample("run",body.stride/Trial.Speed,(a,t,d)=>Pose(t,d,Trial.Speed));
            }
            else
            {
                float[] lengths={2.74f*Sentinel.Height/TripoMotion.ReferenceHeight,2.65f*4*.14f,6.8f,4.56f,
                    2.1f*.79f,1.9f*4*.128f,3.3f*1.72f,3.23f,2.52f*.85f,2.12f*360/104,3.38f*4*.113f};
                body.stride=lengths[enemy];
                var motion=rig.guardian;
                sample("idle",3.8f,(a,t,d)=>motion.Play(t,d,0,0,1,0,0));
                sample("warn",.8f,(a,t,d)=>motion.Play(t,d,0,a,1,0,0));
                sample("release",.32f,(a,t,d)=>motion.Play(t+.8f,d,0,0,a,0,0));
                sample("run",Mathf.Max(.53f,body.stride/3.7f),(a,t,d)=>motion.Play(t,d,1,0,1,0,d*Mathf.Min(body.stride/.53f,3.7f)));
            }
        }

        public static void Game()
        {
            var path=Environment.GetEnvironmentVariable("COURT_OUTPUT")??"Builds/StarfallSource";
            Directory.CreateDirectory(path);
            using var writer=new BinaryWriter(File.Create(Path.Combine(path,"game.bin")));
            new CourtExport{packed=writer}.GameAssets(path);
        }
        void GameAssets(string path)
        {
            QualitySettings.SetQualityLevel(1,true);
            var catalog=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Catalog").text);
            var t=new Trial(catalog,Dungeon.Generate(catalog,42),Hero.Mage);
            Body Entry(string name)
            {
                var b=new Body{key=name};
                data.library.Add(b);
                return b;
            }
            void Add(string name,Transform tr)
            {
                var b=Entry(name);
                foreach(var r in tr.GetComponentsInChildren<Renderer>().Where(Solid))
                    b.parts.Add(SurfaceFor(r));
                if(b.parts.Count==0) throw new Exception("Empty game model: "+name);
            }
            foreach(var hero in Hero.All)
                ExportBody(Art.Create(hero.model,null),Entry(hero.model),false,hero);
            for(int id=0;id<=10;id++)
                ExportBody(Expansion.Spawn(new Trial.Foe{model=id},null),Entry("foe"+id),false,null,id);
            ExportBody(Art.Create("ranged",null),Entry("warden"),false,null,0);

            // Bake a canonical unrotated room with every authored port open.
            // The browser rotates the whole chamber and seals unused openings.
            t.map.rooms=new[]{new Room()};
            int seed=0;
            foreach(var design in catalog.designs)
            {
                t.map.rooms[0].id=design.id;
                t.map.seed=seed++;
                t.floor.Clear();
                for(int y=0;y<13;y++)
                for(int x=0;x<13;x++) if(design.tiles[y][x]=='.')t.floor.Add(new Vector2Int(x-6,6-y));
                var room=Object.Instantiate(Resources.Load<Chamber>("Rooms/"+design.id));
                room.transform.position=Vector3.zero;
                room.Build(t,0);
                Add("room-"+design.id,room.transform);
            }
            var cap=Stage.Node("Capped doorway",null);
            var wall=new Ashlar(new System.Random(13));
            var stone=new Color(.485f,.31f,.175f);
            for(int i=-1;i<=1;i++)
            {
                Vector3 p=new Vector3(i*2,0,0);
                wall.Block(p+Vector3.up*.25f,1.995f,1.995f,.51f,.032f,stone*.72f);
                wall.Block(p+Vector3.up*.96f,1.975f,1.975f,.72f,.058f,stone);
                wall.Block(p+Vector3.up*1.16f,1.984f,1.984f,.216f,.052f,stone*1.25f);
            }
            wall.Attach(cap);
            Add("cap",cap);
            for(int i=0;i<Stage.Colors.Length;i++)
            {
                var gate=Stage.Node("Seal",null);
                Art.BuildGate(gate,Stage.Colors[i]);
                Add("gate"+i,gate);
            }
            var gallery=Stage.Node("Gallery",null);
            Art.BuildGallery(gallery);
            Add("gallery",gallery);
            foreach(string key in new[]{"Seal","Blessing","Healing","Portal"})
            {
                var model=Object.Instantiate(Resources.Load<GameObject>("Sunfall/Relics/"+key));
                Add(key,model.transform);
            }
            float[] sizes={1.5f,2.3f,1.9f,2.16f,2.57f,2.31f,1.68f,2.64f,2.13f,2.49f};
            for(int i=11;i<=20;i++)
                Add("object"+i,Expansion.Place(i,null,Vector3.up*(i==13 ? -.054f : i==14 ? -.235f : .025f),i<13 ? 155 : 180,sizes[i-11]));
            foreach(string key in new[]{"_BaseMap","_EmissionMap"})
                File.WriteAllBytes(Path.Combine(path,key+".png"),((Texture2D)Art.Palette.GetTexture(key)).EncodeToPNG());
            File.WriteAllText(Path.Combine(path,"game.json"),JsonUtility.ToJson(data));
            Debug.Log($"STARFALL GAME EXPORTED {data.library.Count} entries, {data.meshes.Count} meshes, {Offset} bytes");
        }
    }
}
#endif

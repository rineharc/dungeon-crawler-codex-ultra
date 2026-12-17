using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Starfall
{
    // Owned by one generated trial. Only the artwork of a struck guardian
    // pauses. Input, warnings, collision and race time continue normally.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class CombatFeedback
    {
        struct Hit
        {
            internal float start, hold;
            internal Vector3 away;
            internal Quaternion facing;
            internal bool critical, falling;
        }

        enum Shape { Spark, Frost, Leaf, Star }
        struct Mote
        {
            internal Vector3 origin, travel;
            internal float start, life, arc, angle, turn, length, width;
            internal Shape shape;
            internal Color color;
        }

        static Material defeat, impact;
        static readonly int Map=Shader.PropertyToID("_BaseMap");
        static readonly int Surface=Shader.PropertyToID("_SurfaceMap");
        static readonly int Light=Shader.PropertyToID("_HitLight");
        static readonly int Burn=Shader.PropertyToID("_Burn");
        static readonly int Body=Shader.PropertyToID("_Body");
        static readonly Color Gold=new(1,.59f,.09f);
        readonly Dictionary<Trial.Foe,Hit> hits=new();
        readonly MaterialPropertyBlock block=new();
        readonly Trial trial;
        readonly bool light;
        readonly Color tint;
        readonly Shape element;
        readonly Mesh mesh;
        readonly MeshRenderer field;
        readonly Mote[] motes;
        readonly Vector3[] centers;
        readonly Vector4[] axes;
        readonly Color[] colors;
        readonly int[] indices;
        float time, lastSpark, kickStart, kick;
        int next;
        internal Vector3 Shake { get; private set; }

        internal CombatFeedback(Transform root,Trial trial)
        {
            this.trial=trial;
            light=QualitySettings.GetQualityLevel()==0;
            (element,tint)=trial.hero==Hero.Mage ? (Shape.Frost,new Color(.05f,.78f,1)) :
                trial.hero==Hero.Archer ? (Shape.Leaf,new Color(.43f,1,.095f)) :
                (Shape.Spark,new Color(1,.245f,.025f));
            if (!defeat) defeat=new Material(Resources.Load<Shader>("Sunfall/Defeat")) {name="Defeat"};
            if (!impact) impact=new Material(Resources.Load<Shader>("Sunfall/Impact")) {name="Impact"};

            // One draw for every burst in flight, including large area attacks.
            int count=light ? 48 : 128;
            motes=new Mote[count];
            centers=new Vector3[4*count];
            axes=new Vector4[4*count];
            colors=new Color[4*count];
            indices=new int[6*count];
            var uv=new Vector2[4*count];
            for (int i=0;i<count;i++)
            {
                int v=4*i, k=6*i;
                uv[v]=new(-1,-1); uv[v+1]=new(-1,1); uv[v+2]=new(1,1); uv[v+3]=new(1,-1);
                indices[k]=indices[k+3]=v;
                indices[k+1]=v+1;
                indices[k+2]=indices[k+4]=v+2;
                indices[k+5]=v+3;
            }
            var obj=Stage.Node("Impact sparks",root).gameObject;
            mesh=new Mesh {name="Impact sparks"};
            mesh.MarkDynamic();
            mesh.vertices=centers;
            mesh.uv=uv;
            obj.AddComponent<OwnedMesh>().mesh=mesh;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            field=obj.AddComponent<MeshRenderer>();
            field.sharedMaterial=impact;
            field.shadowCastingMode=ShadowCastingMode.Off;
            field.receiveShadows=false;
            field.lightProbeUsage=LightProbeUsage.Off;
            field.reflectionProbeUsage=ReflectionProbeUsage.Off;
            field.enabled=false;
        }

        // The imported skinned bounds include generous room for lunges and
        // wings. Use standing heights for contact and the travelling burn line.
        static float Height(Trial.Foe foe) => foe.model switch {
            0 => foe.ranged ? 2.74f : Sentinel.Height,
            1 => 1.56f, 2 => 2.16f, 3 => 2.92f, 5 => .97f,
            6 => 2.56f, 7 => 2.55f, 8 => 2.52f, 10 => 3.38f, _ => 2.1f
        };

        internal void Impact(Trial.Foe foe,int amount,bool critical)
        {
            Vector3 dir=Stage.At(foe.pos-trial.player).normalized;
            if (dir==Vector3.zero) dir=Vector3.forward;
            hits[foe]=new Hit {start=time,hold=critical ? .065f : .045f,away=dir,critical=critical};
            float scale=foe.minion ? .54f : 1;
            float height=Height(foe)*scale;
            var center=Stage.At(foe.pos,foe.lift+.58f*height);
            float power=critical ? 1.32f : amount>1 ? 1.12f : 1;
            Burst(center-.25f*scale*dir,dir,element,tint,scale*power);
            if (foe.hp==0)
            {
                // Motes lift off the body as the luminous edge climbs it.
                int count=light || foe.minion ? 7 : 17;
                for (int i=0;i<count;i++)
                {
                    float u=i/(float)count, a=2.4f*i;
                    var radial=new Vector3(Cos(a),0,Sin(a));
                    var pos=Stage.At(foe.pos,height*(.12f+.65f*u))+scale*(.34f*radial+.49f*u*dir);
                    Emit(new Mote {origin=pos,travel=scale*(.46f*radial+Vector3.up*(.72f+.4f*Sin(a))),
                        start=time+(.14f+.28f*u)*(foe.minion ? .7f : 1),life=.36f+.085f*Cos(a),
                        length=.17f*scale,width=.79f,angle=a,turn=1.3f,shape=Shape.Star,color=i%2==0 ? Gold : tint});
                }
            }
            Kick(scale*(critical ? .065f : foe.hp==0 ? .046f : amount>1 ? .027f : .014f));
        }

        internal void Reflect(Vector2 pos)
        {
            Burst(Stage.At(pos,1.28f),Stage.At(trial.player-pos).normalized,Shape.Frost,
                new Color(.73f,.32f,1),.87f);
        }

        internal void Hurt()
        {
            Burst(Stage.At(trial.player,1),Vector3.zero,Shape.Spark,new Color(1,.057f,.018f),1.14f);
            Kick(.078f);
        }

        internal bool Hold(Trial.Foe foe) => foe.hp==0 ||
            hits.TryGetValue(foe,out var hit) && time-hit.start<hit.hold;

        internal bool Pose(Trial.Foe foe,Transform actor)
        {
            if (!hits.TryGetValue(foe,out var hit)) return false;
            float age=time-hit.start;
            bool dead=foe.hp==0;
            float duration=dead ? (foe.minion ? .44f : .62f) : .12f;
            var rig=actor.GetComponent<ArtRig>();
            if (age>=duration)
            {
                for (int i=0;i<rig.renderers.Length;i++)
                    rig.renderers[i].sharedMaterial=rig.restMaterials[i];
                hits.Remove(foe);
                return false;
            }
            float fall=0;
            if (dead)
            {
                if (!hit.falling)
                {
                    hit.falling=true;
                    hit.facing=actor.rotation;
                    hits[foe]=hit;
                    rig.flare.SetActive(false);
                    var compass=actor.Find("Compass");
                    if (compass) compass.gameObject.SetActive(false);
                    foreach (var part in rig.renderers) part.shadowCastingMode=ShadowCastingMode.Off;
                }
                fall=InverseLerp(hit.hold,duration,age);
                float rebound=1-Pow(1-fall,4), sink=SmoothStep(0,1,fall);
                float size=actor.localScale.x;
                var lift=.19f*Sin(PI*Clamp01(fall*1.65f))-.52f*sink;
                var pos=Stage.At(foe.pos)+size*(.34f*rebound*hit.away+lift*Vector3.up);
                var tilt=Quaternion.AngleAxis(12*rebound+41*sink,Vector3.Cross(Vector3.up,hit.away));
                actor.SetPositionAndRotation(pos,tilt*hit.facing);
            }
            float flash=1-SmoothStep(0,1,InverseLerp(hit.hold*.5f,.12f,age));
            Color color=hit.critical ? Color.Lerp(tint,Gold,.55f) : tint;
            color.a=flash*(hit.critical ? 1.4f : 1);
            var body=Matrix4x4.Scale(Vector3.one/Height(foe))*actor.worldToLocalMatrix;
            for (int i=0;i<rig.renderers.Length;i++)
            {
                var surface=rig.renderers[i];
                surface.GetPropertyBlock(block);
                if (surface.sharedMaterial!=defeat)
                {
                    block.SetTexture(Surface,rig.restMaterials[i].GetTexture(Map));
                    surface.sharedMaterial=defeat;
                }
                block.SetVector(Light,color);
                block.SetMatrix(Body,body);
                block.SetFloat(Burn,fall);
                surface.SetPropertyBlock(block);
            }
            return dead;
        }

        void Kick(float strength)
        {
            // A volley has one camera impulse, never seven added together.
            if (light || kick*(1-(time-kickStart)/.16f)>strength) return;
            kick=strength;
            kickStart=time;
        }

        void Emit(Mote spark)
        {
            motes[next]=spark;
            next=(next+1)%motes.Length;
            lastSpark=Max(lastSpark,spark.start+spark.life);
        }

        void Burst(Vector3 origin,Vector3 direction,Shape shape,Color color,float size)
        {
            Emit(new Mote {origin=origin,start=time,life=.15f,length=.78f*size,width=.74f,
                shape=Shape.Star,angle=.4f,turn=-.27f,color=color});
            bool frost=shape==Shape.Frost, leaf=shape==Shape.Leaf;
            int count=light ? 7 : 13;
            float phase=next*2.4f;
            for (int i=0;i<count;i++)
            {
                float a=phase+2*PI*i/count, r=.5f+.5f*Sin(phase+i*13.7f);
                var ray=new Vector3(Cos(a),.34f+.3f*r,Sin(a));
                var drift=leaf ? .87f*direction : frost ? Vector3.up*.37f : .26f*direction;
                Emit(new Mote {origin=origin+ray*(.23f*size),travel=(ray+drift)*((.74f+.78f*r)*size),
                    arc=(leaf ? .39f : frost ? .085f : .25f)*size,start=time,life=(leaf ? .43f : .29f)+.15f*r,
                    angle=a,turn=leaf ? 4.2f*Cos(i) : frost ? .73f : -.25f,length=(.21f+.19f*r)*size,
                    width=leaf ? .48f : frost ? .39f : .21f,shape=shape,
                    color=Color.Lerp(color,Color.white,r*r*.46f)});
            }
        }

        internal void Update(float dt)
        {
            time+=dt;
            float t=time-kickStart;
            float fade=Clamp01(1-t/.16f);
            Shake=kick*fade*fade*new Vector3(.8f*Cos(93*t),0,.6f*Sin(124*t));
            if (time>=lastSpark) { field.enabled=false; return; }
            int count=0;
            for (int i=0;i<motes.Length;i++)
            {
                ref var m=ref motes[i];
                if (time<m.start || time>=m.start+m.life) continue;
                float u=(time-m.start)/m.life;
                float angle=m.angle+m.turn*u;
                float radius=m.length*(1-.65f*u);
                var axis=new Vector4(Cos(angle)*radius,Sin(angle)*radius,m.width,(int)m.shape);
                var center=m.origin+m.travel*(u*(2-u))+Vector3.up*(4*m.arc*u*(1-u));
                var color=m.color;
                color.a=1-SmoothStep(0,1,u);
                for (int j=count*4;j<count*4+4;j++)
                {
                    centers[j]=center;
                    axes[j]=axis;
                    colors[j]=color;
                }
                count++;
            }
            field.enabled=count>0;
            if (count==0) return;
            mesh.vertices=centers;
            mesh.colors=colors;
            mesh.SetUVs(1,axes);
            mesh.SetTriangles(indices,0,count*6,0);
        }
    }
}

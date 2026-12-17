using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Hazard = Starfall.Trial.Hazard;

namespace Starfall
{
    // The warning and the active effect share the simulation's footprint.
    // Each mark is one transparent draw, including its airborne geometry.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class AbilityArt
    {
        static readonly int Pulse=Shader.PropertyToID("_Pulse");
        static readonly int Footprint=Shader.PropertyToID("_Footprint");
        static readonly int Accent=Shader.PropertyToID("_Accent");
        static readonly Vector4[] Colors={
            default, new(1.31f,.51f,.055f,0), new(.79f,.19f,1.42f,0),
            new(1.10f,.65f,.29f,0), new(.51f,1.05f,.033f,0), new(1.22f,.68f,.05f,0),
            new(1.26f,.85f,.39f,0), new(.24f,.93f,.13f,0), new(.04f,.86f,1.24f,0),
            new(.81f,.18f,1.48f,0), new(1.47f,.62f,.067f,0)
        };
        static Material material;
        readonly Trial trial;
        readonly Mark[] pool;
        int visible;
        Hazard clock;
        float burst=-1;

        internal AbilityArt(Transform root,Trial trial)
        {
            this.trial=trial;
            if (!material) material=new Material(Resources.Load<Shader>("Sunfall/Ability")) { name="Guardian magic" };
            // A caster owns at most one live attack, except for twin eggs.
            // Reserve one additional mark for the clock's departing flash.
            int capacity=1;
            foreach (var foe in trial.foes)
                if (foe.model!=0 && !foe.minion) capacity+=foe.model==5 ? 2 : 1;
            pool=new Mark[Max(12,capacity)];
            for (int i=0;i<pool.Length;i++) pool[i]=new Mark(root);
        }

        internal void Update(float foePhase)
        {
            int count=0;
            foreach (var h in trial.hazards)
            {
                if (h.owner.model==10) { clock=h; burst=-1; }
                pool[count++].Pose(trial,h,foePhase,0);
            }
            if (clock!=null && !trial.hazards.Contains(clock))
            {
                // A cancelled cast must not look like the final solar hit.
                if (clock.age<clock.duration) clock=null;
                else
                {
                    if (burst<0) burst=foePhase;
                    float f=(foePhase-burst)/.34f;
                    if (f>=1) clock=null;
                    else pool[count++].Pose(trial,clock,foePhase,Max(.001f,f));
                }
            }
            for (int i=count;i<visible;i++) pool[i].Hide();
            visible=count;
        }

        sealed class Mark
        {
            const int Sides=96, Quads=144;
            readonly Vector3[] points=new Vector3[Quads*4];
            readonly Vector4[] light=new Vector4[Quads*4];
            readonly int[] triangles=new int[Quads*6];
            readonly float[] edge=new float[Sides];
            readonly MaterialPropertyBlock state=new();
            readonly Mesh mesh;
            readonly MeshRenderer surface;
            readonly Transform root;
            Hazard source;
            int used;

            internal Mark(Transform parent)
            {
                root=Stage.Node("Guardian ability",parent);
                mesh=new Mesh { name=root.name };
                mesh.MarkDynamic();
                for (int i=0;i<Quads;i++)
                {
                    int n=i*6, v=i*4;
                    triangles[n]=triangles[n+3]=v;
                    triangles[n+1]=v+1;
                    triangles[n+2]=triangles[n+4]=v+2;
                    triangles[n+5]=v+3;
                }
                root.gameObject.AddComponent<OwnedMesh>().mesh=mesh;
                root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                surface=root.gameObject.AddComponent<MeshRenderer>();
                surface.sharedMaterial=material;
                surface.shadowCastingMode=ShadowCastingMode.Off;
                surface.receiveShadows=false;
                surface.lightProbeUsage=LightProbeUsage.Off;
                surface.reflectionProbeUsage=ReflectionProbeUsage.Off;
                Hide();
            }

            internal void Hide()
            {
                source=null;
                root.gameObject.SetActive(false);
            }

            static Vector3 Ray(float angle) => new Vector3(Sin(angle),0,Cos(angle));
            static Vector4 Ink(float opacity,float white=0,float power=1) => new Vector4(white,power,opacity,1);

            // Pairs of vertices run from the foot of a facet to its tip.
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector4 bottom=default,Vector4 top=default)
            {
                int n=4*used++;
                points[n]=a; points[n+1]=b; points[n+2]=c; points[n+3]=d;
                light[n]=light[n+1]=bottom;
                light[n+2]=light[n+3]=top;
            }

            void Glint(Vector3 center,float size,float fade)
            {
                var side=root.InverseTransformDirection(Vector3.right)*size*.48f;
                var up=Vector3.up*size;
                Quad(center-up,center+side,center+up,center-side,Ink(fade*.64f),Ink(fade,.82f,1.35f));
            }

            // Disks lock to a point. Cache a visibility fan once instead of
            // repeating line-of-sight checks every frame during a long pool.
            void Clip(Trial trial,Hazard h,int id)
            {
                float extent=h.radius+.20f+(id==3 ? h.width : 0);
                for (int i=0;i<Sides;i++)
                {
                    var dir=Ray(i*(2*PI/Sides));
                    Vector2 v=new Vector2(dir.x,dir.z);
                    float lo=0, hi=extent;
                    if (id!=5)
                        for (int j=0;j<7;j++)
                        {
                            float d=j==0 ? hi : (hi+lo)*.5f;
                            var p=h.pos+v*d;
                            if (!trial.Visible(h.pos,p) ||
                                (h.origin!=h.pos && !trial.Visible(h.origin,p))) hi=d;
                            else { lo=d; if (j==0) break; }
                        }
                    edge[i]=hi;
                }
            }

            void Disk()
            {
                var a=Vector3.forward*edge[0];
                for (int i=0;i<Sides;i+=2)
                {
                    var b=Ray((i+1)*(2*PI/Sides))*edge[i+1];
                    var c=Ray((i+2)*(2*PI/Sides))*edge[(i+2)%Sides];
                    Quad(Vector3.zero,a,b,c);
                    a=c;
                }
            }

            // The wave sweeps a rectangle from half a crest behind the
            // caster to half a crest past its endpoint. Clip the broad sides
            // too, so a column sheltering a player casts a visible shadow.
            const int Strips=32;
            void WaveCover(Trial trial,Hazard h)
            {
                var right=new Vector2(h.dir.y,-h.dir.x);
                for (int i=0;i<=Strips;i++)
                {
                    var offset=right*((2f*i/Strips-1)*(h.width+.2f));
                    float lo=-h.radius, hi=h.length+h.radius+.2f;
                    for (int j=0;j<8;j++)
                    {
                        float z=j==0 ? hi : (lo+hi)*.5f;
                        if (!trial.Visible(h.origin,h.origin+offset+h.dir*z)) hi=z;
                        else { lo=z; if (j==0) break; }
                    }
                    edge[i]=hi;
                }
            }

            void WaveFloor(Hazard h,float reach,float front)
            {
                float x=h.width+.2f;
                Vector3 End(int i) => new Vector3((2f*i/Strips-1)*x,0,
                    Clamp(edge[i]-front+h.radius,-.2f,reach+.2f));
                var a=End(0);
                for (int i=1;i<=Strips;i++)
                {
                    var b=End(i);
                    Quad(new Vector3(a.x,0,-.2f),a,b,new Vector3(b.x,0,-.2f));
                    a=b;
                }
            }

            internal void Pose(Trial trial,Hazard h,float time,float flash)
            {
                int id=h.owner.model;
                bool lane=id==1 || id==8 || id==9;
                if (source!=h)
                {
                    if (!lane) Clip(trial,h,id);
                    if (id==8) WaveCover(trial,h);
                    source=h;
                    root.gameObject.SetActive(true);
                }
                used=0;
                float radius=h.radius, width=h.width, reach=h.length;
                bool active=h.age>=0;
                float warn=Clamp01(1+h.age/Max(.001f,h.delay));
                float age=Clamp01(h.age/Max(.001f,h.duration));
                Vector2 center=lane ? h.origin : h.pos;
                float front=Vector2.Dot(h.pos-h.origin,h.dir);
                if (id==8)
                {
                    center=h.pos-h.dir*radius;
                    reach=2*radius+(active ? 0 : h.length);
                    WaveFloor(h,reach,front);
                }
                else if (lane)
                {
                    // Only the lion's current body and the moving wall of
                    // water can hit. Do not paint their spent trail red.
                    if (active && id==1) { center=h.pos; reach=0; }
                    float x=width+.2f;
                    Quad(new Vector3(-x,0,-x),new Vector3(-x,0,reach+x),
                         new Vector3(x,0,reach+x),new Vector3(x,0,-x));
                }
                else Disk();
                var facing=lane && h.dir!=Vector2.zero ? Quaternion.LookRotation(Stage.At(h.dir)) : Quaternion.identity;
                root.SetPositionAndRotation(Stage.At(center,.078f),facing);
                if (active)
                {
                    switch (id)
                    {
                        case 1: Claws(age); break;
                        case 2: Crescent(radius,age); break;
                        case 3: Shock(radius*age,time); break;
                        case 4: Sparks(radius,time,18,.58f); break;
                        case 5: Sparks(radius,time,8,.91f); break;
                        case 6: Descent(radius,age); break;
                        case 7: Brambles(radius,age); break;
                        case 8: Tide(width,radius,front,time); break;
                        case 9: Prism(reach,time); break;
                        case 10: Sun(radius,time,age,flash); break;
                    }
                }
                else if (id==6) Descent(radius,warn-1);
                else if (id==9) Sweep(warn);
                else if (!lane) Sparks(radius,time,8,.17f+.48f*warn);

                var color=Colors[id];
                color.w=flash;
                state.SetVector(Accent,color);
                state.SetVector(Pulse,new Vector4(id,time,warn,age));
                state.SetVector(Footprint,new Vector4(radius,width,reach,active ? 1 : 0));
                surface.SetPropertyBlock(state);
                mesh.SetVertices(points);
                mesh.SetUVs(0,light);
                mesh.SetTriangles(triangles,0,used*6,0);
            }

            void Claws(float age)
            {
                for (int s=-1;s<=1;s+=2)
                for (int j=0;j<3;j++)
                {
                    var p=new Vector3(s*(.53f+j*.14f),.12f+.12f*j,0);
                    var q=p+new Vector3(.21f*s,.46f*Sin(PI*age),-1.25f-.27f*j);
                    Quad(p-Vector3.right*.06f,p+Vector3.right*.06f,q,q,Ink(.94f,.76f),Ink(0));
                }
            }

            void Crescent(float radius,float age)
            {
                for (int j=0;j<3;j++)
                for (int k=0;k<16;k++)
                {
                    float a=j*(2*PI/3)+age*3.6f+k*.106f;
                    var p=Ray(a)*radius*.88f+Vector3.up*(.23f+.037f*k);
                    var q=Ray(a+.106f)*radius*.88f+Vector3.up*(.23f+.037f*(k+1));
                    float w=.21f*Sin(PI*k/16);
                    Quad(p,q,q-Vector3.up*(.21f*Sin(PI*(k+1)/16)),p-Vector3.up*w,
                        Ink(k/16f,.91f),Ink(.42f));
                }
            }

            void Sparks(float radius,float time,int count,float height)
            {
                for (int i=0;i<count;i++)
                {
                    float f=Repeat(time*1.76f+i*.619f,1);
                    float r=radius*(.52f+.40f*Repeat(i*.38f,1));
                    if (edge[i*Sides/count]<r) continue;
                    var p=Ray(i*(2*PI/count))*r+Vector3.up*(height*f);
                    Glint(p,.07f+.068f*Sin(f*PI),Sin(f*PI));
                }
            }

            void Shock(float radius,float time)
            {
                for (int i=0;i<48;i++)
                {
                    if (edge[i*2]<radius) continue;
                    var p=Ray(i*(2*PI/48))*radius;
                    var q=Ray((i+1)*(2*PI/48))*radius;
                    float h=.22f+.21f*Repeat(i*.62f,1);
                    var apex=(p+q)*.5f+Vector3.up*h;
                    Quad(p,q,apex,apex,Ink(.89f,.73f),Ink(.33f,0,.34f));
                    if (i%3==0) Glint(apex+Vector3.up*(.21f+.16f*Sin(i+time*16)),.094f,.86f);
                }
            }

            void Descent(float radius,float age)
            {
                float drop=age<0 ? -age*2.6f : 0;
                for (int i=0;i<12;i++)
                {
                    float a=i*(2*PI/12);
                    var ray=Ray(a);
                    float r=radius*(age<0 ? .81f : .81f+.15f*age);
                    if (edge[i*8]<r) continue;
                    var p=ray*r+Vector3.up*drop;
                    var wing=Ray(a+PI*.5f)*.135f;
                    var tip=p+Vector3.up*(i%2==0 ? 1.52f : .95f)+ray*.24f;
                    Quad(p,p+wing,tip,tip,Ink(.84f*(1-Abs(age)),.85f),Ink(0));
                    Glint(p,.1f,.96f*(1-Abs(age)));
                }
            }

            void Brambles(float radius,float age)
            {
                for (int i=0;i<16;i++)
                {
                    float a=i*PI/8;
                    var r=Ray(a);
                    var side=Ray(a+PI*.5f);
                    var p=r*radius*.83f;
                    if (edge[i*6]<p.magnitude) continue;
                    float h=SmoothStep(0,1,age*5)*(1-SmoothStep(.74f,1,age))*(.66f+.56f*Repeat(i*.61f,1));
                    var joint=p+Vector3.up*h*.54f+side*.14f;
                    var tip=p+Vector3.up*h-r*.35f;
                    Quad(p-side*.13f,p+side*.13f,joint+side*.076f,joint-side*.076f,Ink(.91f,0,.14f),Ink(.87f));
                    Quad(joint-side*.076f,joint+side*.076f,tip,tip,Ink(.87f),Ink(.96f,.64f));
                    var thorn=joint+side*.21f+Vector3.up*.11f;
                    Quad(joint-Vector3.up*.12f,joint,thorn,thorn,Ink(.84f,0,.46f),Ink(.85f,.36f));
                }
            }

            void Tide(float width,float radius,float front,float time)
            {
                Vector3 Crest(float x) => new Vector3(x,.56f+.15f*Sin(4*x+7*time)+.09f*Cos(6*x-9*time),
                    1.21f*radius+.11f*Sin(5*x+4*time));
                var a=Crest(-width);
                for (int i=0;i<32;i++)
                {
                    var b=Crest(width*((i+1)/16f-1));
                    if (edge[i]<front) { a=b; continue; }
                    Quad(Vector3.right*a.x,Vector3.right*b.x,b,a,Ink(.57f,0,.25f),Ink(.91f,.10f));
                    var lip=new Vector3(0,-.076f,.117f);
                    Quad(a,b,b+lip,a+lip,Ink(.92f,.87f),Ink(.64f,.61f));
                    if (i%3==0) Glint(a+Vector3.up*(.16f+.15f*Sin(i+time*10)),.086f,.9f);
                    a=b;
                }
            }

            void Sweep(float warn)
            {
                // Counterclockwise in simulation XY is negative yaw in XZ.
                // Gold arrowheads preview the coming 120 degree rotation.
                const float radius=1.78f;
                for (int i=0;i<3;i++)
                {
                    float start=-.27f-i*.61f;
                    var tint=Ink(.56f+.39f*Clamp01(warn*3-i),.59f);
                    for (int j=0;j<5;j++)
                    {
                        var a=Ray(start-.066f*j);
                        var b=Ray(start-.066f*(j+1));
                        Quad(a*(radius-.045f),a*(radius+.045f),b*(radius+.045f),b*(radius-.045f),tint,tint);
                    }
                    var ray=Ray(start-.33f);
                    var tip=Ray(start-.52f)*radius;
                    Quad(ray*(radius-.17f),ray*(radius+.17f),tip,tip,tint,Ink(1,.95f));
                }
            }

            void Prism(float reach,float time)
            {
                // A low beam and a separate faceted shell leave the eye visible.
                var p=Vector3.up*.32f;
                var q=p+Vector3.forward*reach;
                var side=Vector3.right*.115f;
                Quad(p-side,p+side,q+side,q-side,Ink(.89f,.62f),Ink(.95f,.92f));
                Quad(p-Vector3.up*.1f,p+Vector3.up*.1f,q+Vector3.up*.1f,q-Vector3.up*.1f,
                    Ink(.84f,.42f),Ink(.88f,.88f));
                for (int i=0;i<8;i++)
                {
                    float a=i*PI*.25f+time*.57f;
                    var u=Ray(a)*1.22f+Vector3.up*1.26f;
                    var v=Ray(a+.724f)*1.22f+Vector3.up*1.26f;
                    var top=Ray(a+.362f)*.92f+Vector3.up*2.27f;
                    var foot=Ray(a+.362f)*.92f+Vector3.up*.18f;
                    Quad(foot,foot,v,u,Ink(.37f),Ink(.11f));
                    Quad(u,v,top,top,Ink(.15f),Ink(.34f,.43f));
                    Quad(u,v,v+Vector3.up*.035f,u+Vector3.up*.035f,Ink(.72f,.34f),Ink(.78f,.55f));
                }
                Glint(q,.21f,1);
            }

            void Sun(float radius,float time,float age,float flash)
            {
                for (int i=0;i<12;i++)
                {
                    float a=i*(PI/6);
                    float r=radius*.89f;
                    if (edge[i*8]<r) continue;
                    var point=Ray(a)*r;
                    if (flash>0)
                    {
                        var s=Ray(a+PI*.5f)*.20f;
                        var tip=point+Vector3.up*(.78f+flash*1.37f);
                        Quad(point-s,point+s,tip,tip,Ink(1-flash,.76f),Ink(0));
                    }
                    else
                    {
                        float rise=.2f+.18f*Sin(5*time+a)+age*.37f;
                        Glint(point+Vector3.up*rise,i%3==0 ? .22f : .15f,.89f);
                    }
                }
            }
        }
    }
}

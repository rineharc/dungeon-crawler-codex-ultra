using System;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace Starfall
{
    // The source models share a floor pivot, +Z forward and a unit longest axis.
    // Instances share their geometry, textures and material even across rooms.
    internal static class Expansion
    {
        static readonly GameObject[] Models=new GameObject[45];
        static readonly Material[] Surfaces=new Material[45];
        static readonly float[] Sizes={0,2.65f,2.16f,2.92f,2.1f,1.9f,3.3f,2.55f,2.52f,2.12f,3.38f};
        internal static readonly string[] Names={
            "", "Sunfang Lion","Eclipse Assassin","Marble Colossus","Celestial Serpent",
            "Gilded Scarab","Fallen Valkyrie","Verdant Dryad","Tidecaller","Prism Guardian","Chronos"
        };

        internal static Transform Place(int id, Transform parent, Vector3 localPosition, float yaw, float size)
        {
            if (!Models[id] || !Surfaces[id])
            {
                string path="Sunfall/Expansion/"+id.ToString("D2")+"/";
                Models[id]=Resources.Load<GameObject>(path+"Model");
                Surfaces[id]=Resources.Load<Material>(path+"Surface");
                if (!Models[id] || !Surfaces[id]) throw new InvalidOperationException("Missing asset "+path);
            }
            var body=Object.Instantiate(Models[id],parent,false).transform;
            var renderer=body.GetComponentInChildren<Renderer>();
            body.name=renderer.name;
            body.localPosition=localPosition;
            body.localRotation=Quaternion.Euler(0,yaw,0);
            body.localScale=Vector3.one*size;
            renderer.sharedMaterial=Surfaces[id];
            if (renderer is SkinnedMeshRenderer skin)
            {
                // Procedural lunges and moving wings extend beyond the rest mesh.
                skin.localBounds=new Bounds(Vector3.zero,Vector3.one*2.8f);
                skin.quality=SkinQuality.Bone4;
                if (body.TryGetComponent<Animator>(out var animator)) animator.enabled=false;
                var fill=new MaterialPropertyBlock();
                fill.SetVector("_BaseColor",new Vector4(1.67f,1.55f,1.48f,1));
                skin.SetPropertyBlock(fill);
            }
            return body;
        }

        internal static Transform Spawn(Trial.Foe foe,Transform parent)
        {
            int id=foe.model;
            string kind=foe.ranged ? "ranged" : "melee";
            if (id==0) return Art.Create(kind,parent);
            var actor=Stage.Node(Names[id],parent);
            var rig=actor.gameObject.AddComponent<ArtRig>();
            rig.kind=kind;
            var body=Place(id,actor,Vector3.zero,0,Sizes[id]);
            switch (id)
            {
                case 1: case 4: case 5:
                    var beast=new BeastMotion(id,body);
                    rig.BindGuardian(beast,beast.Anchor,Vector3.zero,.82f);
                    break;
                case 2: case 3: case 7:
                    var clips=new CourtMotion(id,body);
                    rig.BindGuardian(clips,clips.Anchor,Vector3.zero,.84f);
                    break;
                default:
                    var celestial=new CelestialMotion(id,body);
                    rig.BindGuardian(celestial,celestial.Anchor,Vector3.zero,1);
                    break;
            }
            return actor;
        }
    }

    // Sample the original 67-joint tracks directly so root motion and Unity's
    // autonomous playback can never move a foe or run during a pause.
    internal sealed class CourtMotion : IGuardianMotion
    {
        readonly Transform model, hips;
        readonly Transform[] bones;
        readonly Quaternion[] previous;
        readonly AnimationClip idle, move, attack;
        readonly float start, contact, finish, loopDistance, speed;
        internal Transform Anchor { get; }
        float stride;

        internal CourtMotion(int id,Transform root)
        {
            model=root;
            var animation=root.GetComponent<Animation>();
            animation.playAutomatically=false;
            animation.Stop();
            animation.enabled=false;
            idle=animation.GetClip("Armature|idle");
            move=animation.GetClip(id==2 ? "Armature|run" : "Armature|walk");
            attack=animation.GetClip("Armature|"+(id==2 ? "slash" : id==3 ? "box_01" : "cast_a_spell"));
            bones=root.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            previous=new Quaternion[bones.Length];
            hips=Array.Find(bones,b=>b.name=="Hips");
            Anchor=Array.Find(bones,b=>b.name==(id==3 ? "Left_Hand" : "Right_Hand"));
            if (!idle || !move || !attack || !hips || !Anchor)
                throw new InvalidOperationException("Missing guardian clips or joints "+id);
            // Select a single gesture from each long action. The middle frame
            // is the hand's measured point of contact in the 30 fps source.
            // The in-place tracks contain two gait cycles per loop. Restore
            // the ground distance measured at the toes at each model's scale.
            (start,contact,finish,loopDistance,speed)=id switch {
                2 => (32f,60f,76f,6.8f,4.45f),
                3 => (2f,18f,36f,4.56f,2.45f),
                _ => (43f,80f,117f,3.23f,1.8f)
            };
        }

        void Pose(AnimationClip clip,float seconds,float weight)
        {
            if (weight<=0) return;
            Vector3 before=hips.localPosition;
            if (weight<1)
                for(int i=0;i<bones.Length;i++) previous[i]=bones[i].localRotation;
            clip.SampleAnimation(model.gameObject,seconds);
            if (weight>=1) return;
            hips.localPosition=Vector3.Lerp(before,hips.localPosition,weight);
            for(int i=0;i<bones.Length;i++)
                bones[i].localRotation=Quaternion.Slerp(previous[i],bones[i].localRotation,weight);
        }

        public void Play(float time,float dt,float run,float cast,float recovery,float hurt,float distance=-1)
        {
            stride=Repeat(stride+(distance<0 ? dt*run*speed : distance)/loopDistance,1);
            if (run<1) Pose(idle,PingPong(time,idle.length),1);
            Pose(move,stride*move.length,run);
            float frame=cast>0 ? Lerp(start,contact,cast) : Lerp(contact,finish,recovery);
            Pose(attack,frame/attack.frameRate,cast>0 ? SmoothStep(0,1,cast/.36f) : 1-SmoothStep(0,1,recovery));
            model.localRotation=Quaternion.Euler(-7*hurt,0,3*hurt);
        }
    }
}

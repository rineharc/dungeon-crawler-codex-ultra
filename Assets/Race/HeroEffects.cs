using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    // One set of reusable shapes for the current hero. They take their time
    // from the trial so a pause also freezes the ward, sweep and shockwave.
    sealed class HeroEffects
    {
        readonly Trial trial;
        readonly Transform skill, cleave, circle;
        Transform stroke;
        const string Sun="FFD78B", White="FFF7DD", Frost="69EFFF", Leaf="C8EF76";

        public HeroEffects(Transform root, Trial trial)
        {
            this.trial=trial;
            if (trial.hero==Hero.Warrior)
            {
                cleave=Slash(root,Hero.SweepDegrees);
                circle=Slash(root,360);
                skill=Ward(root);
            }
            else if (trial.hero==Hero.Mage) skill=Nova(root);
            else skill=Volley(root);
        }

        public void Begin(string cue, Vector2 position)
        {
            if (cue==trial.hero.skillCue)
                skill.SetPositionAndRotation(Stage.At(position,.15f),Quaternion.LookRotation(Stage.At(trial.facing)));
            if (cue=="cleave")
            {
                // Choosing Prism during the swing only affects the next attack.
                stroke=trial.pierce ? circle : cleave;
                stroke.SetPositionAndRotation(Stage.At(position),Quaternion.LookRotation(Stage.At(trial.facing)));
            }
        }

        public void Update(float phase)
        {
            float elapsed=1-trial.power/trial.hero.duration;
            skill.gameObject.SetActive(trial.power>0);
            if (trial.hero==Hero.Warrior)
            {
                float swing=1-trial.cast/trial.hero.interval;
                bool visible=stroke && swing<.58f;
                cleave.gameObject.SetActive(stroke==cleave && visible);
                circle.gameObject.SetActive(stroke==circle && visible);
                if (visible)
                {
                    float size=Hero.SweepRadius*(.61f+.39f*Sin(swing*2.7f));
                    stroke.localScale=new Vector3(size,1,size);
                }
                if (trial.power<=0) return;
                skill.position=Stage.At(trial.player,.18f);
                skill.localRotation=Quaternion.Euler(0,phase*78,0);
                skill.localScale=Vector3.one*(.98f+.045f*Sin(phase*10))*SmoothStep(0,1,trial.power*6);
            }
            else if (trial.power>0)
            {
                float radius=trial.hero==Hero.Mage ? Hero.NovaRadius : 2.45f;
                float size=radius*(1-.92f*Pow(1-elapsed,3));
                skill.localScale=new Vector3(size,1,size);
                if (trial.hero==Hero.Mage) skill.rotation=Quaternion.Euler(0,elapsed*31,0);
            }
        }

        static Vector3 Ray(float degrees) => Quaternion.Euler(0,degrees,0)*Vector3.forward;

        static Transform Slash(Transform root, float angle)
        {
            var obj=Stage.Node("Cleave",root);
            var m=new Stonework();
            Vector3 Point(float t) => Ray((t-.5f)*angle)+Vector3.up*(.43f+t*.59f);
            for (int i=0;i<48;i++)
            {
                float a=i/48f, b=(i+1)/48f;
                Vector3 p=Point(a),q=Point(b);
                m.Inlay(p,q,.054f*Sin(PI*a),.054f*Sin(PI*b),White,1);
                m.Inlay(p*.95f,q*.95f,.074f*Sin(PI*a),.074f*Sin(PI*b),"FF984E",.8f);
            }
            m.Attach(obj,false);
            return obj;
        }

        static Transform Ward(Transform root)
        {
            var obj=Stage.Node("Aegis",root);
            var m=new Stonework();
            m.Ring(Vector3.zero,1.26f,.047f,Sun,48,.88f);
            m.Ring(Vector3.up*.06f,1.13f,.025f,White,48,.7f);
            for (int i=0;i<12;i++)
            {
                Vector3 dir=Ray(i*30);
                m.Inlay(dir*1.23f,dir*.96f,.13f,0,Sun,.9f);
                // A broken crown of rising amber facets leaves the figure readable.
                Vector3 low=dir*1.18f+Vector3.up*.24f;
                Vector3 high=dir*1.22f+Vector3.up*(i%3==0 ? 1.57f : .96f);
                m.Inlay(low,high,.018f,.077f,Sun,.8f);
                m.Inlay(high,low,.077f,.018f,Sun,.8f);
                Stage.Gem(obj,Sun,high,new Vector3(.154f,.38f,.154f),1);
            }
            m.Attach(obj,false);
            return obj;
        }

        static Transform Nova(Transform root)
        {
            var obj=Stage.Node("Nova",root);
            var m=new Stonework();
            m.Ring(Vector3.zero,1,.016f,Frost,80,1);
            m.Ring(Vector3.up*.07f,.94f,.009f,White,80,.75f);
            for (int i=0;i<32;i++)
            {
                var d=Ray(i*11.25f);
                float size=i%4==0 ? .29f : i%2==0 ? .15f : .07f;
                var p=d*.966f+Vector3.up*.04f;
                m.Inlay(p-d*size,p,0,.038f,Frost,.86f);
                m.Inlay(p,p+d*.067f,.038f,0,White,1);
            }
            m.Attach(obj,false);
            return obj;
        }

        static Transform Volley(Transform root)
        {
            var obj=Stage.Node("Volley",root);
            var m=new Stonework();
            for (int i=-3;i<=3;i++)
            {
                var d=Ray(10*i);
                m.Inlay(d*.43f,d*.91f,.008f,.038f,Leaf,.8f);
                m.Inlay(d*.91f,d,.038f,0,White,1);
            }
            m.Attach(obj,false);
            return obj;
        }

        public static Transform Arrow(Transform root)
        {
            var obj=Stage.Node("Quickshot",root);
            var m=new Stonework();
            Vector3 v=Vector3.forward;
            m.Inlay(-v*.92f,v*.34f,.018f,.072f,Leaf,.9f);
            m.Inlay(v*.17f,v*.62f,.26f,0,White,1);
            for (int i=-1;i<=1;i+=2)
                m.Inlay(-v*.82f+Vector3.right*(i*.14f),-v*.44f,.076f,.04f,Sun,.96f);
            m.Attach(obj,false);
            return obj;
        }
    }
}

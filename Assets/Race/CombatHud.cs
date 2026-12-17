using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        // The ring buffer also bounds a piercing Volley across a whole brood.
        struct Number
        {
            public string text, ink;
            public float start, side, height;
            public Vector2 pos;
            public bool critical;
        }

        readonly Number[] numbers=new Number[24];
        int nextNumber;
        static readonly string[] Skills={
            "Strike","Pounce","Ambush","Shockwave","Venom","Hatch",
            "Skyfall","Roots","Tidal wave","Prism beam","Time rift"
        };
        void ClearNumbers()
        {
            System.Array.Clear(numbers,0,numbers.Length);
            nextNumber=0;
        }

        void DamageNumber(Trial.Foe foe,int amount,bool critical)
        {
            Popup(foe.pos,critical ? "CRIT  "+amount : amount.ToString(),
                critical ? "FFE58E" : Paper,critical,false,foe.lift+(foe.minion ? .8f : 1.93f));
        }

        void Popup(Vector2 p,string text,string ink,bool critical,bool center,float height=2.65f)
        {
            numbers[nextNumber]=new Number {
                pos=p, text=text, ink=ink, start=stage.Clock, critical=critical, height=height,
                side=center ? 0 : (nextNumber%2==0 ? 1 : -1)
            };
            nextNumber=(nextNumber+1)%numbers.Length;
        }

        void CombatNumbers()
        {
            Color original=GUI.color;
            foreach (var number in numbers)
            {
                if (number.text==null) continue;
                float age=(stage.Clock-number.start)/(number.critical ? .84f : .63f);
                if (age>=1 || age<0) continue;
                var p=Project(number.pos,number.height);
                p.x+=number.side*(29+32*age);
                p.y-=58*age+12*Sin(age*PI);
                int size=RoundToInt((number.critical ? 26 : 22)+6*Sin(PI*Min(1,age*3)));
                GUI.color=new Color(1,1,1,1-SmoothStep(0,1,(age-.62f)/.38f));
                // A dark keyline keeps light text readable against pale stone.
                Write(number.text,p.x-65,p.y-21,128,42,size,"26171D");
                Write(number.text,p.x-63,p.y-21,128,42,size,"26171D");
                Write(number.text,p.x-65,p.y-18,128,42,size,"26171D");
                Write(number.text,p.x-63,p.y-18,128,42,size,"26171D");
                Write(number.text,p.x-64,p.y-20,128,42,size,number.ink);
            }
            GUI.color=original;
        }

        void GuardianBar(Trial.Foe e,Vector2 p)
        {
            float width=e.minion ? 30 : e.model==10 ? 88 : 58;
            float x=p.x-width/2;
            int hp=Max(e.hp,e.maxHp);
            string color=e.shield ? "E7B0FF" : e.hurt>.06f ? "FFF0BD" : "F67355";
            Box(new Rect(x-2,p.y-4,width+4,9),Night,.96f,2);
            Box(new Rect(x,p.y-2,width,5),"58353B");
            Box(new Rect(x,p.y-2,width*e.hp/hp,5),color);
            for (int n=1;n<hp;n++) Box(new Rect(x+n*width/hp,p.y-2,1,5),Night,.77f);
            if (e.wind<=0 && !e.shield) return;
            string label=e.shield ? "Reflect" : e.minion || e.summoned ? "Bite" :
                e.model==0 && e.ranged ? "Bolt" : Skills[e.model];
            float span=Max(76,label.Length*8+25);
            float left=p.x-span*.5f;
            Box(new Rect(left,p.y-32,span,26),Night,.94f,3);
            Diamond(left+11,p.y-20,8,e.shield ? "D693FF" : "FF815C");
            Write(label,left+16,p.y-32,span-18,24,14,e.shield ? "EAC8FF" : "FFDD9B");
            if (e.wind>0)
                Box(new Rect(left+2,p.y-9,(span-4)*Clamp01(1-e.wind/e.Delay),3),"FFA045");
        }

        void CombatStatus()
        {
            bool ready=trial.focus==3;
            Box(new Rect(18,137,228,29),Night,.9f,2);
            for (int i=0;i<3;i++)
            {
                float x=36+19*i;
                Diamond(x,151,10,i<trial.focus ? "FFD378" : "698184",i<trial.focus ? 0 : 1);
            }
            Write(ready ? "Next hit critical" : "Critical in "+(4-trial.focus)+" hits",86,137,154,28,
                15,ready ? Amber : Soft,TextAnchor.MiddleLeft);
            if (trial.rooted>0)
                Badge(new Vector2(w/2,99),trial.recharge<=0 ? "Rooted   /   Dash to escape" :
                    "Rooted   "+trial.rooted.ToString("0.0")+"s",Amber,234);
            else if (trial.slow>0)
                Badge(new Vector2(w/2,99),"Slowed   /   Leave the rift",Amber,226);
        }
    }
}

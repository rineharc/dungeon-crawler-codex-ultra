using UnityEngine;
using static UnityEngine.Mathf;
using Joint = Starfall.BeastMotion.Joint;
using Leg = Starfall.BeastMotion.Leg;

namespace Starfall
{
    // The four skins in tools/expansion/celestials.py share the creature
    // rig's bind-space controls. Hover and lunges move only the Body bone.
    internal sealed class CelestialMotion : IGuardianMotion
    {
        readonly int id;
        readonly Transform model;
        readonly Joint body, chest, head, trail, knees, sash, train, mantle, halo, sun, tabard;
        readonly Joint[] wings, tips, fins, curls, arms, elbows, hands, shards;
        readonly Leg[] legs;
        float wingLead, orbitLead, stride;

        internal Transform Anchor { get; }

        internal CelestialMotion(int id, Transform model)
        {
            this.id=id;
            this.model=model;
            var nodes=model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name)
            {
                foreach (var node in nodes) if (node.name==name) return node;
                throw new System.InvalidOperationException(model.name+" is missing joint "+name);
            }
            Joint Bind(string name) => new Joint(model,Find(name));
            Joint[] Pair(string name) => new[] { Bind(name+"L"),Bind(name+"R") };

            Anchor=Find("Flare");
            body=Bind("Body");
            if (id==9)
            {
                shards=new Joint[6];
                for (int i=0;i<6;i++) shards[i]=Bind("Shard"+i);
            }
            else
            {
                chest=Bind("Chest");
                head=Bind("Head");
                int count=id==10 ? 6 : 2;
                arms=new Joint[count];
                elbows=new Joint[count];
                hands=new Joint[count];
                for (int i=0;i<count;i++)
                {
                    string tag=(id==10 ? (i/2).ToString() : "")+(i%2==0 ? "L" : "R");
                    arms[i]=Bind("Arm"+tag);
                    elbows[i]=Bind("Elbow"+tag);
                    hands[i]=Bind("Hand"+tag);
                }
                if (id==6)
                {
                    wings=Pair("Wing");
                    tips=Pair("Tip");
                    trail=Bind("Trail");
                    knees=Bind("Knees");
                    sash=Bind("Sash");
                }
                else if (id==8)
                {
                    fins=Pair("Fin");
                    curls=Pair("Curl");
                    train=Bind("Train");
                    mantle=Bind("Mantle");
                }
                else
                {
                    halo=Bind("Halo");
                    sun=Bind("Sun");
                    tabard=Bind("Tabard");
                    Leg Foot(string tag) => new Leg(Bind("Thigh"+tag),Bind("Knee"+tag),Bind("Foot"+tag),null);
                    legs=new[] { Foot("L"),Foot("R") };
                }
            }
            Play(0,0,0,0,1,0);
        }

        public void Play(float time,float dt,float run,float cast,float recovery,float hurt,float distance=-1)
        {
            // Gather, hold briefly, then make contact on the exact end of
            // the warning. The delayed motion of cloth and feathers follows
            // the arms even if the actor starts moving during recovery.
            float hit=cast>0 ? SmoothStep(0,1,InverseLerp(.72f,1,cast)) : 1-SmoothStep(0,1,recovery);
            float wind=cast>0 ? SmoothStep(0,1,cast/.63f)-hit : 0;
            float recoil=cast>0 ? 0 : Sin(PI*recovery);
            float move=run*(1-wind-hit);
            float speed=id==10 ? 2.7f : id==6 ? 4 : 1.8f;
            float ground=BeastMotion.Travel(model,distance,dt,move,speed);
            orbitLead=Repeat(orbitLead+dt*(135*wind+220*hit),360);
            switch (id)
            {
                case 6:
                    wingLead=Repeat(wingLead+ground*3.65f,2*PI);
                    Valkyrie(time,move,wind,hit,recoil,hurt);
                    break;
                case 8:
                    stride=Repeat(stride+ground/.85f,1);
                    Tidecaller(time,move,wind,hit,recoil,hurt);
                    break;
                case 9:
                    orbitLead=Repeat(orbitLead+ground*104,360);
                    Prism(time,move,wind,hit,recoil,hurt);
                    break;
                case 10: Chronos(time,ground,move,wind,hit,recoil,hurt); break;
            }
        }

        void Valkyrie(float t,float move,float wind,float hit,float recoil,float hurt)
        {
            float beat=4.8f*t+wingLead, drift=Sin(2.4f*t);
            float glide=1-.8f*(wind+hit);
            body.Move(.017f*drift,.085f-.020f*Sin(beat-.92f)*glide+.056f*wind-.043f*hit,
                -.061f*wind+.147f*hit-.043f*hurt);
            body.Turn(3+14*move-10*wind+11*hit-12*hurt,3*drift,4*drift+8*hurt);
            chest.Turn(2*Cos(beat)-5*wind+4*hit,-6*wind+7*hit,-2*drift);
            head.Turn(-9*move+9*wind-10*hit+7*hurt,-4*drift+6*wind-6*hit,2*drift);
            trail.Turn(-5+10*move-6*wind-8*recoil,2*drift,2*Sin(beat-.8f));
            knees.Turn(10+11*move+9*hit+(4+4*move)*Sin(beat-1.4f),0,0);
            sash.Turn(9+8*Sin(beat-1.7f)+14*move+11*recoil,6*drift,-6*Cos(beat));
            for (int i=0;i<2;i++)
            {
                float s=wings[i].side;
                // A short power stroke, then a longer folded upstroke. The
                // outer feathers follow the shoulder through the reversal.
                float flap=beat+.09f*s-.24f*move*Sin(beat);
                float lift=(13+13*move)*Sin(flap)*glide+16*wind-19*hit+6*hurt;
                float sweep=11+11*move+(7+9*move)*Cos(flap)+10*wind-15*hit;
                wings[i].Turn((-3+7*Sin(flap))*move,s*sweep,s*lift);
                tips[i].Turn((4+6*move)*Cos(flap-.7f),s*(6+move*(9+7*Cos(flap-.7f))),
                    s*((11+5*move)*Sin(flap-.7f)+6*wind-9*recoil));
                arms[i].Turn(0,s*((18-4*Cos(flap))*move+9*wind-45*hit),s*(-5+3*drift+35*wind+28*hit-10*hurt));
                elbows[i].Turn(-5-7*hit,-s*(9+10*wind+17*hit),s*(5+11*wind+8*hit));
                hands[i].Turn(4*Cos(flap)-12*hit,-s*(8+9*recoil),s*(10*wind-8*hit));
            }
        }

        void Tidecaller(float t,float move,float wind,float hit,float recoil,float hurt)
        {
            float wave=3.2f*t, tide=Sin(wave), sway=Sin(wave*.5f);
            float stroke=2*PI*stride, pull=Sin(stroke)*move;
            body.Move(.028f*sway,.106f+.028f*tide+.042f*wind-.032f*hit,
                .013f*Cos(wave)-.042f*wind+.058f*hit-.039f*hurt);
            body.Turn(7*move-7*wind+7*hit-8*hurt,5*sway,3*tide-6*hurt);
            chest.Turn(-3*tide-4*wind+5*hit,6*wind-8*hit+7*pull,-2*sway);
            head.Turn(3*Cos(wave)-5*move+8*wind-9*hit,-5*sway-5*wind+8*hit-6*pull,3*sway);
            mantle.Turn(8*Sin(wave-.7f)+16*move-11*hit,9*sway-9*recoil-11*pull,-4*tide);
            train.Turn(5*Cos(wave)+8*move+7*wind-9*recoil,-6*sway,5*Sin(wave-1.1f)+7*move*Sin(stroke-.9f));
            for (int i=0;i<2;i++)
            {
                float s=arms[i].side;
                float flow=Sin(wave+.72f*s);
                float paddle=move*Sin(stroke+s*1.2f);
                arms[i].Turn(-3*flow,s*(11*move+18*paddle-8*wind-41*hit),
                    s*(5*flow-9*move*Cos(stroke+s*1.2f)+27*wind+16*hit-8*hurt));
                elbows[i].Turn(-6-5*flow,-s*(6+9*paddle+11*wind+19*hit),s*(6+10*wind+7*hit));
                hands[i].Turn(9*flow-15*hit,s*(8*wind-12*recoil),s*(7+10*wind-12*hit));
                // Rotate about the diagonal forearm so the fins cup, then
                // open. The trailing curls answer half a wave later.
                float billow=12*Sin(wave-.6f+s)+move*(10+13*Sin(stroke-.7f+s*1.2f))-16*wind+15*recoil;
                fins[i].Turn(billow,-.65f*s*billow,s*(4*flow-7*hit));
                curls[i].Turn(11*Sin(wave-1.7f+s)+7*move,-9*flow+11*move*Sin(stroke-1.8f),
                    s*(7*flow+8*paddle+12*wind-8*recoil));
            }
        }

        void Prism(float t,float move,float wind,float hit,float recoil,float hurt)
        {
            float swell=Sin(3.7f*t), drift=Sin(1.85f*t);
            body.Move(.022f*drift,.24f+.032f*swell+.076f*wind-.028f*hit,
                -.053f*wind+.08f*hit-.066f*hurt);
            body.Turn(17*model.forward.z+9*move-10*wind+8*hit-13*hurt,6*drift,5*swell+17*hurt);
            // Orbit only the six settings so the eye stays trained on its
            // target. The crystals shoot ahead of the core during release.
            float angle=Repeat(29*t+orbitLead,360);
            var orbit=Quaternion.Euler(0,0,angle);
            for (int i=0;i<shards.Length;i++)
            {
                float pulse=Sin(4*t+i*2.4f);
                float spread=1.24f+.034f*pulse+.15f*wind-.09f*hit+.08f*recoil+.05f*hurt;
                Vector3 rest=shards[i].rest-body.rest;
                Vector3 delta=orbit*(rest*spread)-rest;
                // The moving formation banks into a shallow cone behind
                // the eye. Keep the six pieces rigid as their orbits speed up.
                var radial=(delta+rest).normalized;
                shards[i].Move(delta.x,delta.y,.026f*pulse-.045f*wind+.125f*hit-(.112f+.043f*radial.y)*move);
                shards[i].Turn(5*pulse-14*move*radial.y,4*Cos(3*t+i)+14*move*radial.x,angle+3*pulse);
            }
        }

        void Chronos(float t,float ground,float move,float wind,float hit,float recoil,float hurt)
        {
            // The sculpt has a wide base. Transfer weight onto the planted
            // foot and swing the three tiers of arms against the advancing hip.
            const float reach=.113f;
            stride=Repeat(stride+ground/(4*reach),1);
            float sway=Sin(2*PI*stride)*move, step=Cos(2*PI*stride)*move, breath=Sin(2.8f*t);
            body.Move(.021f*sway,-.021f*move+.013f*sway*sway-.025f*wind-.014f*hit,
                -.033f*wind+.073f*hit-.023f*hurt);
            body.Turn(0,-7*step,2*sway);
            chest.Turn(-2*breath+4*move-8*wind+12*hit-12*hurt,14*step-8*wind+10*hit,5*hurt-3*sway);
            head.Turn(2*breath-3*move+7*wind-8*hit,-7*step+7*wind-8*hit,2*breath);
            tabard.Turn(3*breath-7*move-9*recoil,7*sway-5*step,-6*sway);
            halo.Turn(-5*wind+5*recoil,4*breath,8*Sin(t*1.5f)-14*wind+14*hit+6*hurt);
            sun.Turn(0,0,Repeat(-24*t-orbitLead,360));
            for (int i=0;i<2;i++)
            {
                float phase=Repeat(stride+.5f*i,1);
                float swing=Max(0,phase*2-1);
                float lift=Sin(PI*swing)*move;
                float travel=(phase<.5f ? 1-4*phase : -Cos(PI*swing))*reach*move;
                legs[i].Step(model,travel,.061f*lift,(16-31*swing)*lift,.012f*lift);
            }
            // The upper pair frame the sun, the middle pair thrust and the
            // low hands close under the blow. Stagger their return.
            for (int i=0;i<6;i++)
            {
                int row=i/2;
                float s=arms[i].side;
                float pulse=Sin(2.8f*t-.72f*row+.3f*s);
                float spread=row==0 ? 15 : row==1 ? 4 : -7;
                float thrust=row==0 ? 29 : row==1 ? 45 : 18;
                float curl=row==0 ? 16 : row==1 ? 31 : 12;
                float swing=(row==0 ? 4 : row==1 ? 8 : 16)*step+(row-1)*4*sway;
                float reachYaw=swing+s*(6*wind-thrust*hit-4*row*recoil);
                arms[i].Turn(0,reachYaw,s*(3*pulse+spread*wind-3*hit-7*hurt));
                elbows[i].Turn(2*breath,-s*(5+curl*wind+20*hit),
                    s*(4*pulse+12*wind+(row*11-5)*hit-4*recoil));
                hands[i].Turn(6*pulse+9*hit,-s*(6+8*wind),s*(7*wind-9*hit+3*row*recoil));
            }
        }
    }
}

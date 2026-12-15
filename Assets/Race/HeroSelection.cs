using System;
using UnityEngine;

namespace Starfall
{
    public sealed partial class StarfallGame
    {
        Hero selectedHero = Hero.Mage;
        Page returnPage;
        Map pendingMap;
        Mode pendingMode;
        bool pendingIntro;
        Texture2D portraits;

        void PickHero(Map map,Mode target,bool intro=false)
        {
            // No weekly attempt, course clock or stats exist for this selection
            // until the player confirms a card and the course has loaded.
            pendingMap=map;
            pendingMode=target;
            pendingIntro=intro;
            returnPage=page;
            Go(Page.Heroes);
            focus=Array.IndexOf(Hero.All,selectedHero);
        }

        void SelectHero(Hero choice)
        {
            selectedHero=choice;
            PlayerPrefs.SetString("starfall.hero",choice.model);
            PlayerPrefs.Save();
            Begin(pendingMap,pendingMode,pendingIntro);
            pendingMap=null;
        }

        void HeroSelection()
        {
            if (!portraits) portraits=Resources.Load<Texture2D>("Sunfall/Heroes");
            Box(new Rect(-1000,-1000,w+2000,h+2000),"091619",.92f);
            float top=h/2-360, mid=w/2;
            float width=Mathf.Min(354,(w-90)/3);
            string route=pendingMode switch {
                Mode.Lesson=>"FIRST LIGHT", Mode.Ranked=>"WEEKLY TRIAL",
                Mode.Practice=>"WEEKLY PRACTICE", _=>"SEED  "+pendingMap.seed
            };
            Line(mid-199,top+32,96);
            Line(mid+103,top+32,96);
            Write(route,mid-102,top+14,204,36,16,Amber);
            Write("Choose your hero",0,top+46,w,64,50,Paper,TextAnchor.MiddleCenter,true);

            for (int i=0;i<Hero.All.Length;i++)
            {
                var choice=Hero.All[i];
                bool picked=focus==i;
                float center=mid+(i-1)*(width+19);
                float x=center-width/2, y=top+126;
                var card=new Rect(x,y,width,502);
                buttons.Add((card,()=>SelectHero(choice)));
                Box(card,picked ? "223D3F" : "142529");
                // Each portrait is sampled from the approved three-hero painting.
                // Preserve proportions and keep the face high in the frame.
                float u=i==0 ? .172f : i==1 ? .495f : .823f;
                float crop=.312f;
                float v=crop*1.5f*290/width;
                GUI.DrawTextureWithTexCoords(new Rect(x,y,width,290),portraits,
                    new Rect(u-crop*.5f,1-v,crop,v));
                if (!picked) Box(new Rect(x,y,width,290),Night,.18f);
                Line(x,y+290,width,picked?Amber:choice.color);
                Box(new Rect(center-48,y+273,96,34),Night,.97f);
                Box(new Rect(center-48,y+273,96,34),choice.color,.75f,0,1);
                Write(i==0?"ARCANE":i==1?"MELEE":"RANGED",center-48,y+273,96,34,14,choice.color);
                Write(choice.name,x,y+310,width,56,40,Paper,TextAnchor.MiddleCenter,true);
                Write(choice.attack,x,y+365,width,30,19,choice.color);
                Line(x+31,y+406,width*.5f-45);
                Diamond(center,y+406,7,picked?Amber:Soft);
                Line(center+14,y+406,width*.5f-45);
                Write(choice.skill+"   /   "+choice.cooldown+"s cooldown",x,y+417,width,32,20,Amber);
                Write(choice.description,x+4,y+451,width-8,30,17,Soft);
                Box(card,picked ? "FFDA91" : "B39871",picked?1:.66f,1,picked?3:1);
                if (picked)
                {
                    Box(new Rect(x+6,y+6,width-12,490),Amber,.6f,1,1);
                    Diamond(center,y,16,Night);
                    Diamond(center,y,16,Amber,2);
                    Diamond(center,y,7,Amber);
                }
            }
            float left=mid-1.5f*width-19;
            Button("Back",left,top+650,116,Back,46,true,true);
            string hint=touch?"Tap a hero to begin":"Choose with arrows or stick     /     Enter or A to begin";
            Write(hint,mid-320,top+650,640,46,17,Soft);
            Write(pendingMode==Mode.Ranked?"Shared leaderboard":"",mid+width*.68f,top+650,
                width*.82f+19,46,16,Amber,TextAnchor.MiddleRight);
        }
    }
}

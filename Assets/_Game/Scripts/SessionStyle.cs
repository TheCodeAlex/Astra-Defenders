using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color Brass=new(.75f,.54f,.28f,.82f), Paper=new(.97f,.94f,.84f),
            Lilac=new(.77f,.64f,1), Ocean=new(.07f,.15f,.23f,.95f);
        // Rotate in design coordinates first. Unity's screen-space pivot drifts at non-unit UI scale.
        static void RotateUI(float x,float y,float angle)
        {
            var p=new Vector3(x,y,0);
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,angle),one)*Matrix4x4.Translate(-p);
        }
        void Diamond(float x,float y,float size,Color color)
        {
            var matrix=GUI.matrix;
            RotateUI(x,y,45);
            Panel(x-size/2,y-size/2,size,size,color);
            GUI.matrix=matrix;
        }
        void Frame(float x,float y,float w,float h,Color edge)
        {
            Panel(x-2,y+4,w+4,h,new Color(0,0,0,.24f));
            Panel(x,y,w,h,Ink);
            Panel(x+1,y+1,w-2,h*.45f,new Color(.17f,.26f,.41f,.13f));
            Panel(x,y,w,1,edge); Panel(x,y+h-1,w,1,edge);
            for(int i=0;i<2;i++)
            {
                float px=x+i*(w-1);
                Panel(px,y,1,h,edge*.65f);
                Panel(px,y,2,12,edge);
                Panel(px,y+h-12,2,12,edge);
                Diamond(px,y+h/2,6,edge);
            }
        }

        void Meter(float x,float y,float width,float value,Color color,float height=6)
        {
            Panel(x,y,width,height,new Color(.01f,.025f,.055f));
            float fill=width*Mathf.Clamp01(value);
            Panel(x,y,fill,height,color);
            Panel(x,y,fill,1,new Color(1,1,1,.52f));
        }

        void MenuArt()
        {
            Panel(-1500,-1200,4300,3100,new Color(.02f,.06f,.15f,.10f));
            Text(200,24,880,"ASTRA  DEFENDERS",49,Ink,true);
            Text(200,21,880,"ASTRA  DEFENDERS",49,Paper,true);
            Panel(336,101,156,2,Brass);Panel(788,101,156,2,Brass);
            Diamond(492,102,10,Gold);Diamond(788,102,10,Gold);
            Text(332,88,616,"ВЫБЕРИТЕ ЗАЩИТНИКА",17,Gold,true);
            int hovered=-1;
            for(int i=0;i<2;i++)
            {
                int id=displayed[i];
                float x=i==0?247:711;
                var area=new Rect(x,156,322,415);
                bool over=area.Contains(Event.current.mousePosition);
                if(over) hovered=id;
                Color c=i==0?Gold:Mint;
                if(records[id]!=null)
                {
                    Panel(x+27,142,268,29,Ink);
                    Text(x+27,143,268,BestLabel(id),13,c,true);
                }
                Frame(x,511,322,60,over?Paper:c);
                if(over) Panel(x+2,513,318,56,new Color(c.r,c.g,c.b,.17f));
                Text(x,511,322,HeroNames[id]+"   •   УР. "+profiles[id].Level,18,c,true);
                Text(x,539,322,over?"Начать бой":WeaponLabels[id],14,Paper,true);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)){choice=id;Load("Arena_01");return;}
                var gear=new Rect(x,575,322,39);
                bool focus=gear.Contains(Event.current.mousePosition);
                Frame(x,575,322,39,focus?c:Brass);
                Diamond(x+56,594,8,c);Diamond(x+266,594,8,c);
                Text(x,580,322,"Снаряжение",16,focus?c:Paper,true);
                if(GUI.Button(gear,GUIContent.none,GUIStyle.none))
                {
                    sound.Play(Cue.Tap);
                    workshop=id;PreviewPose(-1);return;
                }
            }
            if(Event.current.type==EventType.Repaint) PreviewPose(hovered);
            for(int side=0;side<2;side++)
            {
                float x=side==0?44:1070;
                int next=(displayed[side]+2)%4;
                Frame(x,282,166,88,Brass);
                Text(x,286,166,side==0?"БЛИЖНИЙ БОЙ":"ДАЛЬНИЙ БОЙ",13,side==0?Gold:Mint,true);
                if(Button(x+7,313,152,HeroNames[next])) ShowHero(next);
            }
            MapPicker();
            if(Button(55,640,205,"Настройки")) {PreviewPose(-1);OpenOptions();}
            if(Button(1020,640,205,"Выход")) Application.Quit();
        }

        void BattleArt(float scale)
        {
            VitalityHUD();
            Frame(436,14,408,80,match.Plan.bossLane>=0?Coral:Brass);
            Text(436,15,408,$"ВОЛНА  {match.wave+1:D2} / {match.plans.Length}      •      {LaneNames()}",18,Paper,true);
            Text(436,41,408,match.phase==Phase.Waiting?$"До атаки   {Mathf.CeilToInt(match.timer)} с"+(match.wave>0?"      [Пробел] начать":""):$"На поле   {foes.Count}      В пути   {match.pending}",15,Gold,true);
            for(int i=0;i<match.plans.Length;i++)
            {
                float x=458+364f*i/(match.plans.Length-1);
                var color=i==match.wave?Gold:i<match.wave?Mint:match.plans[i].bossLane>=0?Coral:new Color(.32f,.4f,.51f);
                if(match.plans[i].bossLane>=0 || i==match.wave) Diamond(x,79,8,color);
                else Panel(x-5,78,10,3,color);
            }
            if(king!=null)
            {
                Frame(412,100,456,54,Coral);
                Text(412,100,456,$"КОРОЛЬ СКОРПИОНОВ     {Mathf.CeilToInt(king.hp.Value)} / {Mathf.RoundToInt(king.max)}",16,Paper,true);
                Meter(432,136,416,king.hp.Value/king.max,Coral,10);
                if(king.windup>0 && Distance(king.Pos,hero.position)<rules.stompRadius+2)
                {
                    Frame(462,530,356,42,Coral);
                    Text(462,535,356,$"УДАР ПО ПЛОЩАДИ   {king.windup:0.0} с",19,Coral,true);
                }
            }
            else if(match.Plan.bossLane>=0 && (match.phase==Phase.Waiting || match.pending>match.Plan.queue.Length/2))
            {
                Frame(493,125,294,39,Coral);
                Text(493,128,294,"БОСС   /   "+directions[match.Plan.bossLane].ToUpper(),17,Coral,true);
            }
            ResourcesHUD();
            int crowd=0;
            var anchor=view.WorldToViewportPoint(hero.position+up*1.35f);
            float heroX=640+(anchor.x-.5f)*Screen.width/scale;
            float heroY=360+(.5f-anchor.y)*Screen.height/scale;
            foreach(var f in foes)
            {
                if((f.Pos-hero.position).sqrMagnitude<16) crowd++;
                if(f.Boss || (f.hp.Value>=f.max && f.strikeIn<=0) || Distance(f.Pos,hero.position)>24) continue;
                var screen=view.WorldToViewportPoint(f.Pos+up*(f.breed==Breed.Elite?3.2f:f.Ranged?2.55f:2.1f));
                if(screen.z<=0) continue;
                float px=640+(screen.x-.5f)*Screen.width/scale;
                float py=360+(.5f-screen.y)*Screen.height/scale;
                if(py<158 || py>620 || px>1050) continue;
                if(Mathf.Abs(px-heroX)<48 && Mathf.Abs(py-heroY+15)<29) continue;
                Panel(px-27,py-2,54,9,Ink);
                Meter(px-25,py,50,f.hp.Value/f.max,Coral,5);
                if(f.slows.Count>0) Diamond(px-32,py+2,7,school[1]);
                if(f.burnTicks>0) Diamond(px+32,py+2,7,school[0]);
                if(f.strikeIn>0 && f.aimHero) Meter(px-25,py+8,50,1-f.strikeIn/f.StrikeDelay,Gold,3);
            }
            if(crowd>=3 && !Free && hp.Alive && anchor.z>0)
            {
                // Screen-space marker remains visible even when the character is completely covered.
                Panel(heroX-43,heroY-38,86,22,Ink);
                Text(heroX-43,heroY-39,86,HeroNames[owner],11,Mint,true);
                Diamond(heroX,heroY-6,13,Ink);
                Diamond(heroX,heroY-6,9,Mint);
                Diamond(heroX,heroY-6,4,Color.white);
            }

            if(RangedHero && hp.Alive && !Free)
            {
                var aim=view.WorldToViewportPoint(hero.position+up+hero.forward*10);
                float x=640+(aim.x-.5f)*Screen.width/scale;
                float y=360+(.5f-aim.y)*Screen.height/scale;
                if(aim.z>0 && y>200 && y<610)
                {
                    Diamond(x,y,10,Ink);
                    Diamond(x,y,6,windingUp?Gold:Mint);
                    Panel(x-16,y-1,6,2,Paper);
                    Panel(x+10,y-1,6,2,Paper);
                }
            }
            if(match.phase==Phase.Waiting && !Free)
            {
                foreach(int lane in match.Plan.lanes)
                {
                    var screen=view.WorldToViewportPoint(routes[lane]*45+up*5);
                    float px=640+(screen.x-.5f)*Screen.width/scale;
                    float py=360+(.5f-screen.y)*Screen.height/scale;
                    if(screen.z<=0 || px<110 || px>980 || py<150 || py>550) continue;
                    bool boss=match.Plan.bossLane==lane;
                    Panel(px-75,py-15,150,30,Ink);
                    Text(px-75,py-14,150,(boss?"Босс • ":"")+directions[lane],15,boss?Coral:Gold,true);
                    Diamond(px,py+23,9,boss?Coral:Gold);
                }
            }
            Controls();
        }
    }
}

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

        bool choosingHero;
        static bool backToRoster;

        void SelectHero(int id)
        {
            ShowHero(id);
            choice=id;
            sound.Play(Cue.Tap);
        }

        void StartSelected()
        {
            PreviewPose(-1);
            Load("Arena_01");
        }

        bool Primary(float x,float y,float width,string title)
        {
            var bounds=new Rect(x,y,width,54);
            bool hover=bounds.Contains(Event.current.mousePosition);
            Frame(x,y,width,54,Gold);
            Panel(x+4,y+4,width-8,46,hover?Paper:Gold);
            Panel(x+5,y+46,width-10,4,Brass);
            Text(x,y+8,width,title,22,Ink,true);
            if(!GUI.Button(bounds,GUIContent.none,GUIStyle.none)) return false;
            sound.Play(Cue.Tap);
            return true;
        }

        void MenuArt()
        {
            Panel(-1500,-1200,4300,3100,new Color(.02f,.06f,.15f,.09f));
            if(!choosingHero)
            {
                for(int i=0;i<18;i++)
                {
                    float y=i*12;
                    Panel(-1200,y,3800,12,new Color(.012f,.026f,.08f,.77f*(1-i/18f)));
                    Panel(-1200,708-y,3800,12,new Color(.012f,.026f,.08f,.97f*(1-i/18f)));
                }
                Text(140,46,1000,"ASTRA  DEFENDERS",65,Ink,true);
                Text(140,41,1000,"ASTRA  DEFENDERS",65,Paper,true);
                Panel(341,140,261,2,Brass);Panel(678,140,261,2,Brass);
                Diamond(640,141,24,Gold);Diamond(640,141,16,Ink);
                Diamond(640,141,7+2*Mathf.Sin(Time.unscaledTime*3),Mint);
                for(int i=0;i<16;i++)
                {
                    float t=Mathf.Repeat(i*.103f+Time.unscaledTime*.093f,1);
                    float x=210+Mathf.Repeat(i*283,870)+Mathf.Sin(t*5+i)*19;
                    var tint=i%2==0?Gold:Mint;
                    tint.a=.7f*Mathf.Sin(t*Mathf.PI);
                    Diamond(x,547-400*t,3+3*tint.a,tint);
                }
                if(Primary(296,592,240,"Играть")) choosingHero=true;
                if(Button(552,595,220,"Настройки")) OpenOptions();
                if(Button(788,595,196,"Выход")) Application.Quit();
                return;
            }
            Text(260,16,760,"ВЫБОР ЗАЩИТНИКА",30,Ink,true);
            Text(260,13,760,"ВЫБОР ЗАЩИТНИКА",30,Paper,true);
            for(int i=0;i<4;i++)
            {
                int id=i==1?2:i==2?1:i;
                int x=206+218*i;
                var r=new Rect(x,76,210,47);
                bool selected=id==choice;
                Frame(x,76,210,47,selected?Gold:Brass);
                if(selected || r.Contains(Event.current.mousePosition)) Panel(x+2,78,206,43,Ocean);
                if(selected) Diamond(x+16,99,10,Gold);
                Text(x,84,210,HeroNames[id],17,selected?Gold:Paper,true);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) SelectHero(id);
            }
            int hovered=-1;
            for(int side=0;side<2;side++)
            {
                int id=displayed[side];
                int x=side==0?245:713;
                bool selected=id==choice;
                var r=new Rect(x,145,322,424);
                if(r.Contains(Event.current.mousePosition)) hovered=id;
                Frame(x,510,322,61,selected?Gold:Brass);
                if(selected)
                {
                    Panel(x+4,511,314,3,Gold);
                    Diamond(x+161,510,13,Gold);
                }
                Text(x,512,322,HeroNames[id]+"   •   УР. "+profiles[id].Level,18,selected?Gold:Muted,true);
                Text(x,540,322,WeaponLabels[id],14,Paper,true);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) SelectHero(id);
            }
            if(Event.current.type==EventType.Repaint) PreviewPose(hovered);
            if(Button(39,638,205,"Назад")) {choosingHero=false;PreviewPose(-1);return;}
            if(Button(508,577,264,"Снаряжение")) {SetWorkshop(choice);return;}
            MapPicker();
            if(Primary(1035,638,206,"Начать")) StartSelected();
        }

        void BattleArt(float scale)
        {
            VitalityHUD();
            bool waiting=match.phase==Phase.Waiting;
            Panel(470,18,340,58,HudGlass);
            Text(470,17,340,$"ВОЛНА  {match.wave+1:D2} / {match.plans.Length}     •     {LaneNames()}",16,Paper,true);
            string info=waiting?$"До атаки   {Mathf.CeilToInt(match.timer)} с"+(match.wave>0?"      [Пробел] начать":"      [E] построить башню"):
                $"На поле   {foes.Count}      В пути   {match.pending}";
            Text(470,40,340,info,14,Gold,true);
            for(int i=0;i<match.plans.Length;i++)
            {
                float x=490+300f*i/(match.plans.Length-1);
                var color=i==match.wave?Gold:i<match.wave?Mint:match.plans[i].bossLane>=0?Coral:new Color(.38f,.46f,.58f);
                if(match.plans[i].bossLane>=0 || i==match.wave) Diamond(x,70,6,color);
                else Panel(x-4,69,8,2,color);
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
            Compass();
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
                if(py<158 || py>620 || (px>1060 && py<210) || (px<270 && py<225) ||
                    (py>570 && (px<190 || px>1060))) continue;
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
                    Panel(px-80,py-15,160,30,Ink);
                    Text(px-80,py-14,160,(boss?"Босс • ":"")+directions[lane]+"   "+incoming[lane],15,boss?Coral:Gold,true);
                    Diamond(px,py+23,9,boss?Coral:Gold);
                }
            }
            Controls();
        }
    }
}

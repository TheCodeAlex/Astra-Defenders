using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color Brass=new(.75f,.54f,.28f,.82f), Paper=new(.97f,.94f,.84f),
            Lilac=new(.77f,.64f,1), Ocean=new(.07f,.15f,.23f,.95f);
        void Diamond(float x,float y,float size,Color color)
        {
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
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
            Frame(332,21,616,118,Brass);
            Text(332,28,616,"ASTRA  DEFENDERS",43,Paper,true);
            Panel(393,99,119,1,Brass);Panel(768,99,119,1,Brass);
            Diamond(389,99,7,Gold);Diamond(891,99,7,Gold);
            Text(332,84,616,"ВЫБОР  ЗАЩИТНИКА",17,Gold,true);
            Diamond(360,64,13,Gold); Diamond(920,64,13,Gold);
            if(Button(248,544,320,"Рыцарь    /    Клинок")){choice=0; Load("Arena_01");}
            if(Button(712,544,320,"Маг    /    Посох")){choice=1; Load("Arena_01");}
            if(Button(550,636,180,"Выход")) Application.Quit();
        }

        void BattleArt(float scale)
        {
            Frame(24,22,280,112,Brass);
            Text(42,28,240,$"Ядро      {Mathf.CeilToInt(match.core.Value)} / {rules.coreHP}",18,Mint);
            Meter(42,61,243,match.core.Value/rules.coreHP,Mint);
            Text(42,73,246,hp.Alive?$"Герой    {Mathf.CeilToInt(hp.Value)} / {MaxHp}":$"Возрождение   {revive:0.0}",18,flash>0?Coral:Paper);
            Meter(42,106,243,hp.Value/MaxHp,Coral);
            if(healUntil>Time.time)
            {
                Panel(24,142,280,37,Ink);
                Text(41,145,250,$"+{lastHeal:0.#} здоровья",18,Mint);
            }
            Frame(393,18,494,99,match.Plan.bossLane>=0?Coral:Brass);
            Text(393,25,494,$"ВОЛНА  {match.wave+1:D2} / {match.plans.Length}      •      {LaneNames()}",21,Paper,true);
            Text(393,56,494,match.phase==Phase.Waiting?$"До атаки   {Mathf.CeilToInt(match.timer)} с"+(match.wave>0?"      [Пробел] начать":""):$"На поле   {foes.Count}      В пути   {match.pending}",16,Gold,true);
            for(int i=0;i<match.plans.Length;i++)
            {
                float x=422+436f*i/(match.plans.Length-1);
                var color=i==match.wave?Gold:i<match.wave?Mint:match.plans[i].bossLane>=0?Coral:new Color(.32f,.4f,.51f);
                if(match.plans[i].bossLane>=0 || i==match.wave) Diamond(x,97,9,color);
                else Panel(x-6,95,12,4,color);
            }
            if(king!=null)
            {
                Frame(412,128,456,63,Coral);
                Text(412,132,456,$"КОРОЛЬ СКОРПИОНОВ     {Mathf.CeilToInt(king.hp.Value)} / {Mathf.RoundToInt(king.max)}",16,Paper,true);
                Meter(432,167,416,king.hp.Value/king.max,Coral,10);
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
            Frame(1014,22,242,104,Brass);
            Diamond(1038,48,12,Gold);
            Text(1056,32,188,$"Золото   {match.gold}",18,Gold);
            Text(1032,67,218,talents.Capped?"Ур. 25   Максимум":$"Ур. {talents.Level}    Души {match.xp}/{talents.Cost}",17,Lilac);
            Meter(1032,101,206,talents.Capped?1f:(float)match.xp/talents.Cost,Lilac);
            Frame(1080,144,176,176,Brass);
            Panel(1168,149,1,166,new Color(1,1,1,.14f));
            Panel(1085,232,166,1,new Color(1,1,1,.14f));
            void DotAt(Vector3 pos,Color c,float size)
            {
                var v=Quaternion.Euler(0,-yaw,0)*pos;
                Panel(1168+v.x*1.72f-size/2,232-v.z*1.72f-size/2,size,size,c);
            }
            foreach(var p in plots) DotAt(p.position,p.level==0?Color.gray:Gold,5);
            foreach(var orb in orbs) DotAt(orb.position,HealthColor,7);
            foreach(int lane in match.Plan.lanes) DotAt(routes[lane]*45,match.Plan.bossLane==lane?Coral:Gold,10);
            foreach(var f in foes)
            {
                DotAt(f.Pos,f.Boss?Lilac:Coral,f.Boss?12:5);
                if(f.Boss || f.hp.Value>=f.max || Distance(f.Pos,hero.position)>24) continue;
                var screen=view.WorldToViewportPoint(f.Pos+up*(f.breed==Breed.Elite?3.2f:f.Ranged?2.55f:2.1f));
                if(screen.z<=0) continue;
                float px=640+(screen.x-.5f)*Screen.width/scale;
                float py=360+(.5f-screen.y)*Screen.height/scale;
                if(py<193 || py>620 || px>1050) continue;
                Meter(px-25,py,50,f.hp.Value/f.max,f.slows.Count>0?Mint:Coral,5);
            }
            DotAt(zero,Mint,10); DotAt(hero.position,Color.white,7);
            if(choice==1 && hp.Alive && !Free)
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
            Frame(185,655,910,44,Brass);
            Text(185,660,910,$"WASD   движение      ЛКМ   атака      Shift   рывок {(dash>0?dash.ToString("0.0"):"")}      E   башня      Esc   пауза",16,Paper,true);
            if(!Free && nearby!=null)
            {
                Frame(444,576,392,49,Brass);
                Text(444,581,392,nearby.level==0?"[ E ]    Построить башню":"[ E ]    Улучшить башню",20,Gold,true);
            }
        }
    }
}

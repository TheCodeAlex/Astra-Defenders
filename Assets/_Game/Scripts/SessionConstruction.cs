using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        bool planning;
        const float MapScale=6.6f, MapX=820, MapY=360;
        Renderer coreMasonry;
        readonly Dictionary<Transform,Renderer[]> towerRenderers=new();
        Renderer[] coreRenderers;

        void TrackCore()
        {
            coreMasonry=transform.Find("Core masonry").GetComponent<Renderer>();
            var parts=new List<Renderer>(coreGem.GetComponentsInChildren<Renderer>(true))
            {
                coreMasonry,transform.Find("CoreLanterns").GetComponent<Renderer>()
            };
            coreRenderers=parts.ToArray();
        }

        void TrackTower(Transform tower)=>towerRenderers[tower]=tower.GetComponentsInChildren<Renderer>(true);

        // Only hide geometry crossing the eye-to-hero segment. Keep the floor and attack logic intact.
        void CullObstructions(bool play)
        {
            var start=hero.position+up*1.35f;
            var ray=view.transform.position-start;
            var flat=new Vector3(ray.x,0,ray.z);
            float length=Mathf.Max(.001f,flat.sqrMagnitude);
            void Show(Vector3 center,float radius,float height,Renderer[] parts)
            {
                float t=Mathf.Min(1,Dot(center-start,flat)/length);
                var gap=start+flat*t-center;
                bool hide=play && t>=0 && gap.x*gap.x+gap.z*gap.z<radius*radius && start.y+ray.y*t<height;
                foreach(var r in parts)
                    if(r && r.forceRenderingOff!=hide) r.forceRenderingOff=hide;
            }
            Show(zero,2.7f,8.5f,coreRenderers);
            foreach(var pair in towerRenderers) Show(pair.Key.position,1.84f,5.95f,pair.Value);
        }

        void BeginPlanning()
        {
            if(Free || !hp.Alive || Configuring || dodgeLeft>0) return;
            planning=true;
            windingUp=false;
            ClearPlot();
            CursorState();
            Follow();
        }

        void ClearPlot(){selected=null;PreviewRange();}

        void SelectPlot(Plot plot)
        {
            if(!planning || !plots.Contains(plot)) return;
            selected=plot;
            preview=plot.level==0?0:plot.kind;
            PreviewRange();
        }

        void Close()
        {
            bool restore=planning;
            planning=false;
            ClearPlot();
            CursorState();
            if(restore) Follow();
        }

        static Vector2 BoardPoint(Vector3 p)=>new(MapX+p.x*MapScale,MapY-p.z*MapScale);

        void Board()
        {
            Panel(-1500,-1200,4300,3100,new Color(.015f,.04f,.09f,.28f));
            Panel(0,0,400,720,Ink);
            Panel(399,0,2,720,Brass);
            Text(26,15,350,"РЕЖИМ СТРОИТЕЛЬСТВА",23,Gold,true);
            Panel(26,62,348,1,Brass);
            Text(32,70,165,$"Золото   {match.gold}",18,Gold);
            Text(205,70,169,$"Башни   {match.built} / {plots.Count}",18,Paper,true);
            Text(32,108,155,$"Герой   {hp.Value:0}",16,Paper);
            Text(217,108,158,$"Ядро   {match.core.Value:0}",16,CoreColor);
            Meter(32,139,150,hp.Value/MaxHp,Mint,5);
            Meter(217,139,150,match.core.Value/rules.coreHP,CoreColor,5);
            if(selected==null)
            {
                Text(25,182,350,"Выберите площадку",23,Paper,true);
                Text(25,227,350,"Нажмите «+», чтобы поставить башню.",16,Muted,true);
                Text(25,254,350,"Нажмите на уровень для улучшения.",16,Muted,true);
                for(int i=0;i<3;i++)
                {
                    float y=318+68*i;
                    Panel(28,y,344,56,Ocean);
                    Portrait(26,y-3,62,i,1);
                    Text(92,y+12,94,names[i],17,school[i]);
                    Text(180,y+14,186,i==0?"Взрыв по площади":i==1?"Замедление":"Цепной разряд",15,Paper);
                }
                if(match.wave==0 && match.phase==Phase.Waiting)
                    Text(25,533,350,"Первая башня запускает волну",16,Gold,true);
            }
            else Construction();
            if(selected!=null && selected.level>0 && selected.level<5)
            {
                var tiers=rules.Tower(selected.kind);
                if(tiers[selected.level-1].range<tiers[selected.level].range)
                {
                    Frame(957,646,292,46,Brass);
                    Text(957,654,292,"Внешний круг — после улучшения",14,Paper,true);
                }
            }
            bool battle=match.phase==Phase.Fighting;
            Text(22,578,356,$"Волна {match.wave+1}     •     {LaneNames()}",17,Paper,true);
            Text(22,608,356,battle?"Бой продолжается":$"До атаки   {Mathf.CeilToInt(match.timer)} с",16,battle?Coral:Mint,true);
            if(Button(33,655,334,"Вернуться к герою   [Esc]")) {Close();return;}

            for(int i=0;i<4;i++)
            {
                var point=BoardPoint(routes[i]*(i%2==0?49:53));
                bool active=(match.Plan.mask & (1<<i))!=0;
                Color c=i==match.Plan.bossLane?Coral:active?Gold:Muted;
                Frame(point.x-49,point.y-17,98,34,active?c:Ocean);
                Text(point.x-49,point.y-15,98,directions[i],16,c,true);
            }
            foreach(var f in foes)
            {
                var pos=BoardPoint(f.Pos);
                Diamond(pos.x,pos.y,f.Boss?16:8,f.Boss?Lilac:Coral);
            }
            var player=BoardPoint(hero.position);
            foreach(var p in plots)
            {
                var v=BoardPoint(p.position);
                var rect=new Rect(v.x-30,v.y-19,60,38);
                if(rect.Contains(player)) player=new Vector2(rect.xMax-1,rect.yMin+1);
                bool focus=p==selected || rect.Contains(Event.current.mousePosition);
                Color c=p.level==0?Paper:school[p.kind];
                if(focus) Panel(rect.x-3,rect.y-3,66,44,Gold);
                Panel(rect.x,rect.y,60,38,Ink);
                Panel(rect.x,rect.y+35,60,3,c);
                if(p.level==0) Text(rect.x,rect.y-2,60,"+",25,c,true);
                else
                {
                    Text(rect.x,rect.y-4,60,names[p.kind],12,c,true);
                    Text(rect.x,rect.y+11,60,"Ур. "+p.level,14,Paper,true);
                }
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    sound.Play(Cue.Tap);
                    SelectPlot(p);
                }
            }
            Diamond(player.x,player.y,16,Ink);
            Diamond(player.x,player.y,11,Color.white);
        }
    }
}

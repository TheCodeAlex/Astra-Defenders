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
            SetupBeacon();
            PrepareRelics();
            coreMasonry=transform.Find("Core masonry").GetComponent<Renderer>();
            var parts=new List<Renderer>(coreGem.GetComponentsInChildren<Renderer>(true))
            {
                coreMasonry,transform.Find("CoreLanterns").GetComponent<Renderer>(),
                mantle,damageOverlay,dials[0].GetComponent<Renderer>(),dials[1].GetComponent<Renderer>()
            };
            foreach(var shard in satellitesCore) parts.Add(shard.GetComponent<Renderer>());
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
            Show(zero,2.7f,9.25f,coreRenderers);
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
            if(!planning || !plots.Contains(plot) || plot.blocked) return;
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
            int available=0;
            foreach(var slot in plots) if(!slot.blocked) available++;
            Text(205,70,169,$"Башни   {match.built} / {available}",18,Paper,true);
            Text(32,108,155,$"Герой   {hp.Value:0}",16,Paper);
            Text(217,108,158,$"Ядро   {match.core.Value:0}",16,CoreColor);
            Meter(32,139,150,hp.Value/MaxHp,Mint,5);
            Meter(217,139,150,match.core.Value/rules.coreHP,CoreColor,5);
            if(selected==null)
            {
                Text(25,168,350,"Выберите площадку",21,Paper,true);
                Text(25,207,350,"«+» для стройки, значок для улучшения.",14,Muted,true);
                Text(35,257,205,"СТИХИЯ",12,Muted);
                Text(263,257,96,"ЦЕНА",12,Muted,true);
                for(int i=0;i<3;i++)
                {
                    float y=286+72*i;
                    int cost=rules.Tower(i)[0].cost;
                    Panel(28,y,344,66,Ocean);
                    Portrait(29,y,66,i,1);
                    Emblem(11+i,112,y+20,19);
                    Text(127,y+6,137,names[i],17,school[i]);
                    Text(98,y+32,177,i==0?"Взрыв по площади":i==1?"Замедление":"Цепная молния",14,Paper);
                    Emblem(5,291,y+32,19);
                    Text(303,y+18,60,cost.ToString(),16,match.gold>=cost?Gold:Coral,true);
                }
                Text(25,515,350,"Наведите на ворота с числом,",14,Muted,true);
                Text(25,537,350,"чтобы увидеть состав отряда.",14,Muted,true);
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
            Panel(28,572,344,1,Brass);
            Text(22,578,356,$"Волна {match.wave+1}     •     {LaneNames()}",17,Paper,true);
            Text(22,608,356,battle?$"На поле  {foes.Count}      В пути  {match.pending}":
                (match.wave==0?"Первая башня начнёт бой    •    ":"До атаки    ")+$"{Mathf.CeilToInt(match.timer)} с",15,battle?Amber:Mint,true);
            if(Button(33,655,334,"Вернуться к герою   [Esc]")) {Close();return;}

            int gate=DrawGates();
            foreach(var f in foes)
            {
                var pos=BoardPoint(f.Pos);
                Diamond(pos.x,pos.y,f.Boss?16:8,f.Boss?Lilac:Coral);
            }
            var player=BoardPoint(hero.position);
            foreach(var p in plots)
            {
                var v=BoardPoint(p.position);
                if(p.blocked)
                {
                    Diamond(v.x,v.y,16,Ink);
                    Text(v.x-16,v.y-15,32,"×",18,Coral,true);
                    continue;
                }
                var rect=new Rect(v.x-25,v.y-23,52,47);
                if((v-player).sqrMagnitude<30*30) player=v+new Vector2(22,-21);
                PlotPin(p,v,rect.Contains(Event.current.mousePosition));
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    sound.Play(Cue.Tap);
                    SelectPlot(p);
                }
            }
            Diamond(player.x,player.y,16,Ink);
            Diamond(player.x,player.y,11,Color.white);
            if(gate>=0) GateDetails(gate);
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color Ink=new(.035f,.07f,.13f,.95f), Gold=new(1,.79f,.39f), Mint=new(.45f,.96f,.86f);
        GUIStyle label, button;
        void Panel(float x,float y,float w,float h,Color c)
        {
            GUI.color=c; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=Color.white;
        }
        void Text(float x,float y,float width,string s,int size,Color c,bool centered=false)
        {
            label.fontSize=size; label.normal.textColor=c;
            label.alignment=centered?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            GUI.Label(new Rect(x,y,width,size+12),s,label);
        }
        bool Button(float x,float y,float w,string s)
        {
            Panel(x,y,w,48,new Color(.08f,.23f,.27f,.98f));
            Panel(x,y+46,w,2,Mint);
            if(new Rect(x,y,w,48).Contains(Event.current.mousePosition)) Panel(x,y,w,48,new Color(.3f,.9f,.8f,.17f));
            return GUI.Button(new Rect(x,y,w,48),s,button);
        }
        void Load(string scene){Time.timeScale=1; SceneManager.LoadScene(scene);}
        void OnGUI()
        {
            if(match==null) return;
            if(label==null)
            {
                label=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold};
                button=new GUIStyle(label){fontSize=19,alignment=TextAnchor.MiddleCenter};
                button.normal.textColor=Color.white;
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2),Quaternion.identity,one*scale);
            if(menu)
            {
                Panel(340,25,600,118,Ink);
                Text(340,34,600,"ASTRA  DEFENDERS",46,Gold,true);
                Text(340,95,600,"ВЫБЕРИТЕ ЗАЩИТНИКА",19,Mint,true);
                if(Button(250,537,320,"Рыцарь   /   меч")){choice=0; Load("Arena_01");}
                if(Button(710,537,320,"Маг   /   посох")){choice=1; Load("Arena_01");}
                if(Button(545,630,190,"Выход")) Application.Quit();
                return;
            }
            Panel(22,20,280,98,Ink);
            Text(40,26,250,$"Ядро   {Mathf.CeilToInt(match.core.Value)} / {rules.coreHP}",19,Mint);
            Panel(40,59,240,5,new Color(.2f,.3f,.34f)); Panel(40,59,240*match.core.Value/rules.coreHP,5,Mint);
            Text(40,71,250,hp.Alive?$"Герой   {Mathf.CeilToInt(hp.Value)} / {MaxHp}":$"Возрождение   {revive:0.0}",18,flash>0?Color.red:Color.white);
            Panel(429,20,422,83,Ink);
            Text(429,26,422,$"ВОЛНА  {match.wave+1} / {rules.counts.Length}     •     {directions[match.wave%3]}",20,Gold,true);
            Text(429,59,422,match.phase==Phase.Waiting?$"До атаки   {Mathf.CeilToInt(match.timer)} с"+(match.wave>0?"    [Пробел] начать":""):$"Врагов   {foes.Count}     В пути   {match.pending}",17,Color.white,true);
            Panel(1024,20,234,86,Ink);
            Text(1040,25,210,$"Золото   {match.gold}",19,Gold);
            if(healUntil>Time.time) {
                Panel(22,120,280,38,Ink);
                Text(40,123,250,$"+{lastHeal:0.#} здоровья",18,Mint);
            }
            Text(1040,60,210,talents.Capped?"Ур. 25   Максимум":$"Ур. {talents.Level}    Души {match.xp}/{talents.Cost}",17,Mint);
            // Radar projects onto the camera's horizontal axes.
            Panel(1082,122,176,176,Ink);
            void DotAt(Vector3 pos,Color c,float size)
            {
                var v=Quaternion.Euler(0,-yaw,0)*pos;
                Panel(1170+v.x*1.72f-size/2,210-v.z*1.72f-size/2,size,size,c);
            }
            foreach(var p in plots) DotAt(p.position,p.level==0?Color.gray:Gold,5);
            foreach(var orb in orbs) DotAt(orb.position,HealthColor,7);
            foreach(var f in foes) DotAt(f.Pos,new Color(1,.32f,.22f),6);
            DotAt(zero,Mint,10); DotAt(hero.position,Color.white,7);
            DotAt(routes[match.wave%3]*45,Gold,9);
            if(match.wave%3==2) DotAt(left*45,Gold,9);
            Panel(180,655,920,44,Ink);
            Text(180,660,920,$"WASD   движение      ЛКМ   удар      Shift   рывок {(dash>0?dash.ToString("0.0"):"")}      E   башня      Esc   пауза",17,Color.white,true);
            if(!Free && nearby!=null)
            {
                Panel(444,576,392,49,Ink);
                Text(444,581,392,nearby.level==0?"[ E ]    Построить башню":"[ E ]    Улучшить башню",20,Gold,true);
            }
            if(talents.Choosing) {ShowCards(); return;}
            if(match.Finished || paused)
            {
                Panel(378,185,524,340,Ink);
                Text(378,215,524,paused?"Пауза":match.phase==Phase.Victory?"Победа":"Ядро разрушено",36,Gold,true);
                Text(378,278,524,$"Волна {match.wave+1}     Побеждено {match.kills}",20,Color.white,true);
                if(Button(455,340,370,paused?"Продолжить":"Ещё раз"))
                {
                    if(paused){paused=false;Time.timeScale=1;CursorState();}
                    else Load("Arena_01");
                }
                if(Button(455,408,370,"Выбор героя")) Load("MainMenu");
            }
            else if(selected!=null)
            {
                Panel(340,160,600,389,Ink);
                int level=selected.level;
                Text(340,185,600,level==0?"Выберите стихию":names[selected.kind]+"   /   Уровень "+level,26,Gold,true);
                int row=0;
                for(int i=0;i<3;i++)
                {
                    if(level>0 && selected.kind!=i) continue;
                    var tiers=rules.Tower(i);
                    if(level>=tiers.Length){Text(340,261,600,"Максимальный уровень",20,Mint,true);break;}
                    var t=tiers[level];
                    GUI.enabled=match.gold>=t.cost;
                    var title=level==0?names[i]:"До ур. "+(level+1);
                    bool buy=Button(370,250+row++*65,540,$"{title}     •     {t.damage} урона     •     {t.range} м     •     {t.cost} зол.");
                    GUI.enabled=true;
                    if(match.gold<t.cost) Text(340,434,600,"Недостаточно золота",16,Gold,true);
                    if(buy && Build(selected,i,level)) { Close(); return; }
                }
                if(Button(515,476,250,"Закрыть   [Esc]")) Close();
            }
        }
        bool Build(Plot plot,int kind,int level)
        {
            if(!match.Buy(plot,kind,level)) return false;
            if(level==0)
            {
                var tower=Instantiate(turret,plot.position,Quaternion.identity);
                tower.transform.Find("Crystal").GetComponent<Renderer>().sharedMaterial=elements[kind];
            }
            return true;
        }
    }
}

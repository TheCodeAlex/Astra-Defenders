using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color Ink=new(.035f,.07f,.13f,.95f), Gold=new(1,.79f,.39f), Mint=new(.45f,.96f,.86f);
        GUIStyle label, button;
        static readonly Color Coral=new(1,.34f,.27f);
        string LaneNames()
        {
            string s="";
            foreach(int lane in match.Plan.lanes)
                s+=(s==""?"":" · ")+(match.Plan.lanes.Length>2?directions[lane].Substring(0,1):directions[lane]);
            return s;
        }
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
            Frame(x,y,w,48,Brass);
            Panel(x+8,y+5,w-16,38,Ocean);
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
            if(menu) {MenuArt();return;}
            BattleArt(scale);
            SkillStatus();
            if(talents.Choosing) {ShowCards(); return;}
            if(match.Finished || paused)
            {
                Frame(378,185,524,340,Brass);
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
                Frame(340,160,600,389,Brass);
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
                var gem=tower.transform.Find("Crystal");
                spires.Add(plot,gem);
                if(kind==1) gem.localScale=new Vector3(.68f,1.56f,.68f);
                if(kind==2) gem.localScale=new Vector3(.55f,1.25f,.82f);
                tower.transform.Find("Crystal").GetComponent<Renderer>().sharedMaterial=elements[kind];
            }
            else
            {
                var gem=spires[plot];
                var satellite=Instantiate(coin,gem.parent).transform;
                satellite.localScale=one*.32f;
                satellite.GetComponent<Renderer>().sharedMaterial=elements[kind];
                satellites.Add((gem.parent,satellite,level));
            }
            Shock(plot.position,.95f+plot.level*.3f,elements[kind]);
            return true;
        }
    }
}

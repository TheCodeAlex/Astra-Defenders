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
        readonly GUIContent measureText=new();
        void FitText(GUIStyle style,string text,float width,int size)
        {
            // Thaleah's caps occupy 7 of the 16 pixels in its em square.
            style.fontSize=Mathf.RoundToInt(size*1.55f);
            if(string.IsNullOrEmpty(text) || text.Length*style.fontSize*.67f<=width) return;
            measureText.text=text;
            float measured=style.CalcSize(measureText).x;
            if(measured>width)
                style.fontSize=Mathf.Max(1,Mathf.FloorToInt(style.fontSize*width/measured));
        }
        void Text(float x,float y,float width,string s,int size,Color c,bool centered=false)
        {
            FitText(label,s,width,size);
            label.normal.textColor=c;
            label.alignment=centered?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            GUI.Label(new Rect(x,y,width,size+12),s,label);
        }
        bool Button(float x,float y,float w,string s)
        {
            Frame(x,y,w,48,Brass);
            Panel(x+8,y+5,w-16,38,Ocean);
            if(new Rect(x,y,w,48).Contains(Event.current.mousePosition)) Panel(x,y,w,48,new Color(.3f,.9f,.8f,.17f));
            FitText(button,s,w-14,19);
            bool pressed=GUI.Button(new Rect(x,y,w,48),s,button);
            if(pressed) sound.Play(Cue.Tap);
            return pressed;
        }
        void Load(string scene)
        {
            CheckpointLoot();
            if(scene=="MainMenu") destination=null;
            if(account!=null && !saveError)
            {
                account.Pack(profiles,records);
                travellingAccount=account;
            }
            travelWallet=wallet;
            Time.timeScale=1;
            SceneManager.LoadScene(scene);
        }
        void OnGUI()
        {
            if(match==null) return;
            if(!captureUI || Event.current.type!=EventType.Repaint){DrawInterface();return;}
            var old=RenderTexture.active;
            GL.PushMatrix();
            try
            {
                view.Render();
                probeFrames++;
                RenderTexture.active=probeTarget;
                GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
                DrawInterface();
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active=old;
            }
        }
        void DrawInterface()
        {
            if(label==null)
            {
                label=new GUIStyle(GUI.skin.label){font=Resources.Load<Font>("ThaleahAstra"),
                    fontStyle=FontStyle.Normal,wordWrap=false,padding=new RectOffset()};
                button=new GUIStyle(label){fontSize=19,alignment=TextAnchor.MiddleCenter};
                button.normal.textColor=Color.white;
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2),Quaternion.identity,one*scale);
            var screenMatrix=GUI.matrix;
            DrawScreen(scale);
            GUI.matrix=screenMatrix;
            if(saveError)
            {
                Panel(287,681,706,37,Ink);
                Text(287,684,706,"Ошибка профиля. Запись отключена, прежние сохранения оставлены на диске.",15,Coral,true);
            }
            if((draft??prefs).showFPS)
            {
                int x=menu || planning || Configuring?0:20;
                Panel(x,0,86,18,Ink);
                Text(x,-3,86,fpsText,12,Mint,true);
            }
        }
        void DrawScreen(float scale)
        {
            if(bagsOpen){BagsArt();return;}
            if(treasury){TreasuryPanel();return;}
            if(Configuring) {OptionsArt();return;}
            if(workshop>=0) {OutfitArt();return;}
            if(inVillage) {VillageUI(scale);return;}
            if(menu) {MenuArt();return;}
            if(godPanel) {GodModePanel();return;}
            if(planning) {Board();return;}
            // The live HUD has no buttons. Skip IMGUI input and layout passes during combat.
            if(!Free && Event.current.type!=EventType.Repaint) return;
            CombatFeedback(scale);
            BattleArt(scale);
            if(talents.Choosing) {ShowCards(); return;}
            if(match.Finished) {Results();return;}
            if(paused)
            {
                PauseSkills();
                ReactionGuide();
                Frame(378,185,524,390,Brass);
                Text(378,215,524,"Пауза",36,Gold,true);
                Text(378,265,524,MapNames[(int)map],18,Mint,true);
                Text(378,295,524,$"Волна {match.wave+1}     Побеждено {match.kills}",17,Paper,true);
                if(Button(455,340,370,"Продолжить")){paused=false;Time.timeScale=1;CursorState();}
                if(Button(455,405,370,"Настройки")) OpenOptions();
                if(Button(455,470,370,match.Endless?"Завершить забег":"В деревню"))
                {
                    if(match.Endless) LeaveEndless();
                    else Load("MainMenu");
                }
                if(wallet.favorite!=Favorite.None)
                {
                    int pet=(int)wallet.favorite;
                    Text(383,531,514,PetName((Favorite)pet)+"  •  "+PetCollection.Benefit(wallet.favorite,wallet.pets.Level(wallet.favorite)),15,Mint,true);
                }
            }

        }
        bool Build(Plot plot,int kind,int level)
        {
            if(!match.Buy(plot,kind,level)) return false;
            sound.Play(Cue.Build);
            RaiseTower(plot);
            return true;
        }
    }
}

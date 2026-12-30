using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra
{
    public partial class Session
    {
        Preferences prefs,draft;
        Soundscape sound;
        readonly List<Vector2Int> sizes=new();
        float cameraRange,saveZoomAt,confirmUntil;
        bool isolated;
        InputAction wheel;
        void OnEnable()
        {
            if(menu) return;
            wheel=new InputAction("Camera zoom",InputActionType.PassThrough,"<Mouse>/scroll");
            wheel.performed+=OnWheel;
            wheel.Enable();
        }

        void OnWheel(InputAction.CallbackContext ctx)
        {
            if(prefs!=null && hp!=null && hp.Alive) Zoom(ctx.ReadValue<Vector2>().y);
        }
        int previousWidth,previousHeight;
        FullScreenMode previousMode;
        bool Configuring=>draft!=null;

        void InitOptions()
        {
            var args=System.Environment.GetCommandLineArgs();
            isolated=Application.isBatchMode || System.Array.IndexOf(args,"-astraSmoke")>=0 || System.Array.IndexOf(args,"-astraMix")>=0 ||
                     System.Array.IndexOf(args,"-astraLoad")>=0;
            prefs=isolated?new Preferences():Preferences.Read();
            cameraRange=prefs.zoom;
            // Unity can restore the old platform quality index (1, now Medium)
            // independently of the game's own preferences.
            bool saved=!isolated && PlayerPrefs.HasKey(Preferences.Key);
            if(!saved) prefs.quality=QualitySettings.GetQualityLevel();
            if(!saved && Application.platform==RuntimePlatform.WindowsPlayer)
                prefs.quality=QualitySettings.names.Length-1;
            if(isolated)
            {
                int arg=System.Array.IndexOf(args,"-astraQuality");
                if(arg>=0)
                {
                    int requested=arg+1<args.Length?System.Array.IndexOf(QualitySettings.names,args[arg+1]):-1;
                    if(requested<0){Debug.LogError("ASTRA invalid quality");Application.Quit(97);}
                    else prefs.quality=requested;
                }
            }
            if(prefs.quality!=QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(prefs.quality);
            if(saved && menu && prefs.width>0 && !Application.isEditor)
                Screen.SetResolution(prefs.width,prefs.height,Mode(prefs));
            sound=new Soundscape(gameObject,prefs);
        }

        static FullScreenMode Mode(Preferences p)=>p.fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
        void OpenOptions()
        {
            draft=prefs.Copy();
            previousWidth=Screen.width; previousHeight=Screen.height; previousMode=Screen.fullScreenMode;
            draft.width=previousWidth; draft.height=previousHeight;
            draft.fullscreen=Screen.fullScreen;
            draft.quality=QualitySettings.GetQualityLevel();
            sizes.Clear();
            void Add(int x,int y)
            {
                var item=new Vector2Int(x,y);
                if(!sizes.Contains(item)) sizes.Add(item);
            }
            Add(draft.width,draft.height);
            Add(1280,720);
            foreach(var r in Screen.resolutions)
                if(r.width>=1024 && r.height>=720) Add(r.width,r.height);
            if(Screen.currentResolution.width>=1600) Add(1600,900);
            if(Screen.currentResolution.width>=1920) Add(1920,1080);
            sizes.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
            confirmUntil=0;
            sound.SetMix(draft);
        }

        void RevertDisplay()
        {
            if(confirmUntil>0 && !Application.isEditor)
                Screen.SetResolution(previousWidth,previousHeight,previousMode);
            confirmUntil=0;
        }

        void CancelOptions()
        {
            RevertDisplay();
            draft=null;
            sound.SetMix(prefs);
            sound.Play(Cue.Tap);
        }

        void SaveOptions()
        {
            draft.Clamp();
            bool changed=draft.width!=previousWidth || draft.height!=previousHeight || draft.fullscreen!=Screen.fullScreen;
            if(changed && confirmUntil==0 && !Application.isEditor)
            {
                confirmUntil=Time.unscaledTime+12;
                Screen.SetResolution(draft.width,draft.height,Mode(draft));
                return;
            }
            confirmUntil=0;
            prefs=draft; draft=null;
            if(QualitySettings.GetQualityLevel()!=prefs.quality)
            {
                QualitySettings.SetQualityLevel(prefs.quality);
                ApplyLighting(activePlace);
            }
            if(!isolated) prefs.Write();
            saveZoomAt=0;
            sound.SetMix(prefs);
        }

        void SaveDistance()
        {
            if(saveZoomAt<=0 || prefs==null) return;
            saveZoomAt=0;
            if(!isolated) prefs.Write();
        }

        void Zoom(float wheel)
        {
            if(wheel==0 || Free || Configuring) return;
            prefs.zoom=Preferences.Scroll(prefs.zoom,wheel);
            saveZoomAt=Time.unscaledTime+1.15f;
        }

        int fpsFrames;
        float fpsWindow;
        string fpsText="— FPS";

        void LateUpdate()
        {
            if(sound==null) return;
            fpsWindow+=Time.unscaledDeltaTime;
            fpsFrames++;
            if(fpsWindow>=.5f)
            {
                fpsText=Mathf.RoundToInt(fpsFrames/fpsWindow)+" FPS";
                fpsWindow=0;fpsFrames=0;
            }
            UpdatePortraits();
            AimCrossbow();
            AnimateRunes();
            if(inVillage)
            {
                AnimateTown();
                if(Application.isFocused) CursorState();
            }
            FollowPet(Time.deltaTime);
            if(!menu) AnimateLoot();
            ClearHeroView();
            sound.Tick(match.phase,godPanel || paused || talents.Choosing,Time.unscaledDeltaTime);
            if(saveZoomAt>0 && Time.unscaledTime>=saveZoomAt) SaveDistance();
        }

        bool HandleOptions()
        {
            if(!Configuring) return false;
            if((Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
               (confirmUntil>0 && Time.unscaledTime>=confirmUntil)) CancelOptions();
            return true;
        }

        void Slider(float x,float y,string title,ref float value,float min=0,float max=1,bool meters=false)
        {
            var rect=new Rect(x-7,y+24,366,28);
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,rect);
            var type=e.GetTypeForControl(id);
            if(type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition))
                GUIUtility.hotControl=id;
            if(GUIUtility.hotControl==id)
            {
                if(type==EventType.MouseDown || type==EventType.MouseDrag)
                {
                    float v=Mathf.Lerp(min,max,(e.mousePosition.x-x)/352);
                    value=meters?Mathf.Round(v*2)/2:Mathf.Round(v*100)/100;
                    sound.SetMix(draft);e.Use();
                }
                else if(type==EventType.MouseUp)
                {
                    GUIUtility.hotControl=0;
                    sound.Play(title=="Эффекты"?Cue.Cast:Cue.Tap);
                    e.Use();
                }
            }
            Color c=GUIUtility.hotControl==id || rect.Contains(e.mousePosition)?Gold:Mint;
            Text(x,y,246,title,16,Paper);
            Text(x+273,y,92,meters?$"{value:0.#} м":$"{Mathf.RoundToInt(value*100)}%",16,c,true);
            float progress=Mathf.InverseLerp(min,max,value);
            Panel(x,y+36,352,5,new Color(.19f,.29f,.37f));
            Panel(x,y+36,352*progress,5,c);
            Diamond(x+352*progress,y+38,12,c);
        }

        int Cycle(float x,float y,string title,string display)
        {
            Text(x,y,156,title,15,Muted);
            Panel(x+150,y-4,212,37,Ocean);
            Text(x+177,y+1,158,display,15,Paper,true);
            int step=0;
            for(int i=0;i<2;i++)
            {
                float px=x+150+i*180;
                Rect box=new Rect(px,y-4,32,37);
                if(box.Contains(Event.current.mousePosition)) Panel(px,y-4,32,37,Brass);
                Text(px,y-3,32,i==0?"‹":"›",21,Gold,true);
                if(GUI.Button(box,GUIContent.none,GUIStyle.none)) step=i==0?-1:1;
            }
            if(step!=0) sound.Play(Cue.Tap);
            return step;
        }

        void OptionsArt()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.055f,.65f));
            if(confirmUntil>0)
            {
                Frame(370,230,540,236,Brass);
                Text(370,257,540,"Сохранить режим экрана?",24,Paper,true);
                Text(370,316,540,$"Возврат через {Mathf.CeilToInt(confirmUntil-Time.unscaledTime)} с",17,Gold,true);
                if(Button(402,381,225,"Вернуть")){CancelOptions();return;}
                if(Button(654,381,225,"Сохранить")) SaveOptions();
                return;
            }
            Frame(192,65,896,590,Brass);
            Text(192,86,896,"НАСТРОЙКИ",29,Paper,true);
            Diamond(477,106,10,Gold); Diamond(803,106,10,Gold);
            Panel(224,146,832,1,Brass);Panel(635,169,1,342,Brass);
            Text(237,164,335,"ЗВУК",16,Gold);
            Slider(237,212,"Общая громкость",ref draft.master);
            Slider(237,284,"Музыка",ref draft.music);
            Slider(237,356,"Эффекты",ref draft.effects);
            Slider(237,428,"Интерфейс",ref draft.ui);
            Text(678,164,335,"КАМЕРА",16,Gold);
            Slider(678,196,"Чувствительность мыши",ref draft.sensitivity,.25f,2.5f);
            Slider(678,250,"Расстояние",ref draft.zoom,Preferences.Near,Preferences.Far,true);
            Slider(678,304,"Тряска при ударах",ref draft.shake);
            Text(678,361,335,"ЭКРАН",16,Gold);
            int count=QualitySettings.names.Length;
            string qualityLabel=QualitySettings.names[draft.quality] switch {
                "Low"=>"Низкое","Medium"=>"Среднее","High"=>"Высокое","Ultra"=>"Ультра",
                _=>QualitySettings.names[draft.quality]};
            int q=Cycle(678,398,"Качество",qualityLabel);
            draft.quality=(draft.quality+count+q)%count;
            int index=sizes.IndexOf(new Vector2Int(draft.width,draft.height));
            int step=Cycle(678,441,"Разрешение",$"{draft.width} × {draft.height}");
            var res=sizes[(index+step+sizes.Count)%sizes.Count];
            draft.width=res.x;draft.height=res.y;
            if(Cycle(678,484,"Режим",draft.fullscreen?"Полный экран":"Окно")!=0) draft.fullscreen=!draft.fullscreen;
            Text(237,503,372,"Колесо мыши меняет дальность камеры.",15,Muted);
            Text(237,530,372,"Тряска выключена при значении 0%.",15,Muted);
            if(Cycle(678,527,"Счётчик FPS",draft.showFPS?"Включён":"Выключен")!=0)
                draft.showFPS=!draft.showFPS;
            if(Button(234,575,242,"По умолчанию"))
            {
                draft=new Preferences{width=1280,height=720,quality=count-1};
                sound.SetMix(draft);
            }
            if(Button(518,575,242,"Отмена   [Esc]")){CancelOptions();return;}
            if(Button(802,575,242,"Применить")) SaveOptions();
        }
    }
}

using System.Collections;
using System.IO;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    // Opt-in regression capture for local desktop builds.
    public partial class Session
    {
        static int step;
        int probeGate=-1;
        RenderTexture probeTarget;
        int probeFrames,labelsDrawn;
        Plot StartPad=>plots[match.Plan.lanes[0]*3];
        void Awake()
        {
            var args=System.Environment.GetCommandLineArgs();
            if(System.Array.IndexOf(args,"-astraOffscreen")>=0 &&
               (System.Array.IndexOf(args,"-astraLoad")>=0 || System.Array.IndexOf(args,"-astraSmoke")>=0))
            {
                // A hidden window can have no swap chain. Render the world camera
                // independently of the desktop. Smoke also redirects IMGUI repaints.
                probeTarget=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
                view.targetTexture=probeTarget;
                view.enabled=false;
                if(System.Array.IndexOf(args,"-astraSmoke")>=0 || System.Array.IndexOf(args,"-astraHud")>=0) captureUI=true;
                else StartCoroutine(RenderProbe());
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraMix")>=0)
                StartCoroutine(MixCheck());
            else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraLoad")>=0)
            {
                Application.runInBackground=true;
                InputSystem.onEvent-=IgnoreDesktopInput;
                InputSystem.onEvent+=IgnoreDesktopInput;
                StartCoroutine(LoadProbe());
            }
            else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraSmoke")>=0)
            {
                Application.runInBackground=true;
                // This opt-in test uses virtual devices, even when the editor takes focus.
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.onEvent-=IgnoreDesktopInput;
                InputSystem.onEvent+=IgnoreDesktopInput;
                StartCoroutine(Probe());
            }
        }

        // Test-only process: physical desktop input must not rotate the camera or change a combo.
        static void IgnoreDesktopInput(InputEventPtr input,InputDevice device)
        {
            if(device!=null && device.native && (device is Mouse || device is Keyboard) &&
               (input.IsA<StateEvent>() || input.IsA<DeltaStateEvent>())) input.handled=true;
        }

        bool captureUI;
        static int campaignProbe;
        IEnumerator RenderProbe()
        {
            var end=new WaitForEndOfFrame();
            while(probeTarget)
            {
                yield return end;
                view.Render();
                probeFrames++;
            }
        }

        IEnumerator Capture(string name,float wait=.8f)
        {
            yield return new WaitForSecondsRealtime(wait);
            yield return new WaitForEndOfFrame();
            Texture2D tex;
            if(probeTarget)
            {
                var previous=RenderTexture.active;
                RenderTexture.active=probeTarget;
                tex=new Texture2D(probeTarget.width,probeTarget.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
                RenderTexture.active=previous;
            }
            else tex=ScreenCapture.CaptureScreenshotAsTexture();
            if(!tex){Application.Quit(95);yield break;}
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..",name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }

        // Opt-in stress run in the actual player. Refill dead enemies outside normal spawn logic.
        IEnumerator LoadProbe()
        {
            yield return null;
            var args=System.Environment.GetCommandLineArgs();
            int arenaArg=System.Array.IndexOf(args,"-astraArena");
            int durationArg=System.Array.IndexOf(args,"-astraSeconds");
            int duration=5;
            if(durationArg>=0 && (durationArg+1>=args.Length || !int.TryParse(args[durationArg+1],out duration)
                || duration<5 || duration>300)){Application.Quit(19);yield break;}
            if(menu)
            {
                if(captureUI) yield return StartDisplayProbe();
                if(arenaArg>=0 && arenaArg+1<args.Length && args[arenaArg+1]=="Village")
                {
                    yield return VillageProbe(duration);
                    yield break;
                }
                choice=1;
                map=Battlefield.Forest;
                if(arenaArg>=0 && (arenaArg+1>=args.Length || !System.Enum.TryParse(args[arenaArg+1],true,out map)
                    || !System.Enum.IsDefined(typeof(Battlefield),map))){Application.Quit(19);yield break;}
                Load("Arena_01");yield break;
            }
            Random.InitState(41);
            System.Array.Copy(WavePlan.Create(rules.waves,41),match.plans,match.plans.Length);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            match.wave=18; match.gold=8880;
            for(int i=0;i<plots.Count;i++)
                for(int rank=0;rank<5;rank++)
                    if(!Build(plots[i],i%3,rank)){Application.Quit(16);yield break;}
            talents.ranks[(int)Talent.Meteor]=4;
            talents.ranks[(int)Talent.Orbit]=4;
            talents.ranks[(int)Talent.Volley]=4;
            talents.ranks[(int)Talent.Spark]=4;
            match.StartWave(); match.timer=duration+30;
            // The synthetic stream never runs out of attackers. Keep the scene alive
            // for the whole measurement, independently of arena damage scaling.
            coreImmortal=true;
            hero.position=forward*6; yaw=180; pitch=34;
            immune=duration+30;
            int serial=0;
            var times=new System.Collections.Generic.List<float>(duration*300);
            // The first player render can include shader and level initialization.
            yield return null;
            float start=Time.realtimeSinceStartup;
            bool measuring=false;
            while(!measuring || Time.realtimeSinceStartup-start<duration)
            {
                if(talents.Choosing) Pick(0);
                if(match.Finished){Application.Quit(17);yield break;}
                while(foes.Count<80)
                {
                    int lane=serial%4;
                    var foe=CreateEnemy((Breed)(serial%5),lane,serial%3-1);
                    foe.body.position=routes[lane]*(12+(serial/4)%20)+Cross(routes[lane],up)*foe.offset*1.6f;
                    serial++;
                }
                BeginAttack();
                if(!measuring && Time.realtimeSinceStartup-start>=1)
                {
                    measuring=true;
                    start=Time.realtimeSinceStartup;
                }
                yield return null;
                if(measuring) times.Add(Time.unscaledDeltaTime);
            }
            if(!ReportLoad(times,map.ToString(),$"towers={spires.Count} target=80 kills={match.kills} pickups={pickupCount} piles={loot.Count} orbs={orbs.Count}")) yield break;
            // Exercise the same HUD at the load-test window scale, after the FPS sample.
            testUltimate=true;
            dash=rules.dashDelay*.35f;
            ultimateLeft=UltimatePeriod*.65f;
            yield return Capture(arenaArg<0?"Stress":"Stress"+map,.04f);
            Application.Quit(0);
        }

        IEnumerator VillageProbe(int duration)
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            EnterVillage();
            var times=new System.Collections.Generic.List<float>(duration*300);
            // A cold first render can exceed the warm-up interval. Start the
            // orbit only once that frame and the warm-up have both finished.
            yield return null;
            yield return new WaitForSecondsRealtime(1);
            float start=Time.realtimeSinceStartup;
            float elapsed=0;
            while(elapsed<duration)
            {
                float t=elapsed/duration;
                azimuth=t*360;
                tilt=25+10*Mathf.Sin(2*Mathf.PI*t);
                townZoom=1.1f-.1f*Mathf.Cos(2*Mathf.PI*t);
                yield return null;
                times.Add(Time.unscaledDeltaTime);
                elapsed=Time.realtimeSinceStartup-start;
            }
            if(!ReportLoad(times,"Village",$"fixtures={townLights.Count} orbit=360")) yield break;
            azimuth=0;tilt=25;townZoom=1;
            VillageCamera();
            yield return Capture("StressVillage",.1f);
            Application.Quit(0);
        }

        bool ReportLoad(System.Collections.Generic.List<float> times,string arena,string workload)
        {
            if(times.Count==0){Application.Quit(18);return false;}
            if(probeTarget && probeFrames<times.Count){Application.Quit(96);return false;}
            Debug.Log($"ASTRA_HUD_LOAD included={captureUI} repaints={probeFrames} measured={times.Count}");
            // Defer all logging and percentile sorting until sampling is over.
            {
                int begin=0;
                float span=0;
                for(int i=0;i<times.Count;i++)
                {
                    span+=times[i];
                    if(span<15 && i+1<times.Count) continue;
                    if(span>=1)
                    {
                        var slice=times.GetRange(begin,i+1-begin);
                        slice.Sort();
                        Debug.Log($"ASTRA_WINDOW arena={arena} seconds={span:F2} frames={slice.Count} fps={slice.Count/span:F1} p99ms={1000*slice[(int)(.99f*slice.Count)]:F1} maxms={1000*slice[slice.Count-1]:F1}");
                    }
                    begin=i+1;
                    span=0;
                }
            }
            times.Sort();
            float total=0;
            int overBudget=0;
            foreach(float dt in times){total+=dt;if(dt>1f/60) overBudget++;}
            Debug.Log($"ASTRA_LOAD {Screen.width}x{Screen.height} gpu={SystemInfo.graphicsDeviceName} {workload} frames={times.Count} fps={times.Count/total:F1} p95ms={1000*times[(int)(.95f*times.Count)]:F1} arena={arena} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} seconds={total:F2} over16ms67={overBudget} p99ms={1000*times[(int)(.99f*times.Count)]:F1}");
            return true;
        }

        IEnumerator CheckFriends()
        {
            var start=hero.position;
            float oldYaw=yaw,oldPitch=pitch,oldTimer=match.timer,oldScore=match.dealt;
            var oldRotation=hero.rotation;
            yaw=0;pitch=18;
            hero.SetPositionAndRotation(forward*18+left*4,Quaternion.identity);
            ally.SetPositionAndRotation(hero.position+left*1.68f+back*.72f,hero.rotation);
            foreach(var kind in new[]{Favorite.Kit,Favorite.Owl,Favorite.Bear})
            {
                profile.favorite=kind;
                hp=new Health(MaxHp);
                yield return Capture("Friend"+kind,.84f);
                if(petKind!=kind || !petRoot || !petRoot.gameObject.activeSelf || !limbs[0])
                {Application.Quit(92);yield break;}
            }
            profile.favorite=Favorite.Kit;
            hp=new Health(MaxHp);
            yield return null;
            var enemy=CreateEnemy(Breed.Spore,0,0);
            enemy.body.position=ally.position+right*5.2f+forward*4;
            match.phase=Phase.Fighting;
            Time.timeScale=.34f;
            yield return Capture("IvaAim",.23f);
            if(match.dealt!=oldScore || allyTarget!=enemy){Application.Quit(93);yield break;}
            float deadline=Time.realtimeSinceStartup+2;
            while(match.dealt==oldScore && Time.realtimeSinceStartup<deadline) yield return null;
            yield return Capture("IvaFire",.01f);
            if(match.dealt!=oldScore+allyStats.damage || allyTarget!=null)
            {Application.Quit(94);yield break;}
            Debug.Log("ASTRA_FRIENDS_OK");
            Time.timeScale=1;
            foes.Remove(enemy);
            Destroy(enemy.body.gameObject);
            match.phase=Phase.Waiting;match.timer=oldTimer;match.dealt=oldScore;
            profile.favorite=wallet.favorite;
            yaw=oldYaw;pitch=oldPitch;
            hero.SetPositionAndRotation(start,oldRotation);
        }

        IEnumerator StartDisplayProbe()
        {
            // Some hidden windows only issue IMGUI repaints after the first mode switch.
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.55f);
            Debug.Log($"ASTRA_DISPLAY small={Screen.width}x{Screen.height}");
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.55f);
            Debug.Log($"ASTRA_DISPLAY full={Screen.width}x{Screen.height}");
        }

        IEnumerator Probe()
        {
            yield return null;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraBalance")>=0)
            {
                yield return BalanceProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraElements")>=0)
            {
                yield return ElementProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraGardener")>=0)
            {
                yield return GardenerProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraElissa")>=0)
            {
                yield return ElissaProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraDrake")>=0)
            {
                yield return DrakeProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraAcademy")>=0)
            {
                yield return AcademyProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraSmith")>=0)
            {
                yield return SmithProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraGarden")>=0)
            {
                yield return GardenProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraYard")>=0)
            {
                yield return YardProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraMarket")>=0)
            {
                yield return MarketProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraBags")>=0)
            {
                yield return InventoryProbe();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraEndless")>=0)
            {
                yield return EndlessProbe();
                yield break;
            }
            if(campaignProbe==0 && menu &&
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraChapter")>=0)
            {
                if(captureUI) yield return StartDisplayProbe();
                EnterVillage();
                Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
                campaignProbe=1;
            }
            if(campaignProbe>0)
            {
                yield return CampaignProbe();
                yield break;
            }
            if(menu)
            {
                if(captureUI) yield return StartDisplayProbe();
                yield return new WaitForSecondsRealtime(3);
                yield return Capture("Welcome");
                yield return Capture("Crest",.57f);
                foreach(var part in champions[1].GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    Debug.Log($"ASTRA_HAT {part.name} {part.sharedMesh.name} {part.enabled}");
                EnterVillage();
                yield return Capture("Village",.6f);
                azimuth=180;tilt=18;townZoom=.8f;
                VillageCamera();
                yield return Capture("TownSouth",.35f);
                azimuth=134;tilt=36;townZoom=1.36f;
                VillageCamera();
                yield return Capture("TownOrbit",.45f);
                azimuth=0;tilt=25;townZoom=1;
                traveller.position=Centre+Stops[4]+back*1.62f;
                VillageCamera();Interact();
                if(!ChooseFavorite(Favorite.Kit)){Application.Quit(85);yield break;}
                yield return Capture("Zoologist",.7f);
                if(!petRoot || !petRoot.gameObject.activeSelf || !showingPet || petKind!=Favorite.Kit){Application.Quit(91);yield break;}
                if(!ChooseFavorite(Favorite.None)){Application.Quit(86);yield break;}
                visiting=-1;
                yield return null;
                traveller.position=Centre+Stops[1]+back*1.6f;
                VillageCamera();
                yield return Capture("SchoolRoad",.4f);
                Interact();
                yield return Capture("School",.4f);
                if(visiting!=1){Application.Quit(80);yield break;}
                visiting=-1;
                traveller.position=Centre+Stops[2]+back*1.6f;
                VillageCamera();
                wallet.gold=350;
                Interact();
                yield return Capture("Smith",.35f);
                if(visiting!=2){Application.Quit(81);yield break;}
                visiting=-1;
                traveller.position=Centre+Stops[3]+back*1.45f;
                VillageCamera();Interact();
                yield return Capture("Recruit",.35f);
                if(visiting!=3 || !Purchase()){Application.Quit(82);yield break;}
                visiting=-1;
                traveller.position=Centre+forward*4.3f;
                VillageCamera();
                yield return Capture("NorthSquare",.4f);
                traveller.position=Centre+back*3.1f;
                VillageCamera();
                yield return Capture("VillageGate",.4f);
                Interact();
                if(!choosingHero){Application.Quit(83);yield break;}
                Debug.Log("ASTRA_VILLAGE_OK");
                yield return Capture("Selection",.25f);
                classicTab=true;
                yield return Capture("Classic",.25f);
                classicTab=false;
                SetWorkshop(0);
                yield return Capture("EmptyGear",.23f);
                SetWorkshop(-1);
                ShowHero(2);
                if(!champions[2].activeSelf || champions[0].activeSelf){Application.Quit(45);yield break;}
                SelectHero(3);
                map=Battlefield.Pass;
                yield return Capture("Frontiers",.55f);
                SetWorkshop(2);
                Equip(2,2);
                skillsTab=true;
                yield return Capture("BarbarianGear",.22f);
                if(profiles[2].ExtraHP!=20 || profiles[3].ExtraHP!=0){Application.Quit(43);yield break;}
                SetWorkshop(3);
                for(int i=0;i<5;i++) profiles[3].Win(500);
                Equip(3,1);Equip(3,3);Equip(3,5);
                for(int id=0;id<4;id++)
                {
                    SetWorkshop(id);
                    for(int slot=0;slot<3;slot++)
                    for(int q=0;q<3;q++)
                    {
                        var item=new Spoil(id,slot,q);
                        profiles[id].Gain(item);
                        if(q==2) profiles[id].Gain(item);
                        if(!WearLoot(item)){Application.Quit(54);yield break;}
                    }
                    yield return Capture("Loot"+id,.25f);
                }
                yield return Capture("RangerGear",.28f);
                TurnHero(155);
                yield return Capture("RangerBack",.28f);
                SetWorkshop(-1);
                ShowHero(0);ShowHero(1);
                map=Battlefield.Forest;
                SetWorkshop(0);
                Equip(0,0);Equip(0,2);Equip(0,4);
                yield return Capture("KnightGear",.28f);
                if(profiles[1].ExtraHP!=30 || profiles[0].ExtraHP!=50){Application.Quit(36);yield break;}
                SetWorkshop(1);
                for(int i=0;i<5;i++) profiles[1].Win(500);
                Equip(1,1);Equip(1,3);Equip(1,5);
                skillsTab=true;
                yield return Capture("MageGear",.28f);
                SetWorkshop(-1);
                Debug.Log("ASTRA_GEAR_OK");
                OpenOptions();
                draft.showFPS=true;
                yield return Capture("Settings",.4f);
                var samples=new float[2048];
                float signal=0;
                for(int i=0;i<12;i++)
                {
                    AudioListener.GetOutputData(samples,0);
                    foreach(float sample in samples) signal=Mathf.Max(signal,Mathf.Abs(sample));
                    yield return new WaitForSecondsRealtime(.045f);
                }
                Debug.Log($"ASTRA_AUDIO ready={sound.Ready} peak={signal:F5} quality={QualitySettings.names.Length}");
                if(!sound.Ready || QualitySettings.names.Length<2){Application.Quit(19);yield break;}
                draft.master=0; sound.SetMix(draft);
                foreach(var src in GetComponents<AudioSource>())
                    if(src.volume>0){Application.Quit(20);yield break;}
                yield return new WaitForSecondsRealtime(.3f);
                AudioListener.GetOutputData(samples,0);
                float mute=0;
                foreach(float sample in samples) mute=Mathf.Max(mute,Mathf.Abs(sample));
                CancelOptions();
                yield return new WaitForSecondsRealtime(.3f);
                AudioListener.GetOutputData(samples,0);
                float resumed=0;
                foreach(float sample in samples) resumed=Mathf.Max(resumed,Mathf.Abs(sample));
                Debug.Log($"ASTRA_OUTPUT muted={mute:F6} resumed={resumed:F6} dsp={AudioSettings.dspTime} volume={AudioListener.volume}");
                OpenOptions();
                int originalWidth=Screen.width;
                draft.width=originalWidth==1280?1024:1280;
                draft.height=720;
                draft.fullscreen=false;
                SaveOptions();
                yield return new WaitForSecondsRealtime(.55f);
                // A hidden swap chain may keep its original desktop dimensions.
                // Still exercise confirmation and cancellation, and mark the gap.
                if(confirmUntil<=0 || (!probeTarget && Screen.width==originalWidth)){Application.Quit(26);yield break;}
                if(probeTarget && Screen.width==originalWidth) Debug.Log("ASTRA_SKIP_WINDOW_RESIZE hidden");
                CancelOptions();
                yield return new WaitForSecondsRealtime(.55f);
                if(confirmUntil!=0 || Configuring || Screen.width!=originalWidth){Application.Quit(27);yield break;}
                Debug.Log("ASTRA_ROLLBACK_OK");
                int originalQuality=QualitySettings.GetQualityLevel();
                var levels=QualitySettings.names;
                for(int offset=1;offset<=levels.Length;offset++)
                {
                    int level=(originalQuality+offset)%levels.Length;
                    OpenOptions();
                    draft.quality=level;
                    SaveOptions();
                    yield return new WaitForSecondsRealtime(.4f);
                    if(QualitySettings.GetQualityLevel()!=level || activeQuality!=level || prefs.quality!=level)
                    {Application.Quit(28);yield break;}
                    yield return Capture("Quality"+levels[level],.1f);
                }
                Debug.Log("ASTRA_QUALITY_OK quality="+levels[originalQuality]);
                // The showcase fills both the hero inventory and the vault. Reset them together.
                if(!isolated) throw new System.InvalidOperationException("Expected an isolated smoke profile");
                for(int i=0;i<profiles.Length;i++) profiles[i]=new HeroProfile(i);
                account.progress=new CampaignProgress();
                account.progress.EnableInventory(profiles,book);
                SelectHero(0);
                StartSelected();
                yield break;
            }
            if(plots.Count!=12 || !animator || !animator.isHuman || !animator.runtimeAnimatorController || Distance(hero.position,StartPad.position)>rules.interact)
            {
                Debug.LogError("ASTRA invalid scene or rig "+choice);
                Application.Quit(2);
                yield break;
            }
            if(choice>=2)
            {
                yield return FrontierPreview();
                yield break;
            }
            if(step==2)
            {
                yield return MonsterPreview();
                yield break;
            }
            if(choice==0)
            {
                if(!ally || saveError){Application.Quit(84);yield break;}
                yield return Capture("Companion",.62f);
                yield return CheckFriends();
                // The existing solo attack and kill-count checks need a solo arena.
                Destroy(ally.gameObject);
                ally=null;
                yield return null;
                Debug.Log("ASTRA_CONTRACT_OK");
            }
            if(choice==0)
            {
                Vector3 saved=hero.position;
                float savedYaw=yaw,savedPitch=pitch;
                hero.position=forward*11+right*8;
                yaw=190;pitch=5;
                yield return Capture("Meridian",.53f);
                hero.position=forward*17;
                yaw=0;pitch=36;
                // Waiting phase keeps AI timers still while the animator plays the telegraphed attack.
                var duelist=CreateEnemy(Breed.Elite,0,0);
                duelist.body.SetPositionAndRotation(hero.position+new Vector3(1.23f,0,.76f),
                    Quaternion.LookRotation(new Vector3(-1.23f,0,-.76f)));
                TickEnemies(.01f);
                TickEnemies(.13f);
                yield return Capture("Windup",.15f);
                if(!strikeInk.shader.isSupported || warningCount!=1 || float.IsInfinity(attackETA))
                {Application.Quit(89);yield break;}
                foes.Remove(duelist);Destroy(duelist.body.gameObject);
                var bow=CreateEnemy(Breed.Archer,0,0);
                bow.body.SetPositionAndRotation(hero.position+new Vector3(-2,0,5),Quaternion.LookRotation(new Vector3(2,0,-5)));
                TickEnemies(.01f);
                TickEnemies(.18f);
                hero.position+=right*1.65f;
                yield return Capture("Evade",.19f);
                if(!float.IsInfinity(attackETA) || warningCount!=1 || !bow.aimHero)
                {Application.Quit(90);yield break;}
                foes.Remove(bow);Destroy(bow.body.gameObject);
                Debug.Log("ASTRA_STRIKES_OK");
                hero.position=saved;yaw=savedYaw;pitch=savedPitch;
            }
            yield return Capture(choice==0?"Knight":"Mage");
            if(choice==0)
            {
                var testMouse=InputSystem.AddDevice<Mouse>();
                InputSystem.QueueStateEvent(testMouse,new MouseState{scroll=new Vector2(0,-120)});
                yield return null;
                yield return null;
                Debug.Log($"ASTRA_WHEEL distance={prefs.zoom}");
                if(Mathf.Abs(prefs.zoom-9.5f)>.01f){Application.Quit(29);yield break;}
                for(int i=0;i<12;i++)
                {
                    InputSystem.QueueStateEvent(testMouse,new MouseState{scroll=new Vector2(0,-120)});
                    yield return null;
                }
                yield return Capture("Wide",.85f);
                if(!transform.Find("Wind meadow 0").GetComponent<Renderer>().sharedMaterial.shader.isSupported)
                {Application.Quit(98);yield break;}
                yield return Capture("Wind",.57f);
                var previousSpot=hero.position;
                hero.position=new Vector3(16,0,13);
                yield return Capture("Spring",.65f);
                hero.position=previousSpot;
                if(cameraRange<19.9f){Application.Quit(21);yield break;}
                for(int i=0;i<12;i++)
                {
                    InputSystem.QueueStateEvent(testMouse,new MouseState{scroll=new Vector2(0,120)});
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(.8f);
                if(cameraRange>8.6f){Application.Quit(22);yield break;}
                InputSystem.RemoveDevice(testMouse);
                Debug.Log("ASTRA_ZOOM_OK");
                yield return ProjectilePreview();
                yield return CheckMotion();
                paused=true;Time.timeScale=0;CursorState();
                yield return Capture("Pause",.2f);
                OpenOptions();
                draft.sensitivity=1.4f;
                SaveOptions();
                if(!paused || Time.timeScale!=0 || prefs.sensitivity!=1.4f){Application.Quit(23);yield break;}
                paused=false;Time.timeScale=1;CursorState();
                BeginPlanning();
                yield return Capture("Board",.25f);
                var previous=RenderTexture.active;
                RenderTexture.active=towerAtlas;
                var ranks=new Texture2D(towerAtlas.width,towerAtlas.height,TextureFormat.RGB24,false);
                ranks.ReadPixels(new Rect(0,0,ranks.width,ranks.height),0,0);
                RenderTexture.active=previous;
                File.WriteAllBytes(Path.Combine(Application.dataPath,"..","TowerRanks.png"),ranks.EncodeToPNG());
                Destroy(ranks);
                SelectPlot(StartPad);
                preview=1;
                yield return Capture("BuildRange",.45f);
                if(!rangeCircle || !rangeCircle.gameObject.activeSelf){Application.Quit(12);yield break;}
                Close();
                yield return null;
                hp.Hit(30);
                var start=hero.position;
                var point=start+hero.forward*3.4f+hero.right*2;
                Drop(point,0f);
                yield return Capture("HealthOrb");
                yield return null;
                hero.position=point;
                UpdateLoot(false,1f);
                hero.position=start;
                if(orbs.Count!=0 || hp.Value!=80 || match.core.Value!=rules.coreHP)
                {
                    Debug.LogError("ASTRA orb failed");
                    Application.Quit(6); yield break;
                }
                yield return Capture("Harvest",.32f);
                if(savedOrbs.Count!=1 || gainCoins<=0 || gainSouls<=0){Application.Quit(88);yield break;}
                Debug.Log("ASTRA_ORB_OK");
            }
            if(!Build(StartPad,choice,0)) { Application.Quit(3); yield break; }
            if(choice==0)
            {
                BeginPlanning();
                SelectPlot(StartPad);
                yield return Capture("Upgrade",.45f);
                Close();
            }
            hero.position=routes[match.Plan.lanes[0]]*10;
            Time.timeScale=6;
            yield return new WaitForSeconds(12);
            if(sound.Blend<.9f){Application.Quit(24);yield break;}
            Debug.Log("ASTRA_MUSIC_OK");
            var mixSamples=new float[1024];
            AudioListener.GetOutputData(mixSamples,0);
            yield return new WaitForSecondsRealtime(.2f);
            AudioListener.GetOutputData(mixSamples,0);
            float peak=0;
            foreach(float sample in mixSamples) peak=Mathf.Max(peak,Mathf.Abs(sample));
            Debug.Log($"ASTRA_FIGHT_OUTPUT peak={peak:F5}");
            Debug.Log($"ASTRA hero={choice} foes={foes.Count} kills={match.kills} pending={match.pending}");
            if(foes.Count+match.kills==0) {Application.Quit(4); yield break;}
            if(step++==0)
            {
                Time.timeScale=1;
                profile.Win(500);profile.Win(500);
                if(!ActivateUltimate() || !wardSkin.shader.isSupported || shieldLeft<=0)
                {Application.Quit(38);yield break;}
                yield return Capture("DawnShield",.37f);
                if(!emblems || !sweep || !sweep.shader.isSupported){Application.Quit(56);yield break;}
                // Deterministic mid-sweep for both clocks in the isolated desktop probe.
                dash=rules.dashDelay*.5f;
                ultimateLeft=UltimatePeriod*.25f;
                prefs.showFPS=true;
                EnemyShot(hero.position+hero.forward*7+up*1.6f,hero.position+hero.forward*2+up,1,true);
                yield return Capture("Cooldowns",.10f);
                dash=ultimateLeft=.05f;
                yield return Capture("Ready",.18f);
                if(dash>0 || ultimateLeft>0 || Time.time-dashReadyAt>.42f || Time.time-ultimateReadyAt>.42f)
                {Application.Quit(57);yield break;}
                Debug.Log("ASTRA_HUD_OK");
                choice=1; Load("Arena_01");yield break;
            }
            Time.timeScale=1;
            BeginAttack();
            if(!windingUp || bolts.Count>0) {Application.Quit(9); yield break;}
            yield return new WaitForSeconds(.23f);
            if(windingUp || !animator.GetCurrentAnimatorStateInfo(0).IsName("Cast")) {Application.Quit(10); yield break;}
            Debug.Log("ASTRA_CAST_OK");
            yield return Capture("Battle");
            match.xp=45;
            CheckLevel();
            yield return Capture("Cards");
            Pick(2);
            Pick(3);
            if(Time.timeScale!=1 || talents.Level!=3) {Application.Quit(5); yield break;}
            if(profile.Level!=1 || profile.Unlocked || ActivateUltimate()) {Application.Quit(39);yield break;}
            Debug.Log("ASTRA_ROUND_ONLY_OK");
            match.wave=19;
            match.phase=Phase.Victory;
            FinishRun();
            if(profile.victories!=1 || awardedXP<=0 || awardedItem==null ||
                awardedItem.stored!=(prize.hero!=owner) || profiles[prize.hero].Copies(prize)+account.progress.Stored(prize)!=1)
            {Application.Quit(55);yield break;}
            yield return Capture("VictoryLoot",.38f);
            Debug.Log("ASTRA_LOOT_OK");
            Load("Arena_01");
        }

        IEnumerator ProjectilePreview()
        {
            if(!elementSkin[0].shader.isSupported) {Application.Quit(37);yield break;}
            var samples=new Transform[3];
            for(int i=0;i<3;i++)
            {
                float half=5*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
                var plane=view.transform.TransformPoint(new Vector3((-.48f+i*.5f)*half*view.aspect,half*.06f,5));
                samples[i]=MagicOrb(plane,Quaternion.LookRotation(view.transform.right),i,.75f);
            }
            yield return null;
            foreach(var sample in samples)
                Debug.Log($"ASTRA_PROJECTILE position={view.transform.InverseTransformPoint(sample.position)} active={sample.gameObject.activeInHierarchy} aspect={view.aspect}");
            yield return Capture("Elements",.25f);
            foreach(var sample in samples) Destroy(sample.gameObject);
            if(!fieldSkins[0].shader.isSupported){Application.Quit(58);yield break;}
            var oldPitch=pitch;
            pitch=38;
            for(int i=0;i<3;i++)
                Shock(hero.position+hero.forward*4.6f+hero.right*(i-1)*3.8f,1.8f,elements[i]);
            yield return Capture("Impacts",.13f);
            pitch=oldPitch;
            Debug.Log("ASTRA_ELEMENTS_OK");
        }

        IEnumerator CheckMotion()
        {
            var start=hero.position;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,Key.D));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitForSeconds(.10f);
            if(!animator.GetCurrentAnimatorStateInfo(0).IsName("DodgeRight"))
            {Application.Quit(32);yield break;}
            yield return Capture("Dash",.025f);
            yield return new WaitForSeconds(.22f);
            InputSystem.RemoveDevice(keyboard);
            if(Mathf.Abs(Distance(start,hero.position)-rules.dash)>.05f)
            {Application.Quit(33);yield break;}
            BeginAttack();
            yield return new WaitForSeconds(.21f);
            if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
            {Application.Quit(34);yield break;}
            yield return new WaitForSeconds(.55f);
            BeginAttack();
            yield return Capture("Combo",.22f);
            if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Diagonal"))
            {Application.Quit(35);yield break;}
            hero.position=start;
            dash=0;
            yield return new WaitForSeconds(.53f);
            Debug.Log("ASTRA_DODGE_COMBO_OK");
        }

        IEnumerator MonsterPreview()
        {
            // Fixed positions only in the opt-in capture to compare rigs and URP materials.
            match.wave=19;
            BeginPlanning();
            yield return Capture("BossRoads",.24f);
            probeGate=match.Plan.bossLane;
            yield return Capture("GateDetail",.08f);
            probeGate=-1;
            int total=0;
            for(int i=0;i<4;i++) total+=incoming[i];
            if(total!=match.Plan.queue.Length || remainingByBreed[match.Plan.bossLane,(int)Breed.Boss]!=1)
            {Application.Quit(59);yield break;}
            Close();
            Debug.Log("ASTRA_ROADS_OK");
            match.StartWave();
            match.timer=15;
            hero.position=forward*15;
            yaw=0; pitch=17;
            float[] x={-4.1f,3.8f,-6.8f,6.6f,-3.9f,.6f};
            float[] z={23,24,26,26,30,28};
            for(int i=0;i<6;i++)
            {
                var f=CreateEnemy((Breed)i,0,0);
                f.body.position=new Vector3(x[i],0,z[i]);
            }
            yield return null;
            if(!Resources.Load<Shader>("Glade").isSupported || !portals[match.Plan.bossLane].enabled)
            {Application.Quit(31);yield break;}
            Debug.Log("ASTRA_GATE_OK");
            yield return Capture("Monsters");
            // Prime the rolling audio buffers before the transient and isolate the cue in this test.
            var voice=sound.Voice(Cue.Critical);
            var sources=GetComponents<AudioSource>();
            foreach(var source in sources) if(source!=voice) source.mute=true;
            var samples=new float[2048];
            voice.GetOutputData(samples,0);
            AudioListener.GetOutputData(samples,0);
            yield return new WaitForSecondsRealtime(.18f);
            float peak=0,output=0;
            HeroImpact(foes[0],talents.RollAttack(rules,0));
            Hurt(foes[1],20);
            float started=Time.realtimeSinceStartup;
            bool captured=false;
            while(Time.realtimeSinceStartup-started<.38f)
            {
                yield return null;
                voice.GetOutputData(samples,0);
                foreach(float sample in samples) peak=Mathf.Max(peak,Mathf.Abs(sample));
                AudioListener.GetOutputData(samples,0);
                foreach(float sample in samples) output=Mathf.Max(output,Mathf.Abs(sample));
                if(!captured && Time.realtimeSinceStartup-started>.12f)
                {
                    captured=true;
                    yield return Capture("CriticalHit",.01f);
                }
            }
            foreach(var source in sources) if(source!=voice) source.mute=false;
            Debug.Log($"ASTRA_CRITICAL peak={peak:F6} output={output:F6} gain={voice.volume:F3}");
            if(output<.0001f){Application.Quit(49);yield break;}
            hero.position=forward*31+right*3;
            yaw=-12; pitch=8;
            yield return Capture("Gate",.35f);
            hero.position=forward*15; yaw=0;
            if(foes.Count!=6 || king==null) {Application.Quit(7);yield break;}
            king.body.position=hero.position+forward*3.8f;
            king.slam=rules.warningTime;
            pitch=34;
            yield return Capture("Boss",.67f);
            float timeout=Time.time+1;
            while(king.windup>0 && Time.time<timeout) yield return null;
            yield return Capture("Rift",.35f);
            if(!riftSkin.shader.isSupported || !fangs.gameObject.activeSelf || boundary.gameObject.activeSelf)
            {Application.Quit(87);yield break;}
            Debug.Log("ASTRA_RIFT_OK");
            yield return new WaitForSeconds(.09f);
            if(king.windup>0 || hp.Value>=rules.heroHP) {Application.Quit(8);yield break;}
            Debug.Log("ASTRA_BOSS_OK");
            // The scripted slam can kill the mage. Restore the actor as well as health.
            ReviveHero();
            immune=4;
            for(int i=(int)Talent.Volley;i<talents.ranks.Length;i++) talents.ranks[i]=1;
            talents.ranks[(int)Talent.Orbit]=3;
            talents.ranks[(int)Talent.Meteor]=3;
            pitch=23;
            hero.position=forward*11;
            Cast();
            yield return Capture("Modifiers",.32f);
            if(!fxShader || !fxShader.isSupported){Application.Quit(25);yield break;}
            if(falling.Count==0 || satellitesHero.Count!=3 || rainTimer<=0) {Application.Quit(11);yield break;}
            Debug.Log("ASTRA_MODIFIERS_OK");
            paused=true;Time.timeScale=0;CursorState();
            yield return Capture("PauseSkills",.1f);
            paused=false;Time.timeScale=1;CursorState();
            profile.Win(500);profile.Win(500);
            if(!ActivateUltimate() || ultimateLeft<=0) {Application.Quit(40);yield break;}
            yield return Capture("Starfall",.075f);
            Debug.Log("ASTRA_ULTIMATES_OK");
            ClearShots();
            StrikeKeep(765,forward);
            hero.position=forward*13;
            yaw=180; pitch=12;
            yield return Capture("FixedPitch",.4f);
            if(Mathf.Abs(Mathf.DeltaAngle(view.transform.eulerAngles.x,pitch))>.1f){Application.Quit(15);yield break;}
            if(!hero.gameObject.activeInHierarchy || !animator.isActiveAndEnabled || !sightShader.isSupported || !king.veiled){Application.Quit(61);yield break;}
            Debug.Log("ASTRA_SIGHTLINE_OK");
            hero.position=new Vector3(12,0,11);
            yaw=226; pitch=9;
            yield return Capture("Keep",.85f);
            if(!damageOverlay.enabled || !fractureSkin.shader.isSupported){Application.Quit(101);yield break;}
            paused=true;
            var detail=new Vector3(3.2f,4.9f,-8.3f);
            view.transform.SetPositionAndRotation(detail,Quaternion.LookRotation(up*3.75f-detail));
            yield return Capture("CoreFractures",.12f);
            paused=false;
            if(!prismSkin.shader.isSupported || !satellitesCore[0].gameObject.activeSelf || satellitesCore[1].gameObject.activeSelf)
            {Application.Quit(60);yield break;}
            Debug.Log("ASTRA_BEACON_OK");
            if(coreStage!=3){Application.Quit(13);yield break;}
            foreach(var system in particles)
            {
                if(!system) continue;
                var mesh=system.GetComponent<ParticleSystemRenderer>().mesh;
                if(!mesh || !mesh.isReadable){Application.Quit(30);yield break;}
            }
            Debug.Log("ASTRA_SHARDS_OK");
            match.core.Hit(1000);
            yield return Capture("Results",.32f);
            if(match.phase!=Phase.Defeat){Application.Quit(14);yield break;}
            Debug.Log("ASTRA_UI_OK");
            choice=2;map=Battlefield.Pass;
            Load("Arena_01");
        }

        IEnumerator FrontierPreview()
        {
            string title=choice==2?"Pass":"Caldera";
            if(!Build(StartPad,0,0) || profile.Unlocked || !Resources.Load<GameObject>(choice==2?"RimeSeal":"EmberSeal"))
            {Application.Quit(41);yield break;}
            yaw=0;pitch=19;
            hero.position=forward*8;
            yield return Capture(title,.55f);
            if(!coreMasonry.forceRenderingOff || Mathf.Abs(Mathf.DeltaAngle(view.transform.eulerAngles.x,pitch))>.1f)
            {Debug.LogError("ASTRA keep blocks camera");Application.Quit(46);yield break;}
            Debug.Log("ASTRA_KEEP_CLEAR "+title);
            bool ice=choice==2;
            var formation=transform.Find(ice?"Frost prisms 0":"Lava vents 0");
            if(!formation || !formation.GetComponent<Renderer>().sharedMaterial.shader.isSupported)
            {Application.Quit(102);yield break;}
            if(!ice && !transform.Find("Heat shimmer 0").GetComponent<Renderer>().sharedMaterial.shader.isSupported)
            {Application.Quit(103);yield break;}
            hero.position=forward*12+right*ArenaLayout.Bend(map,12);
            yaw=-53; pitch=17;
            yield return Capture(title+"Detail",.33f);
            hero.position=forward*33+right*ArenaLayout.Bend(map,33);
            yaw=choice==2?14:-22;pitch=9;
            yield return Capture(title+"Gate",.32f);
            yaw=0;pitch=22;hero.position=forward*11;
            match.StartWave();match.timer=10;
            var target=CreateEnemy(Breed.Elite,0,0);
            target.body.position=hero.position+forward*3;
            yield return null;
            BeginAttack();
            yield return Capture(title+"Attack",choice==2?.31f:.2f);
            if(!animator.GetCurrentAnimatorStateInfo(0).IsName(choice==2?"Cleave":"Shoot"))
            {Application.Quit(44);yield break;}
            profile.Win(500);profile.Win(500);
            if(!ActivateUltimate() || ActivateUltimate()) {Application.Quit(42);yield break;}
            yield return Capture(title+"Ultimate",.08f);
            Debug.Log("ASTRA_FRONTIER_OK "+title);
            if(choice==2){choice=3;map=Battlefield.Caldera;Load("Arena_01");yield break;}
            match.gold=10000;
            for(int i=0;i<plots.Count;i++)
                while(plots[i].level<1+i%5)
                    if(!Build(plots[i],plots[i].level==0?i%3:plots[i].kind,plots[i].level))
                    {Application.Quit(47);yield break;}
            BeginPlanning();
            SelectPlot(plots[4]);
            yield return Capture("DefenseGrid",.45f);
            SelectPlot(plots[3]);
            yield return Capture("PyreUpgrade",.19f);
            SelectPlot(plots[2]);
            yield return Capture("CoilUpgrade",.19f);
            Close();
            hero.position=forward*22+right*16;
            yaw=0;pitch=14;
            for(int k=0;k<3;k++)
            {
                var sample=new Plot{position=hero.position+forward*9+right*(k-1)*5.2f,kind=k};
                for(int rank=0;rank<5;rank++)
                    if(!Build(sample,k,rank)){Application.Quit(48);yield break;}
            }
            yield return Capture("TowerModels",.6f);
            var keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F1));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            if(!godPanel || Time.timeScale!=0 || testRun){Application.Quit(50);yield break;}
            int gold=match.gold;
            TestCommand(TestAction.Gold,1000);
            TestCommand(TestAction.HeroShield);
            TestCommand(TestAction.CoreShield);
            TestCommand(TestAction.Restore);
            HitHero(9999);HitCore(9999);
            if(match.gold!=gold+1000 || hp.Value!=MaxHp || match.core.Value!=rules.coreHP)
            {Application.Quit(51);yield break;}
            TestCommand(TestAction.Souls,talents.Cost-match.xp);
            yield return Capture("GodMode",.12f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F1));
            yield return null;
            InputSystem.RemoveDevice(keyboard);
            if(godPanel || !talents.Choosing || !testRun){Application.Quit(52);yield break;}
            Pick(0);
            if(Time.timeScale!=1){Application.Quit(53);yield break;}
            Debug.Log("ASTRA_GODMODE_OK");
            campaignProbe=1;
            Load("MainMenu");
        }

        IEnumerator CampaignProbe()
        {
            if(campaignProbe>=4)
            {
                yield return GuardianProbe();
                yield break;
            }
            if(campaignProbe==1)
            {
                traveller.position=Centre+back*3.1f;
                VillageCamera();
                Interact();
                SelectHero(0);
                if(!choosingHero || selectedStage!=0){Application.Quit(101);yield break;}
                yield return Capture("ForestChapter",.45f);
                portraitCheck=true;
                for(int id=0;id<4;id++)
                {
                    SelectHero(id);
                    foreach(var r in champions[id].GetComponentsInChildren<Renderer>())
                        if(r.enabled) foreach(var mat in r.sharedMaterials)
                            if(!mat || !mat.shader.isSupported || mat.shader.name.Contains("Error"))
                                throw new System.InvalidOperationException("Hero material "+id+" "+r.name);
                    yield return Capture("HeroIdle"+id,.33f);
                    PreviewPose(id);
                    yield return Capture("HeroReady"+id,.48f);
                    PreviewPose(-1);
                }
                portraitCheck=false;
                SelectHero(0);
                campaignProbe++;
                StartCampaign();
                yield break;
            }
            if(stage==null || !isolated || saveError){Application.Quit(102);yield break;}
            if(campaignProbe==2)
            {
                if(stage.id!="forest-01" || match.plans.Length!=chapter.levels[0].waves.Length){Application.Quit(103);yield break;}
                yield return Capture("FirstWatch",.6f);
                for(int i=0;i<match.plans.Length;i++)
                {
                    match.StartWave();
                    match.pending=0;
                    match.Resolve(0);
                }
                FinishRun();FinishRun();
                StopCombat();Close();
                if(receipt==null || !receipt.first || account.progress.victories.Count!=1)
                {Application.Quit(104);yield break;}
                yield return Capture("FirstReward",.5f);
                if(Vault.chests.Count!=1){Application.Quit(106);yield break;}
                OpenTreasury();
                yield return Capture("RewardChest",.34f);
                var seal=Vault.chests[0].id;
                revealed=Vault.Open(seal,profile);
                openedAt=Time.unscaledTime;
                if(revealed==null || Vault.Open(seal,profile)!=null || Vault.Count(LootKind.Potion)!=1)
                {Application.Quit(107);yield break;}
                yield return Capture("ChestOpened",.64f);
                selectedReward=revealed.contents.Find(a=>a.kind==LootKind.Gear);
                yield return Capture("InspectGear",.55f);
                if(!rewardCamera || displayedReward!=selectedReward){Application.Quit(116);yield break;}
                selectedReward=revealed.contents.Find(a=>a.kind==LootKind.Potion);
                yield return Capture("InspectPotion",.55f);
                if(!rewardTarget || displayedReward!=selectedReward){Application.Quit(117);yield break;}
                treasury=false;
                yield return null;
                yield return null;
                if(rewardCamera || rewardTarget){Application.Quit(118);yield break;}
                campaignProbe++;
                ContinueBattle();
                yield break;
            }
            if(stage.id!="forest-02" || match.wave!=0 || match.built!=0 || match.gold!=stage.startingGold ||
                match.xp!=0 || talents.Level!=1 || account.progress.victories.Count!=1)
            {Application.Quit(105);yield break;}
            yield return Capture("NextWatch",.55f);
            if(Vault.Count(LootKind.Potion)!=1){Application.Quit(108);yield break;}
            hp.Hit(10);
            UseSupply(LootKind.Potion);
            if(hp.Value!=MaxHp || Vault.Count(LootKind.Potion)!=0){Application.Quit(109);yield break;}
            Debug.Log("ASTRA_CHEST_OK");
            Debug.Log("ASTRA_CAMPAIGN_OK");
            campaignProbe++;
            Load("MainMenu");
        }

        IEnumerator GuardianProbe()
        {
            if(!isolated){Application.Quit(110);yield break;}
            int region=campaignProbe<=5?1:2;
            if(menu)
            {
                // Position a disposable account at the next boss for a visual check.
                for(int c=0;c<=region;c++)
                foreach(var level in chapters[c].levels)
                {
                    if(c==region && level.boss || account.progress.Cleared(level.id)) continue;
                    account.progress.Win("fixture-"+level.id,level,profiles[choice],wallet,1,6,new Spoil(choice,0,0));
                }
                traveller.position=Centre+back*3.1f;
                VillageCamera();Interact();
                if(campaignProbe==4 && SelectChapter(0))
                {
                    selectedStage=0;
                    yield return Capture("CampaignRepeat",.35f);
                }
                if(!SelectChapter(region) || selectedStage!=9){Application.Quit(111);yield break;}
                yield return Capture("Portal"+chapter.arena,.32f);
                campaignProbe++;
                StartCampaign();
                yield break;
            }
            if(stage==null || !stage.boss || stage.chapter!=region){Application.Quit(112);yield break;}
            match.wave=match.plans.Length-1;
            match.StartWave();match.timer=90;
            var spot=ArenaLayout.Road(map,forward,24);
            hero.position=spot-forward*2.85f;
            yaw=0;pitch=11;cameraRange=prefs.zoom=11.6f;
            var boss=CreateEnemy(Breed.Boss,0,0);
            boss.body.position=spot;
            boss.slam=8;
            yield return Capture("Guardian"+map,.44f);
            Hurt(boss,boss.max*.61f);
            boss.slam=rules.warningTime;
            yield return Capture("Warning"+map,.32f);
            if(omenCount!=5 || boss.parts==null){Application.Quit(113);yield break;}
            Hurt(boss,999999);
            if(omenCount!=0){Application.Quit(114);yield break;}
            match.pending=0;
            yield return Capture("ChapterEnd"+map,.45f);
            if(receipt==null || !receipt.first || Vault.Count((LootKind)(10+region))!=1)
            {Application.Quit(115);yield break;}
            OpenTreasury();
            chestIndex=Vault.chests.Count-1;
            yield return Capture("Chest"+map,.28f);
            if(region==1){campaignProbe++;Load("MainMenu");yield break;}
            for(int i=0;i<(int)LootKind.Gear;i++)
                Vault.Collect(new LootAward{kind=(LootKind)i,quantity=1,source=LootSource.Forge,
                    run="probe-"+i,level="village"},profile);
            inspected=LootKind.EmberHeart;
            yield return Capture("Treasures",.45f);
            Debug.Log("ASTRA_GUARDIANS_OK");
            Debug.Log("ASTRA_SMOKE_OK");
            Application.Quit(0);
        }
    }
}

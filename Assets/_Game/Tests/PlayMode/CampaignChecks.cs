using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Astra.Tests
{
    public class CameraControls : InputTestFixture
    {
        [UnityTest] public IEnumerator RightClickUnlockAndCooldown()
        {
            var mouse=InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,0);
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            var game=Object.FindAnyObjectByType<Session>();
            FieldInfo Field(string key)=>typeof(Session).GetField(key,BindingFlags.Instance|BindingFlags.NonPublic);
            Field("isolated").SetValue(game,true);
            var match=(Match)Field("match").GetValue(game);
            var hp=(Health)Field("hp").GetValue(game);
            var p=(HeroProfile)Field("profile").GetValue(game);
            match.StartWave();
            hp.Hit(50);
            p.Win(500);
            Press(mouse.rightButton);
            yield return null;
            Assert.AreEqual(0,(float)Field("ultimateLeft").GetValue(game));
            Release(mouse.rightButton);
            yield return null;
            p.Win(500);
            Press(mouse.rightButton);
            yield return null;
            Assert.AreEqual(80,hp.Value);
            Assert.Greater((float)Field("shieldLeft").GetValue(game),4);
            Release(mouse.rightButton);
            yield return null;
            Press(mouse.rightButton);
            yield return null;
            Assert.AreEqual(80,hp.Value);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest] public IEnumerator RemoteConstructionKeys()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            var game=Object.FindAnyObjectByType<Session>();
            var hero=typeof(Session).GetField("hero",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game) as Transform;
            hero.position=new Vector3(24,0,24);
            var rotation=game.view.transform.rotation;
            // Submit the complete keyboard state once per player frame.
            void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            Keys(Key.E);
            yield return null;
            Assert.IsTrue(game.view.orthographic);
            Keys(Key.W);
            yield return null;
            Assert.IsTrue(game.view.orthographic);
            Assert.AreEqual(new Vector3(24,0,24),hero.position);
            Keys(Key.Escape);
            yield return null;
            Assert.IsFalse(game.view.orthographic);
            Assert.Less(Quaternion.Angle(rotation,game.view.transform.rotation),.1f);
            Assert.AreEqual(1,Time.timeScale);
            Keys(Key.B);
            yield return null;
            Assert.IsTrue(game.view.orthographic);
            Keys();
            yield return null;
            Assert.IsTrue(game.view.orthographic);
            Keys(Key.B);
            yield return null;
            Assert.IsFalse(game.view.orthographic);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }

        [UnityTest] public IEnumerator WheelInputAndPause()
        {
            var mouse=InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            var game=Object.FindAnyObjectByType<Session>();
            FieldInfo Field(string key)=>typeof(Session).GetField(key,BindingFlags.Instance|BindingFlags.NonPublic);
            Field("isolated").SetValue(game,true);
            var prefs=(Preferences)Field("prefs").GetValue(game);
            prefs.zoom=Preferences.Near;
            // Set queues a delta in PlayMode. The next player loop dispatches it.
            Set(mouse.scroll,new Vector2(0,-120));
            yield return null;
            Assert.AreEqual(9.5f,prefs.zoom,.001f);
            Field("paused").SetValue(game,true);
            Set(mouse.scroll,new Vector2(0,120));
            yield return null;
            Assert.AreEqual(9.5f,prefs.zoom,.001f);
            Field("paused").SetValue(game,false);
            Set(mouse.scroll,new Vector2(0,120));
            yield return null;
            Assert.AreEqual(Preferences.Near,prefs.zoom,.001f);
            yield return SceneManager.LoadSceneAsync("MainMenu");
        }
    }

    public class CampaignChecks
    {
        Session game;
        Match m;
        IList foes;
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        T Read<T>(string field)=>(T)typeof(Session).GetField(field,Private).GetValue(game);
        object Call(string method,params object[] args)=>typeof(Session).GetMethod(method,Private).Invoke(game,args);
        T Get<T>(object f,string key)=>(T)f.GetType().GetField(key).GetValue(f);
        void Set(object f,string key,object value)=>f.GetType().GetField(key).SetValue(f,value);

        [UnitySetUp] public IEnumerator Start()
        {
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            game=Object.FindAnyObjectByType<Session>();
            m=Read<Match>("match");
            foes=Read<IList>("foes");
        }

        [TearDown] public void ResetClock()
        {
            Time.captureDeltaTime=0;
            typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Battlefield.Forest);
            Time.timeScale=1;
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,0);
        }

        [UnityTest] public IEnumerator GodModeIsMatchLocal()
        {
            var profile=Read<HeroProfile>("profile");
            var kind=typeof(Session).GetNestedType("TestAction",BindingFlags.NonPublic);
            void Command(string name,int amount=0)=>Call("TestCommand",System.Enum.Parse(kind,name),amount);
            typeof(Session).GetField("godPanel",Private).SetValue(game,true);
            typeof(Session).GetField("beforePanel",Private).SetValue(game,1f);
            Call("HitHero",9999f);
            Assert.IsFalse(Read<Health>("hp").Alive);
            Command("Restore");
            Assert.IsTrue(Read<Health>("hp").Alive);
            Assert.IsTrue(Read<Transform>("hero").gameObject.activeSelf);
            Command("Ultimate");
            Command("Gold",1000);
            Command("Souls",100);
            Assert.AreEqual(1100,m.gold);
            Assert.AreEqual(100,m.souls);
            Call("CloseGodMode");
            var talents=Read<Progression>("talents");
            while(talents.Choosing) Call("Pick",0);
            Assert.Greater(talents.Level,2);
            Assert.AreEqual(1,Time.timeScale);
            m.StartWave();
            Assert.IsTrue((bool)Call("ActivateUltimate"));
            Assert.IsFalse(profile.Unlocked);
            typeof(Session).GetField("godPanel",Private).SetValue(game,true);
            Command("Recharge");
            Assert.AreEqual(0,Read<float>("ultimateLeft"));
            Call("CloseGodMode");
            m.phase=Phase.Victory;
            Call("FinishRun");
            Assert.AreEqual(0,profile.victories);
            Assert.IsNull(Read<BestRun[]>("records")[0]);
            yield return Start();
            Assert.IsFalse(Read<bool>("testRun"));
            Assert.IsFalse(Read<bool>("testUltimate"));
            Assert.AreEqual(100,m.gold);
        }

        [UnityTest] public IEnumerator OnlyCompletedVictoryAdvancesOwner()
        {
            typeof(Session).GetField("isolated",Private).SetValue(game,true);
            var profiles=Read<HeroProfile[]>("profiles");
            var talents=Read<Progression>("talents");
            Call("DropReward",Read<Transform>("hero").position,1f,5,5000);
            Call("UpdateLoot",true,.1f);
            Call("CheckLevel");
            while(talents.Choosing) Call("Pick",0);
            Assert.Greater(talents.Level,3);
            Call("FinishRun");
            Assert.AreEqual(1,profiles[0].Level);
            Assert.IsFalse(profiles[0].Unlocked);
            m.phase=Phase.Defeat;
            Call("FinishRun");
            Assert.AreEqual(0,Read<VillageLedger>("wallet").gold);
            Assert.AreEqual(0,profiles[0].victories);
            yield return Start();
            typeof(Session).GetField("isolated",Private).SetValue(game,true);
            profiles=Read<HeroProfile[]>("profiles");
            Assert.AreEqual(1,Read<Progression>("talents").Level);
            profiles[0].Win(500);
            Read<BestRun[]>("records")[0]=new BestRun{won=true,waves=20,kills=860,core=1000};
            m.wave=19;m.phase=Phase.Fighting;m.pending=0;m.Resolve(0);
            Call("FinishRun");Call("FinishRun");
            Assert.AreEqual(2,profiles[0].victories);
            Assert.AreEqual(880,profiles[0].experience);
            Assert.AreEqual(100,Read<VillageLedger>("wallet").gold);
            Assert.IsFalse(profiles[0].Unlocked);
            int items=0;
            for(int i=0;i<4;i++)
            for(int slot=0;slot<3;slot++)
            for(int q=0;q<3;q++)
                items+=profiles[i].Copies(new Spoil(i,slot,q));
            var award=Read<LootAward>("awardedItem");
            Assert.AreEqual(award.hero!=0,award.stored);
            Assert.AreEqual(award.stored?0:1,items);
            Assert.AreEqual(1,items+Read<CampaignSaveData>("account").progress.Stored(award.Gear));
            Assert.AreEqual(0,profiles[1].victories);
        }

        [UnityTest] public IEnumerator MageUltimateAndProfile()
        {
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,1);
            yield return Start();
            typeof(Session).GetField("isolated",Private).SetValue(game,true);
            var profiles=Read<HeroProfile[]>("profiles");
            profiles[1].Win(500);profiles[1].Win(500);
            Assert.AreEqual(3,profiles[1].Level);
            Assert.AreEqual(1,profiles[0].Level);
            m.StartWave();
            Assert.IsFalse((bool)Call("ActivateUltimate"));
            var target=Call("CreateEnemy",Breed.Armored,0,0f);
            var hero=Read<Transform>("hero");
            Get<Transform>(target,"body").position=hero.position+hero.forward*6;
            var victim=Get<Health>(target,"hp");
            float start=victim.Value;
            Assert.IsTrue((bool)Call("ActivateUltimate"));
            Assert.Less(victim.Value,start);
            Assert.Greater(Get<StatusEffectController>(target,"status").Slow,0);
            Assert.IsFalse((bool)Call("ActivateUltimate"));
            Assert.AreEqual(22,Read<float>("ultimateLeft"));
            Call("TickUltimate",22f);
            Assert.AreEqual(0,Read<float>("ultimateLeft"));
        }

        [UnityTest] public IEnumerator AudioMixAndClips()
        {
            var audio=Read<Soundscape>("sound");
            Assert.IsTrue(audio.Ready);
            Assert.AreEqual(2+System.Enum.GetValues(typeof(Cue)).Length,game.GetComponents<AudioSource>().Length);
            foreach(var source in game.GetComponents<AudioSource>())
                Assert.Greater(source.clip.length,.05f);
            var settings=Read<Preferences>("prefs").Copy();
            settings.master=.5f;settings.effects=.7f;settings.ui=0;
            audio.SetMix(settings);
            Assert.IsTrue(audio.Play(Cue.Fire));
            Assert.IsFalse(audio.Play(Cue.Fire));
            Assert.IsTrue(audio.Play(Cue.Critical));
            Assert.IsFalse(audio.Play(Cue.Critical));
            Assert.Greater(audio.Voice(Cue.Critical).volume,0);
            Assert.Less(audio.Voice(Cue.Critical).clip.length,.4f);
            settings.effects=0;
            settings.ui=1;
            audio.SetMix(settings);
            Assert.AreEqual(0,audio.Voice(Cue.Critical).volume);
            settings.effects=.7f;
            settings.ui=0;
            audio.SetMix(settings);
            Assert.IsFalse(audio.Play(Cue.Tap));
            Assert.Greater(audio.Voice(Cue.Fire).volume,0);
            settings.master=0;audio.SetMix(settings);
            Assert.AreEqual(0,audio.Voice(Cue.Fire).volume);
            audio.Tick(Phase.Fighting,false,2);
            Assert.AreEqual(1,audio.Blend);
            audio.Tick(Phase.Waiting,false,2);
            Assert.AreEqual(0,audio.Blend);
            yield return null;
        }

        [UnityTest] public IEnumerator ZoomAndOptions()
        {
            typeof(Session).GetField("isolated",Private).SetValue(game,true);
            var prefs=Read<Preferences>("prefs");
            prefs.zoom=Preferences.Near;
            Call("Zoom",120f);
            Assert.AreEqual(8.5f,prefs.zoom);
            Call("Zoom",-1440f);
            Assert.AreEqual(20,prefs.zoom);
            Call("OpenOptions");
            Read<Preferences>("draft").zoom=12;
            Read<Preferences>("draft").shake=.55f;
            Read<Preferences>("draft").showFPS=true;
            Call("Zoom",120f);
            Assert.AreEqual(20,prefs.zoom);
            Call("CancelOptions");
            Assert.AreEqual(20,Read<Preferences>("prefs").zoom);
            Assert.AreEqual(0,Read<Preferences>("prefs").shake);
            Call("OpenOptions");
            Assert.IsFalse(Read<Preferences>("prefs").showFPS);
            Read<Preferences>("draft").showFPS=true;
            Read<Preferences>("draft").zoom=14;
            Read<Preferences>("draft").shake=.43f;
            Call("SaveOptions");
            Assert.AreEqual(.43f,Read<Preferences>("prefs").shake);
            Assert.AreEqual(14,Read<Preferences>("prefs").zoom);
            Assert.IsTrue(Read<Preferences>("prefs").showFPS);
            yield return new WaitForSecondsRealtime(.8f);
            Assert.AreEqual(14,Read<float>("cameraRange"),.1f);
        }

        [UnityTest] public IEnumerator StrikeCuesMatchBothMeleeLimits()
        {
            var hero=Read<Transform>("hero");
            var point=hero.position=Vector3.forward*18;
            var hp=Read<Health>("hp");
            var enemy=Call("CreateEnemy",Breed.Spore,0,0f);
            var body=Get<Transform>(enemy,"body");
            body.position=point+Vector3.forward*1.5f;
            Call("TickEnemies",.01f);
            Call("TickEnemies",.12f);
            Call("UpdateStrikes");
            Assert.AreEqual(1,Read<int>("warningCount"));
            var field=Read<Transform>("strikeField");
            Assert.IsTrue(field.gameObject.activeSelf);
            Assert.AreEqual(.12f,Read<float>("attackETA"),.001f);
            Assert.That(Read<Vector4[]>("circles")[0].w,Is.EqualTo(.5f).Within(.001f));
            var before=hp.Value;
            // Still inside the lock circle but beyond the attacker's reach.
            hero.position=point-Vector3.forward*.5f;
            Call("UpdateStrikes");
            Assert.IsTrue(float.IsInfinity(Read<float>("attackETA")));
            Assert.AreEqual(point.z,field.position.z,.001f);
            Call("LandStrike",enemy);
            Assert.AreEqual(before,hp.Value);
            // Adjacent to the attacker but beyond the locked point.
            hero.position=point+Vector3.forward*1.61f;
            Call("UpdateStrikes");
            Assert.IsTrue(float.IsInfinity(Read<float>("attackETA")));
            Call("LandStrike",enemy);
            Assert.AreEqual(before,hp.Value);
            hero.position=point;
            Call("UpdateStrikes");
            Assert.IsFalse(float.IsInfinity(Read<float>("attackETA")));
            typeof(Session).GetField("immune",Private).SetValue(game,0f);
            Call("TickEnemies",.15f);
            Call("UpdateStrikes");
            Assert.Less(hp.Value,before);
            Assert.IsFalse(field.gameObject.activeSelf);
            yield return null;
        }

        [UnityTest] public IEnumerator ArrowCuesFollowFlightNotHero()
        {
            var hero=Read<Transform>("hero");
            var point=hero.position=Vector3.forward*18;
            var shooter=Call("CreateEnemy",Breed.Archer,0,0f);
            Get<Transform>(shooter,"body").position=point+Vector3.forward*5;
            Call("TickEnemies",.01f);
            Call("UpdateStrikes");
            Assert.IsTrue(Read<bool>("arrowIncoming"));
            Assert.Greater(Read<float>("attackETA"),.32f);
            Call("TickEnemies",.33f);
            Call("UpdateStrikes");
            Assert.AreEqual(0,Read<int>("warningCount"));
            var eta=Read<float>("attackETA");
            Assert.That(eta,Is.InRange(.38f,.4f));
            Call("TickEffects",.12f);
            Call("UpdateStrikes");
            Assert.AreEqual(eta-.12f,Read<float>("attackETA"),.001f);
            hero.position=point+Vector3.right*1.26f;
            Call("UpdateStrikes");
            Assert.IsTrue(float.IsInfinity(Read<float>("attackETA")));
            hero.position=point+Vector3.right*1.25f;
            Call("UpdateStrikes");
            Assert.IsFalse(float.IsInfinity(Read<float>("attackETA")));
            Call("ClearShots");
            Call("UpdateStrikes");
            Assert.IsTrue(float.IsInfinity(Read<float>("attackETA")));
            yield return null;
        }

        [UnityTest] public IEnumerator StrikeCuesPrioritizeLiveThreats()
        {
            var hero=Read<Transform>("hero");
            hero.position=Vector3.forward*18;
            var field=Read<Transform>("strikeField");
            for(int i=0;i<10;i++)
            {
                var old=Call("CreateEnemy",Breed.Spore,0,0f);
                Set(old,"aimHero",true);
                Set(old,"strikePoint",hero.position+Vector3.right*3);
                Set(old,"strikeIn",.02f);
            }
            var live=Call("CreateEnemy",Breed.Spore,0,0f);
            var from=hero.position+Vector3.left;
            Get<Transform>(live,"body").position=from;
            Set(live,"aimHero",true);
            Set(live,"strikePoint",hero.position);
            Set(live,"strikeIn",.18f);
            Call("UpdateStrikes");
            Assert.AreEqual(8,Read<int>("warningCount"));
            Assert.AreEqual(1,Read<Vector4[]>("attackers")[0].w);
            Assert.AreEqual(from,Read<Vector3>("attackFrom"));
            Call("Hurt",live,9999f);
            Call("UpdateStrikes");
            Assert.IsTrue(float.IsInfinity(Read<float>("attackETA")));
            foreach(var f in foes) Set(f,"aimHero",false);
            Call("UpdateStrikes");
            Assert.IsFalse(field.gameObject.activeSelf);
            Assert.AreSame(field,Read<Transform>("strikeField"));
            yield return null;
        }

        [UnityTest] public IEnumerator ArcherImpactAndCombatHUD()
        {
            Assert.AreEqual(512,Read<Texture2D>("emblems").width);
            Assert.AreEqual("Astra/AbilitySweep",Read<Material>("sweep").shader.name);
            var hero=Read<Transform>("hero");
            var point=hero.position+Vector3.up;
            var shots=Read<IList>("shots");
            Call("EnemyShot",point+Vector3.forward*7,point,20f,true);
            var marker=Get<Transform>(shots[0],"impact");
            Assert.IsTrue(marker.gameObject.activeSelf);
            hero.position+=Vector3.right*3;
            Call("TickEffects",.25f);
            Assert.AreEqual(point.x,marker.position.x,.01f);
            Assert.That(Get<Transform>(shots[0],"closing").localScale.x,Is.InRange(.4f,.6f));
            Call("TickEffects",.4f);
            Assert.AreEqual(Read<Health>("hp").Value,game.rules.heroHP);
            Assert.IsFalse(marker.gameObject.activeSelf);
            Call("EnemyShot",point,Vector3.up,20f,false);
            Assert.IsFalse(marker.gameObject.activeSelf);
            Call("ClearShots");
            Call("EnemyShot",point,hero.position+Vector3.up,20f,true);
            Assert.AreSame(marker,Get<Transform>(shots[0],"impact"));
            Assert.IsTrue(marker.gameObject.activeSelf);
            Call("ClearShots");
            Assert.IsFalse(marker.gameObject.activeSelf);
            yield return null;
        }

        [UnityTest] public IEnumerator DodgeMotionAndEnemyRelease()
        {
            var hero=Read<Transform>("hero");
            var animator=Read<Animator>("animator");
            foreach(var state in new[]{"Guard","Left","Right","Back","Diagonal","DodgeLeft","DodgeRight","DodgeForward","DodgeBackward","Flinch","Salute"})
                Assert.IsTrue(animator.HasState(0,Animator.StringToHash("Base Layer."+state)),state);
            foreach(var prefab in Read<GameObject[]>("models"))
                Assert.IsTrue(prefab.GetComponentInChildren<Animator>().runtimeAnimatorController.animationClips.Any(c=>c.name.Contains("Take Damage")),prefab.name);
            hero.position=Vector3.forward*18;
            hero.rotation=Quaternion.identity;
            var enemy=Call("CreateEnemy",Breed.Spore,0,0f);
            Get<Transform>(enemy,"body").position=hero.position+Vector3.forward;
            Call("TickEnemies",.02f);
            Assert.Greater(Get<float>(enemy,"strikeIn"),0);
            var start=hero.position;
            Call("StartDodge",Vector3.left);
            Call("StepDodge",.08f);
            Assert.That(start.x-hero.position.x,Is.InRange(.1f,4.99f));
            Call("StepDodge",.19f);
            Assert.AreEqual(5,start.x-hero.position.x,.001f);
            Call("TickEnemies",.28f);
            Assert.AreEqual(100,Read<Health>("hp").Value);
            Call("TickEnemies",.8f);
            Call("Hurt",enemy,5f);
            Assert.AreEqual("Recoil",Get<string>(enemy,"motion"));
            yield return null;
        }

        [UnityTest] public IEnumerator GateCountsFollowActualWaves()
        {
            var approach=Read<Renderer[]>("approach");
            var inbound=Read<int[]>("incoming");
            var live=Read<int[]>("onRoad");
            var kinds=Read<int[,]>("remainingByBreed");
            for(int wave=0;wave<m.plans.Length;wave++)
            {
                m.wave=wave;
                Call("UpdateApproaches");
                Assert.AreEqual(m.Plan.queue.Length,inbound.Sum());
                for(int lane=0;lane<4;lane++)
                {
                    Assert.AreEqual((m.Plan.mask&(1<<lane))!=0,approach[lane].enabled);
                    Assert.AreEqual(m.Plan.bossLane==lane?1:0,kinds[lane,(int)Breed.Boss]);
                    if(approach[lane].enabled)
                        Assert.AreEqual(kinds[lane,(int)Breed.Boss],approach[lane].sharedMaterial.GetFloat("_Kind"));
                }
            }
            m.StartWave();
            Call("UpdateApproaches");
            Assert.IsFalse(approach.Any(r=>r.enabled));
            Call("BeginPlanning");
            while(m.pending>0)
            {
                int before=m.pending;
                Call("Spawn");
                Assert.Less(m.pending,before);
                Call("UpdateApproaches");
                Assert.AreEqual(m.pending,inbound.Sum());
                Assert.AreEqual(foes.Count,live.Sum());
                Assert.AreEqual(m.Plan.queue.Length,live.Sum()+inbound.Sum());
            }
            var boss=Read<object>("king");
            Assert.AreEqual(1,kinds[m.Plan.bossLane,(int)Breed.Boss]);
            Call("Hurt",boss,999999f);
            Call("UpdateApproaches");
            Assert.AreEqual(0,kinds[m.Plan.bossLane,(int)Breed.Boss]);
            Assert.AreEqual(m.Plan.queue.Length-1,live.Sum());
            Call("Close");
            Call("UpdateApproaches");
            Assert.IsFalse(approach.Any(r=>r.enabled));
            yield return null;
        }

        [UnityTest] public IEnumerator ImpactsReuseLimitedPool()
        {
            var point=Read<Transform>("hero").position;
            var skins=Read<Material[]>("fieldSkins");
            Assert.AreEqual(5,skins.Length);
            Assert.IsTrue(skins.All(mat=>mat.shader.name=="Astra/FieldMarks"));
            var marks=Read<IList>("marks");
            var pool=Read<Stack<MeshRenderer>>("idleMarks");
            Call("ElementMark",point+Vector3.right*50,2f,0);
            Assert.AreEqual(0,marks.Count);
            for(int i=0;i<48;i++) Call("ElementMark",point,2f,i%3);
            Assert.AreEqual(24,marks.Count);
            yield return new WaitForSeconds(.75f);
            Assert.AreEqual(0,marks.Count);
            Assert.AreEqual(24,pool.Count);
            var first=pool.Peek();
            Assert.IsFalse(first.enabled);
            Call("ElementMark",point,1.5f,1);
            Assert.IsTrue(first.enabled);
            Assert.AreSame(skins[3],first.sharedMaterial);
            Assert.AreEqual(23,pool.Count);
        }

        [UnityTest] public IEnumerator CameraImpulsesRespectViewAndPlanning()
        {
            var camera=game.view.transform;
            var prefs=Read<Preferences>("prefs");
            prefs.shake=0;
            Call("Follow");
            var anchor=camera.position;
            var rotation=camera.rotation;
            Call("CameraImpulse",2f);
            Call("Follow");
            Assert.AreEqual(anchor,camera.position);
            prefs.shake=1;
            Call("CameraImpulse",1f);
            Call("CameraImpulse",.2f);
            Call("Follow");
            float delta=Vector3.Distance(anchor,camera.position);
            Assert.Greater(delta,.07f);
            Assert.Less(delta,.12f);
            Assert.AreEqual(rotation,camera.rotation);
            yield return new WaitForSeconds(.35f);
            Call("Follow");
            Assert.Less(Vector3.Distance(anchor,camera.position),.001f);
            Call("CameraImpulse",1f);
            Call("BeginPlanning");
            Assert.IsTrue(game.view.orthographic);
            Call("CameraImpulse",1f);
            Assert.Zero(Read<float>("impulsePower"));
            Call("Close");
            Assert.Less(Vector3.Distance(anchor,camera.position),.001f);
        }

        [UnityTest] public IEnumerator FrontierMaterialsSwitchWithQuality()
        {
            int previous=QualitySettings.GetQualityLevel();
            try
            {
                foreach(var terrain in new[]{Battlefield.Pass,Battlefield.Caldera})
                {
                    typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,terrain);
                    yield return SceneManager.LoadSceneAsync("Arena_01");
                    yield return null;
                    game=Object.FindAnyObjectByType<Session>();
                    bool ice=terrain==Battlefield.Pass;
                    var rock=game.transform.Find(ice?"Frost prisms 0":"Lava vents 0").GetComponent<Renderer>();
                    Assert.IsTrue(rock.sharedMaterial.shader.isSupported);
                    Assert.AreEqual(ice?1:0,rock.sharedMaterial.GetFloat("_Ice"));
                    var heat=game.transform.Find("Heat shimmer 0");
                    Assert.AreEqual(!ice,heat!=null);
                    if(ice) continue;
                    var mist=heat.GetComponent<Renderer>();
                    Assert.IsTrue(mist.sharedMaterial.shader.isSupported);
                    var glow=game.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Lava glow").ToArray();
                    Assert.AreEqual(12,glow.Length);
                    for(int i=0;i<4;i++)
                    {
                        QualitySettings.SetQualityLevel(i);
                        Call("ApplyLighting",Read<object>("activePlace"));
                        Assert.AreEqual(i>=2,mist.enabled);
                        Assert.AreEqual(i>0,glow.All(l=>l.enabled));
                    }
                }
            }
            finally {QualitySettings.SetQualityLevel(previous);}
        }

        [UnityTest] public IEnumerator CoreSignalsAndRestoration()
        {
            var shards=Read<Transform[]>("satellitesCore");
            var jewel=Read<Material>("prismSkin");
            var seal=Read<Material>("baseSkin");
            Assert.AreEqual("Astra/Beacon",jewel.shader.name);
            var shell=Read<Renderer>("damageOverlay");
            Assert.IsTrue(shell.sharedMaterial.shader.isSupported);
            Assert.IsFalse(shell.enabled);
            Assert.AreEqual(4,shards.Count(s=>s.gameObject.activeSelf));
            for(int stage=1;stage<=3;stage++)
            {
                Call("StrikeKeep",250f,Quaternion.Euler(0,90*stage,0)*Vector3.forward*3);
                Call("AnimateCore");
                Assert.AreEqual(stage,m.CoreStage);
                Assert.AreEqual(4-stage,shards.Count(s=>s.gameObject.activeSelf));
                Assert.AreEqual(stage,jewel.GetFloat("_Stage"));
                Assert.IsTrue(shell.enabled);
                Assert.AreEqual(stage,shell.sharedMaterial.GetFloat("_Stage"));
                Assert.AreEqual(1f,shell.sharedMaterial.GetVector("_Strikes")[stage],.001f);
                Assert.AreEqual(1-stage*.25f,seal.GetFloat("_Life"),.001f);
                Assert.AreEqual(1f,seal.GetVector("_Strikes")[stage],.001f);
            }
            var kind=typeof(Session).GetNestedType("TestAction",BindingFlags.NonPublic);
            typeof(Session).GetField("godPanel",Private).SetValue(game,true);
            Call("TestCommand",System.Enum.Parse(kind,"Restore"),0);
            Call("AnimateCore");
            Assert.AreEqual(0,m.CoreStage);
            Assert.AreEqual(4,shards.Count(s=>s.gameObject.activeSelf));
            Assert.AreEqual(Vector4.zero,seal.GetVector("_Strikes"));
            Assert.IsFalse(shell.enabled);
            Assert.AreEqual(0,Read<float>("coreAlarm"));
            Call("TestCommand",System.Enum.Parse(kind,"CoreShield"),0);
            Call("StrikeKeep",70f,Vector3.forward*3);
            Assert.AreEqual(game.rules.coreHP,m.core.Value);
            Assert.AreEqual(0f,(float)Call("StrikeGlow",0));
            typeof(Session).GetField("godPanel",Private).SetValue(game,false);
            yield return null;
        }

        [UnityTest] public IEnumerator GateAndHeroPoses()
        {
            var portals=Read<Renderer[]>("portals");
            Assert.IsTrue(Resources.Load<Shader>("Glade").isSupported);
            for(int wave=0;wave<m.plans.Length;wave++)
            {
                m.wave=wave;
                Call("GateLights");
                for(int lane=0;lane<4;lane++)
                {
                    Assert.AreEqual((m.Plan.mask&(1<<lane))!=0,portals[lane].enabled);
                    if(!portals[lane].enabled) continue;
                    var tint=portals[lane].sharedMaterial.GetColor("_Tint");
                    Assert.AreEqual(m.Plan.bossLane==lane,tint.g<.2f);
                }
            }
            m.wave=0;
            var rig=Read<Animator>("animator");
            Call("BeginAttack");
            yield return new WaitForSeconds(.12f);
            Assert.IsTrue(rig.GetCurrentAnimatorStateInfo(0).IsName("Attack"));
            yield return new WaitForSeconds(.64f);
            Call("BeginAttack");
            yield return new WaitForSeconds(.12f);
            Assert.IsTrue(rig.GetCurrentAnimatorStateInfo(0).IsName("Diagonal"));
            yield return new WaitForSeconds(.47f);
            Call("StartDodge",Vector3.right);
            yield return new WaitForSeconds(.09f);
            Assert.IsTrue(rig.GetCurrentAnimatorStateInfo(0).IsName("DodgeRight"));
        }

        [UnityTest] public IEnumerator TowerArtAtEveryLevel()
        {
            Time.captureDeltaTime=1f/60;
            m.gold=5000;
            var plots=Read<List<Plot>>("plots");
            var parts=new HashSet<Mesh>();
            var towers=Read<IDictionary>("spires");
            Call("BeginPlanning");
            for(int kind=0;kind<3;kind++)
            {
                var plot=plots[3*kind];
                Call("SelectPlot",plot);
                Transform previous=null;
                float glow=0;
                for(int rank=1;rank<=5;rank++)
                {
                    Assert.IsTrue((bool)Call("Build",plot,kind,rank-1));
                    var tower=towers[plot];
                    var latest=Get<Transform>(tower,"latest");
                    var crystal=Get<Transform>(tower,"crystal");
                    var aura=Get<Transform>(tower,"aura");
                    Assert.AreEqual(rank+2,crystal.parent.GetComponentsInChildren<MeshRenderer>().Length);
                    Assert.IsTrue(parts.Add(latest.GetComponent<MeshFilter>().sharedMesh));
                    Assert.AreEqual(9+kind,aura.GetComponent<Renderer>().sharedMaterial.GetFloat("_Kind"));
                    float emission=crystal.GetComponent<Renderer>().sharedMaterial.GetColor("_EmissionColor").r;
                    Assert.Greater(emission,glow);
                    glow=emission;
                    if(previous) Assert.AreEqual(Vector3.one,previous.localScale,"Previous stage still shrinking");
                    previous=latest;
                    yield return null;
                }
                Assert.IsNotNull(Get<Transform>(towers[plot],"finial"));
                Assert.IsFalse((bool)Call("Build",plot,kind,5));
            }
            Assert.AreEqual(15,parts.Count);
            var ice=Get<Transform>(towers[plots[3]],"finial");
            var start=ice.localRotation;
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(Vector3.one,ice.localScale);
            Assert.Greater(Quaternion.Angle(start,ice.localRotation),1);
            Assert.IsFalse(Read<Camera>("portraitCamera"));
            Call("Close");
            Assert.IsFalse(Read<Transform>("rangeField").gameObject.activeSelf);
        }

        [UnityTest] public IEnumerator RemoteTowersAndLevels()
        {
            var plots=Read<List<Plot>>("plots");
            var hero=Read<Transform>("hero");
            hero.position=new Vector3(36,0,36);
            var before=hero.position;
            m.gold=20000;
            Call("BeginPlanning");
            Assert.AreEqual(12,plots.Count);
            for(int i=0;i<plots.Count;i++)
            {
                var plot=plots[i];
                int kind=i%3;
                Call("SelectPlot",plot);
                Assert.AreSame(plot,Read<Plot>("selected"));
                Assert.IsTrue(Read<LineRenderer>("rangeCircle").gameObject.activeSelf);
                var point=game.view.WorldToViewportPoint(plot.position);
                Assert.That(point.x,Is.InRange(.31f,1f));
                Assert.That(point.y,Is.InRange(.05f,.95f));
                for(int rank=0;rank<5;rank++)
                {
                    int gold=m.gold;
                    Assert.IsTrue((bool)Call("Build",plot,kind,rank));
                    Assert.AreEqual(gold-game.rules.Tower(kind)[rank].cost,m.gold);
                    Assert.AreEqual(rank+1,plot.level);
                }
                Assert.IsFalse((bool)Call("Build",plot,kind,5));
            }
            Assert.AreEqual(12,m.built);
            Assert.AreEqual(48,m.upgraded);
            Assert.AreEqual(Phase.Fighting,m.phase);
            float time=m.seconds;
            yield return null;
            Assert.Greater(m.seconds,time);
            Assert.IsTrue(Read<bool>("planning"));
            Assert.AreEqual(before,hero.position);
            Assert.AreEqual(12,Read<IDictionary>("spires").Count);
            m.xp=45;
            Call("CheckLevel");
            Assert.IsFalse(game.view.orthographic);
            Assert.IsFalse(Read<bool>("planning"));
            Assert.IsFalse(Read<LineRenderer>("rangeCircle").gameObject.activeSelf);
            while(Read<Progression>("talents").Choosing) Call("Pick",0);
        }

        [UnityTest] public IEnumerator RangerRelease()
        {
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,3);
            yield return Start();
            Time.captureDeltaTime=1f/60;
            var hero=Read<Transform>("hero");
            var bow=hero.GetComponentsInChildren<Transform>().First(t=>t.name=="HawkBow");
            var bolts=Read<IList>("bolts");
            var animator=Read<Animator>("animator");
            for(int shot=0;shot<3;shot++)
            {
                while(Read<float>("swing")>0) yield return null;
                Call("BeginAttack");
                Assert.IsTrue(Read<bool>("windingUp"));
                for(int i=0;i<14 && Read<bool>("windingUp");i++) yield return null;
                Assert.IsFalse(Read<bool>("windingUp"));
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Shoot"));
                Assert.AreEqual(1,bolts.Count);
                Assert.Greater(Vector3.Dot(bow.forward,hero.forward),.98f);
                Assert.Greater(Vector3.Dot(Get<Transform>(bolts[0],"body").forward,hero.forward),.999f);
                Call("ClearShots");
            }
        }

        [UnityTest] public IEnumerator BossDoesNotHideHero()
        {
            var hero=Read<Transform>("hero");
            hero.position=Vector3.forward*18;
            typeof(Session).GetField("pitch",Private).SetValue(game,12f);
            typeof(Session).GetField("yaw",Private).SetValue(game,0f);
            Call("Follow");
            var boss=Call("CreateEnemy",Breed.Boss,0,0f);
            var body=Get<Transform>(boss,"body");
            body.position=hero.position-Vector3.forward*5;
            var surface=body.GetComponentInChildren<SkinnedMeshRenderer>();
            var original=surface.sharedMaterial;
            yield return null;
            Call("ClearHeroView");
            Assert.IsTrue(Get<bool>(boss,"veiled"));
            Assert.AreEqual("Astra/Sightline",surface.sharedMaterial.shader.name);
            Call("BeginPlanning");
            Call("ClearHeroView");
            Assert.AreSame(original,surface.sharedMaterial);
            Call("Close");
            Call("ClearHeroView");
            Assert.IsTrue(Get<bool>(boss,"veiled"));
            body.position=hero.position+Vector3.forward*5;
            Call("ClearHeroView");
            Assert.IsFalse(Get<bool>(boss,"veiled"));
            Assert.AreSame(original,surface.sharedMaterial);
            Assert.AreEqual(12,game.view.transform.eulerAngles.x,.01f);
        }

        [UnityTest] public IEnumerator KeepDoesNotHideHero()
        {
            var hero=Read<Transform>("hero");
            hero.position=Vector3.forward*8;
            typeof(Session).GetField("pitch",Private).SetValue(game,19f);
            typeof(Session).GetField("yaw",Private).SetValue(game,0f);
            yield return null;
            var masonry=game.transform.Find("Core masonry").GetComponent<Renderer>();
            Assert.IsTrue(masonry.forceRenderingOff);
            Assert.IsTrue(Read<Renderer>("mantle").forceRenderingOff);
            var rings=Read<Transform[]>("dials");
            Assert.IsTrue(rings.All(r=>r.GetComponent<Renderer>().forceRenderingOff));
            Assert.AreEqual(19,game.view.transform.eulerAngles.x,.01f);
            hero.position=Vector3.forward*8+Vector3.right*7;
            yield return null;
            Assert.IsFalse(masonry.forceRenderingOff);
            Assert.IsFalse(Read<Renderer>("mantle").forceRenderingOff);
            Assert.IsTrue(rings.All(r=>!r.GetComponent<Renderer>().forceRenderingOff));
            Assert.AreEqual(19,game.view.transform.eulerAngles.x,.01f);
            var pad=Read<List<Plot>>("plots")[0];
            Assert.IsTrue((bool)Call("Build",pad,0,0));
            hero.position=pad.position+Vector3.forward*4;
            yield return null;
            Assert.AreEqual(19,game.view.transform.eulerAngles.x,.01f);
            Assert.IsTrue(game.transform.Find("InfernoKiln").GetComponent<Renderer>().forceRenderingOff);
        }

        [UnityTest] public IEnumerator HeroAttackTiming()
        {
            var hero=Read<Transform>("hero");
            var target=Call("CreateEnemy",Breed.Spore,0,0f);
            Get<Transform>(target,"body").position=hero.position+hero.forward*2;
            var hp=Get<Health>(target,"hp");
            Call("BeginAttack");
            Call("AdvanceAttack",.10f);
            Assert.AreEqual(50,hp.Value);
            Call("AdvanceAttack",.10f);
            Assert.Less(hp.Value,50);
            var after=hp.Value;
            Call("BeginAttack");
            Call("AdvanceAttack",.25f);
            Assert.AreEqual(after,hp.Value);
            var choice=typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic);
            choice.SetValue(null,1);
            yield return Start();
            Call("BeginAttack");
            Call("AdvanceAttack",.15f);
            Assert.AreEqual(0,Read<IList>("bolts").Count);
            Call("AdvanceAttack",.06f);
            Assert.AreEqual(1,Read<IList>("bolts").Count);
            Call("AdvanceAttack",.06f);
            Assert.AreEqual(1,Read<IList>("bolts").Count);
            yield return null;
            var rig=Read<Animator>("animator");
            Assert.IsTrue(rig.GetCurrentAnimatorStateInfo(0).IsName("Cast") ||
                          rig.GetNextAnimatorStateInfo(0).IsName("Cast"),"Cast must start on the first frame");
            yield return new WaitForSeconds(.10f);
            Assert.IsTrue(rig.GetCurrentAnimatorStateInfo(0).IsName("Cast"));
        }

        [UnityTest] public IEnumerator TowerAndHeroReactWithoutRecursiveDamage()
        {
            var plot=Read<List<Plot>>("plots")[0];
            m.gold=1000;
            Assert.IsTrue((bool)Call("Build",plot,1,0));
            var a=Call("CreateEnemy",Breed.Spore,0,0f);
            Get<Transform>(a,"body").position=plot.position+Vector3.right;
            Call("TickTowers",.1f);
            var effects=Get<StatusEffectController>(a,"status");
            Assert.AreEqual(ElementSource.Tower,effects.Chilled.source);
            Assert.IsTrue(effects.Chilled.Active);
            Read<Progression>("talents").ranks[(int)Talent.Fire]=1;
            float before=Get<Health>(a,"hp").Value;
            Call("HeroImpact",a,new DamageRoll(10));
            Assert.AreEqual(before-13.5f,Get<Health>(a,"hp").Value,.01f);
            Assert.AreEqual(Reaction.ThermalShock,effects.Last);
            var hero=Read<Transform>("hero");
            object Place(Breed breed,float x)
            {
                var foe=Call("CreateEnemy",breed,0,0f);
                Get<Transform>(foe,"body").position=hero.position+Vector3.right*x;
                Set(foe,"hp",new Health(500));
                return foe;
            }
            var b=Place(Breed.Runner,0);
            var c=Place(Breed.Spore,2.95f);
            var d=Place(Breed.Spore,3.05f);
            var boss=Place(Breed.Boss,-2);
            void Mark(object f,ElementType element)=>Call("Infuse",f,element,ElementSource.Tower,40f,2f,.25f,0f);
            Mark(c,ElementType.Lightning);
            Mark(b,ElementType.Fire);
            Mark(b,ElementType.Lightning);
            Assert.AreEqual(490,Get<Health>(b,"hp").Value);
            Assert.AreEqual(490,Get<Health>(c,"hp").Value);
            Assert.AreEqual(500,Get<Health>(d,"hp").Value);
            Assert.AreEqual(495,Get<Health>(boss,"hp").Value);
            Assert.AreEqual(Reaction.None,Get<StatusEffectController>(c,"status").Last);
            Mark(boss,ElementType.Ice);
            Mark(boss,ElementType.Fire);
            Assert.AreEqual(488,Get<Health>(boss,"hp").Value);
            Mark(d,ElementType.Lightning);
            Mark(d,ElementType.Ice);
            Call("Hurt",d,10f);
            Assert.AreEqual(488,Get<Health>(d,"hp").Value,.001f);
            Call("TickStatuses",d,3.1f);
            Call("Hurt",d,10f);
            Assert.AreEqual(478,Get<Health>(d,"hp").Value,.001f);
            yield return null;
        }

        [UnityTest] public IEnumerator FreezeStopsAndPooledEnemyStartsClean()
        {
            var target=Call("CreateEnemy",Breed.Runner,0,0f);
            var hero=Read<Transform>("hero");
            var point=hero.position+Vector3.forward*5;
            Get<Transform>(target,"body").position=point;
            for(int i=0;i<3;i++) Call("Infuse",target,ElementType.Ice,ElementSource.Tower,10f,2f,.3f,0f);
            Call("TickEnemies",.1f);
            Assert.AreEqual(0,Get<Animator>(target,"anim").speed);
            Assert.AreEqual(point,Get<Transform>(target,"body").position);
            Call("TickEnemies",.6f);
            Assert.Greater(Get<Animator>(target,"anim").speed,0);
            Call("Infuse",target,ElementType.Lightning,ElementSource.Hero,10f,0f,0f,0f);
            Assert.Greater(Get<StatusEffectController>(target,"status").ArmorReduction,0);
            Call("Hurt",target,99999f);
            Call("TickEnemies",.01f);
            Time.timeScale=8;
            yield return new WaitForSeconds(.92f);
            Call("Recycle");
            var next=Call("CreateEnemy",Breed.Runner,0,0f);
            Assert.AreSame(target,next);
            var state=Get<StatusEffectController>(next,"status");
            Assert.AreEqual(ElementType.None,state.Active);
            Assert.AreEqual(0,state.Cooldown+state.Slow+state.ArmorReduction);
            Assert.AreEqual(1,Get<Animator>(next,"anim").speed);
        }

        [UnityTest] public IEnumerator DebriefCountsOnlyAppliedDamageAndNewMatchStartsEmpty()
        {
            var a=Call("CreateEnemy",Breed.Spore,0,0f);
            Call("Hurt",a,10f);
            for(int i=0;i<3;i++) Call("TowerHit",a,10f,i);
            Call("ReactionHit",a,500f);
            Call("TowerHit",a,500f,2);
            Assert.AreEqual(1,m.kills);
            Assert.AreEqual(50,m.dealt,.001f);
            Assert.AreEqual(m.dealt,m.totals.Total,.001f);
            Assert.AreEqual(10,m.totals.squad);
            Assert.AreEqual(10,m.totals.reactionDamage);
            CollectionAssert.AreEqual(new[]{10f,10f,10f},m.totals.towers);
            Assert.AreEqual(0,new Match(game.rules).totals.Total);
            yield return null;
        }

        [UnityTest] public IEnumerator CombinedModifiers()
        {
            var talents=Read<Progression>("talents");
            foreach(var t in new[]{Talent.Volley,Talent.Fire,Talent.Ice,Talent.Spark,Talent.Blast})
                talents.ranks[(int)t]=1;
            var hero=Read<Transform>("hero");
            var a=Call("CreateEnemy",Breed.Spore,0,0f);
            var b=Call("CreateEnemy",Breed.Spore,0,0f);
            var c=Call("CreateEnemy",Breed.Spore,0,0f);
            Get<Transform>(a,"body").position=hero.position+hero.forward*3;
            Get<Transform>(b,"body").position=Get<Transform>(a,"body").position+hero.right*1.5f;
            Get<Transform>(c,"body").position=Get<Transform>(a,"body").position+hero.right*3;
            Call("HeroImpact",a,new DamageRoll(20f));
            Assert.AreEqual(21,Get<Health>(a,"hp").Value,.01f); // 22 direct and 7 thermal
            Assert.AreEqual(Reaction.ThermalShock,Get<StatusEffectController>(a,"status").Last);
            Assert.AreEqual(38,Get<Health>(b,"hp").Value,.01f);
            Assert.AreEqual(50,Get<Health>(c,"hp").Value,.01f);
            Assert.AreEqual(.1f,Get<StatusEffectController>(a,"status").Slow,.001f);
            Call("TickStatuses",a,3.2f);
            Assert.AreEqual(9,Get<Health>(a,"hp").Value,.01f);
            Call("TickStatuses",a,3f);
            Assert.AreEqual(9,Get<Health>(a,"hp").Value,.01f);
            // Both projectiles must connect even if the secondary shot crits for 16.5.
            Get<Health>(a,"hp").Heal(15,50);
            Call("Cast");
            Assert.AreEqual(2,Read<IList>("bolts").Count);
            Call("MoveBolts",.4f);
            Assert.IsFalse(Get<Health>(a,"hp").Alive);
            Assert.AreEqual(1,m.kills);
            Assert.AreEqual(0,Read<IList>("bolts").Count);
            yield return null;
        }

        [UnityTest] public IEnumerator MeadowAndPrismGeometry()
        {
            Material common=null;
            for(int i=0;i<4;i++)
            {
                var meadow=game.transform.Find("Wind meadow "+i);
                Assert.IsTrue(meadow);
                var surface=meadow.GetComponent<MeshRenderer>().sharedMaterial;
                if(i==0) common=surface;
                Assert.AreSame(common,surface);
                Assert.AreEqual("Astra/Meadow",surface.shader.name);
                Assert.IsTrue(surface.shader.isSupported);
                Assert.Greater(meadow.GetComponent<MeshFilter>().sharedMesh.vertexCount,500);
                Assert.AreNotSame(surface,game.transform.Find("Wildflowers and ruins "+i).GetComponent<MeshRenderer>().sharedMaterial);
            }
            var crystal=Read<Mesh>("iceCrystal");
            Assert.AreEqual(72,crystal.vertexCount);
            var vertices=crystal.vertices;
            var normals=crystal.normals;
            for(int i=0;i<vertices.Length;i+=3)
                Assert.Greater(Vector3.Dot(vertices[i],normals[i]),0,"Inward facet "+i);
            yield return null;
        }

        [UnityTest] public IEnumerator OrbitVisibilityKeepsWorldRadius()
        {
            var hero=Read<Transform>("hero");
            Read<Progression>("talents").ranks[(int)Talent.Orbit]=1;
            var camera=game.view.transform;
            var old=camera.position;
            camera.position=hero.position+Vector3.up+Vector3.forward*9;
            Call("Orbit",0f);
            var orb=(Transform)Read<IList>("satellitesHero")[0];
            var position=orb.position;
            float small=orb.localScale.x;
            camera.position=hero.position+Vector3.up+Vector3.right*9;
            Call("Orbit",0f);
            Assert.Greater(orb.localScale.x,small*1.9f);
            Assert.AreEqual(position,orb.position);
            Assert.AreEqual(2.55f,Vector3.Distance(hero.position+Vector3.up,position),.001f);
            camera.position=old;
            yield return null;
        }

        [UnityTest] public IEnumerator OrbitAndRain()
        {
            m.StartWave();
            var talents=Read<Progression>("talents");
            talents.ranks[(int)Talent.Orbit]=2;
            talents.ranks[(int)Talent.Meteor]=1;
            Call("TickModifiers",.01f);
            Assert.AreEqual(0,Read<IList>("falling").Count);
            var f=Call("CreateEnemy",Breed.Elite,0,0f);
            var hero=Read<Transform>("hero");
            Get<Transform>(f,"body").position=hero.position+Vector3.forward*2.55f;
            Call("TickModifiers",.01f);
            Assert.AreEqual(2,Read<IList>("satellitesHero").Count);
            Assert.AreEqual(2,Read<IList>("falling").Count);
            var health=Get<Health>(f,"hp");
            Assert.Less(health.Value,260);
            float first=health.Value;
            Call("TickModifiers",.02f);
            Assert.AreEqual(first,health.Value);
            Call("Rain",.8f);
            Assert.AreEqual(0,Read<IList>("falling").Count);
            Assert.LessOrEqual(health.Value,first-60);
            Call("Rain",1f);
            Assert.AreEqual(0,Read<IList>("falling").Count);
            Assert.Greater(Read<float>("rainTimer"),0);
            Call("Rain",Read<float>("rainTimer")-.05f);
            Call("Rain",.1f);
            Assert.AreEqual(2,Read<IList>("falling").Count);
            Call("ClearShots");
            Assert.AreEqual(0,Read<IList>("falling").Count);
            yield return null;
        }

        [UnityTest] public IEnumerator KnightEchoAndFourthKey()
        {
            var talents=Read<Progression>("talents");
            m.xp=20;
            Call("CheckLevel");
            var fourth=talents.options[3];
            Assert.AreEqual(Category.Utility,Progression.Group((Talent)fourth));
            Call("Pick",3);
            Assert.AreEqual(1,talents.ranks[fourth]);
            Assert.AreEqual(1,Time.timeScale);
            talents.ranks[(int)Talent.Volley]=1;
            var hero=Read<Transform>("hero");
            var f=Call("CreateEnemy",Breed.Elite,0,0f);
            Get<Transform>(f,"body").position=hero.position+hero.forward*2;
            Call("BeginAttack");
            Call("AdvanceAttack",.2f);
            float first=Get<Health>(f,"hp").Value;
            Assert.Less(first,260);
            Call("TickModifiers",.2f);
            Assert.Less(Get<Health>(f,"hp").Value,first);
            yield return null;
        }

        [UnityTest] public IEnumerator CriticalFeedback()
        {
            var talents=Read<Progression>("talents");
            var audio=Read<Soundscape>("sound");
            var target=Call("CreateEnemy",Breed.Armored,0,0f);
            var hero=Read<Transform>("hero");
            Get<Transform>(target,"body").position=hero.position+hero.forward*4;
            var hits=Read<System.Array>("hits");
            var heavy=talents.RollAttack(game.rules,game.rules.crit)*3;
            var light=talents.RollAttack(game.rules,0)*.5f;
            Assert.IsFalse(heavy.critical);
            Assert.IsTrue(light.critical);
            Call("HeroImpact",target,heavy);
            Assert.AreEqual(0,audio.Voice(Cue.Critical).volume);
            Call("HeroImpact",target,light);
            Assert.Greater(audio.Voice(Cue.Critical).volume,0);
            Assert.IsFalse(audio.Play(Cue.Critical),"Same-frame burst must not restart the sound");
            Call("Hurt",target,5f);
            Assert.AreEqual(2,Read<int>("nextHit"));
            var ordinary=hits.GetValue(0);
            var critical=hits.GetValue(1);
            Assert.IsFalse(Get<bool>(ordinary,"critical"));
            Assert.IsTrue(Get<bool>(critical,"critical"));
            Assert.AreEqual("52",Get<string>(ordinary,"label"));
            Assert.AreEqual("12!",Get<string>(critical,"label"));
            var color=(Color)critical.GetType().GetProperty("Tint").GetValue(critical);
            Assert.Greater(color.r,.95f);
            Assert.Less(color.g,.35f);
            Assert.Less(color.b,.35f);
            yield return null;
        }

        [UnityTest] public IEnumerator CriticalProjectile()
        {
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,1);
            yield return Start();
            var audio=Read<Soundscape>("sound");
            var hero=Read<Transform>("hero");
            var target=Call("CreateEnemy",Breed.Armored,0,0f);
            var other=Call("CreateEnemy",Breed.Armored,0,0f);
            var point=hero.position+hero.forward*4;
            Get<Transform>(target,"body").position=point;
            Get<Transform>(other,"body").position=point+hero.right*1.6f;
            var original=game.rules;
            game.rules=Object.Instantiate(original);
            try
            {
                game.rules.crit=2;
                Call("Cast");
                Assert.AreEqual(0,audio.Voice(Cue.Critical).volume);
                game.rules.crit=0;
                Call("MoveBolts",.4f);
                Assert.Greater(audio.Voice(Cue.Critical).volume,0);
                var hits=Read<System.Array>("hits");
                Assert.AreEqual(2,Read<int>("nextHit"));
                Assert.IsTrue(Get<bool>(hits.GetValue(0),"critical"));
                Assert.IsTrue(Get<bool>(hits.GetValue(1),"critical"));
            }
            finally
            {
                Object.Destroy(game.rules);
                game.rules=original;
            }
        }

        [UnityTest] public IEnumerator RiftMatchesStompAndCancels()
        {
            m.wave=4; // First boss wave. Ordinary waves have a zero boss HP multiplier.
            var player=Read<Transform>("hero");
            var boss=Call("CreateEnemy",Breed.Boss,0,0f);
            var body=Get<Transform>(boss,"body");
            body.position=player.position+Vector3.forward*(game.rules.stompRadius+.12f);
            var hp=Read<Health>("hp");
            float before=hp.Value;
            var edge=Read<LineRenderer>("boundary");
            var scar=Read<Transform>("scar");
            var teeth=Read<Transform>("fangs");
            Assert.IsTrue(Get<Health>(boss,"hp").Alive);
            var skin=Read<Material>("riftSkin");
            Assert.IsFalse(edge.gameObject.activeSelf);
            Set(boss,"slam",game.rules.warningTime);
            Call("Stomp",boss,game.rules.warningTime*.5f);
            Assert.AreSame(edge,Get<LineRenderer>(boss,"warning"));
            Assert.IsTrue(edge.gameObject.activeSelf);
            Assert.AreEqual(.5f,skin.GetFloat("_Charge"),.001f);
            Assert.AreEqual(game.rules.stompRadius,edge.GetPosition(0).magnitude,.001f);
            Assert.AreEqual(game.rules.stompRadius,scar.localScale.x,.001f);
            Call("Stomp",boss,game.rules.warningTime*.51f);
            Assert.AreEqual(before,hp.Value,"Standing just outside is safe");
            Assert.IsFalse(edge.gameObject.activeSelf);
            Assert.IsTrue(teeth.gameObject.activeSelf);
            yield return new WaitForSeconds(.84f);
            Call("TickRift");
            Assert.IsFalse(teeth.gameObject.activeSelf);
            Assert.IsFalse(scar.gameObject.activeSelf);
            body.position=player.position+Vector3.forward;
            Set(boss,"slam",game.rules.warningTime);
            Call("Stomp",boss,.12f);
            Assert.AreSame(edge,Get<LineRenderer>(boss,"warning"));
            Call("Hurt",boss,999999f);
            Assert.IsFalse(Get<Health>(boss,"hp").Alive);
            Assert.IsFalse(edge.gameObject.activeSelf);
            Assert.IsFalse(scar.gameObject.activeSelf);
            Assert.AreEqual(before,hp.Value);
        }

        [UnityTest] public IEnumerator RigsAndImpact()
        {
            var models=Read<GameObject[]>("models");
            foreach(var model in models)
            {
                var anim=model.GetComponentInChildren<Animator>();
                Assert.NotNull(anim.runtimeAnimatorController);
                Assert.GreaterOrEqual(anim.runtimeAnimatorController.animationClips.Length,4);
                foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Assert.NotNull(r.sharedMesh);
                    Assert.IsTrue(r.sharedMaterial.shader.isSupported);
                    Assert.NotNull(r.sharedMaterial.GetTexture("_BaseMap"));
                }
            }
            m.wave=4;
            var boss=Call("CreateEnemy",Breed.Boss,0,0f);
            var tr=Get<Transform>(boss,"body");
            tr.position=Read<Transform>("hero").position+Vector3.forward*3.5f;
            Set(boss,"slam",1.3f);
            Call("TickEnemies",.15f);
            Assert.IsNotNull(Get<LineRenderer>(boss,"warning"));
            var hp=Read<Health>("hp");
            Assert.AreEqual(100,hp.Value);
            Call("TickEnemies",1.1f);
            Assert.AreEqual(65.2f,hp.Value,.01f);
            Assert.AreEqual(1000,m.core.Value);
            var tank=Call("CreateEnemy",Breed.Armored,1,0f);
            var tankHP=Get<Health>(tank,"hp");
            float before=tankHP.Value;
            Call("Hurt",tank,50f);
            Assert.AreEqual(before-40,tankHP.Value,.001f);
            Call("Hurt",tank,9999f);
            Call("Hurt",tank,9999f);
            Call("UpdateLoot",true,.1f);
            Assert.AreEqual(112,m.gold);
            Assert.AreEqual(5,m.xp);
            yield return null;
        }

        [UnityTest] public IEnumerator ArcherAndCoreLoss()
        {
            m.StartWave();
            Read<Transform>("hero").position=new Vector3(30,0,30);
            var shooter=Call("CreateEnemy",Breed.Archer,0,0f);
            var tr=Get<Transform>(shooter,"body");
            tr.position=Vector3.back*8;
            Call("TickEnemies",.1f);
            Assert.AreEqual(Vector3.back*8,tr.position);
            Assert.AreEqual(1000,m.core.Value);
            Assert.AreEqual("Hit",Get<string>(shooter,"motion"));
            Call("TickEffects",1f);
            Assert.AreEqual(1000,m.core.Value,"No projectile before release");
            Call("TickEnemies",.33f);
            Call("TickEffects",1f);
            Assert.AreEqual(992,m.core.Value);
            m.core.Hit(992);
            yield return null;
            Assert.AreEqual(Phase.Defeat,m.phase);
            Assert.AreEqual(0,m.pending);
        }

        [UnityTest, Timeout(180000)] public IEnumerator OpeningComparison()
        {
            // Same paths, same simulation step and no hero damage for each element.
            for(int kind=0;kind<3;kind++)
            {
                if(kind!=0) yield return Start();
                Time.captureDeltaTime=.1f;
                Read<Transform>("hero").position=new Vector3(27,0,27);
                System.Array.Copy(WavePlan.Create(game.rules.waves,41),m.plans,m.plans.Length);
                var plots=Read<List<Plot>>("plots");
                var talents=Read<Progression>("talents");
                int last=-1,frames=0;
                while(!m.Finished && m.wave<2)
                {
                    if(talents.Choosing) Call("Pick",0);
                    if(m.phase==Phase.Waiting)
                    {
                        int lane=m.Plan.lanes[0];
                        var p=plots[lane*3];
                        if(m.gold>=game.rules.Tower(kind)[p.level].cost)
                            Assert.IsTrue((bool)Call("Build",p,kind,p.level));
                        m.StartWave();
                        last=lane;
                    }
                    Assert.Less(++frames,1600);
                    yield return null;
                    if(m.phase!=Phase.Fighting)
                        Debug.Log($"OPEN element={kind} lane={last} cleared={m.wave} hp={m.core.Value:F0} gold={m.gold} kills={m.kills} time={frames*.1f:F1}");
                }
                Assert.AreEqual(2,m.wave);
                Assert.AreEqual(20,m.kills);
                Assert.Greater(m.core.Value,800);
                Assert.AreEqual(2,m.built);
            }
        }

        [UnityTest, Timeout(220000)] public IEnumerator KnightRun()=>RunCampaign(0);
        [UnityTest, Timeout(220000)] public IEnumerator MageRun()=>RunCampaign(1);
        // Complete the seed 41, level-one matrix without changing the existing geared runs.
        [UnityTest, Timeout(220000)] public IEnumerator BarbarianForest()=>RunCampaign(2);
        [UnityTest, Timeout(220000)] public IEnumerator RangerForest()=>RunCampaign(3);
        [UnityTest, Timeout(220000)] public IEnumerator KnightPass()=>RunCampaign(0,41,false,Battlefield.Pass);
        [UnityTest, Timeout(220000)] public IEnumerator MagePass()=>RunCampaign(1,41,false,Battlefield.Pass);
        [UnityTest, Timeout(220000)] public IEnumerator RangerPassBase()=>RunCampaign(3,41,false,Battlefield.Pass);
        [UnityTest, Timeout(220000)] public IEnumerator KnightCaldera()=>RunCampaign(0,41,false,Battlefield.Caldera);
        [UnityTest, Timeout(220000)] public IEnumerator MageCaldera()=>RunCampaign(1,41,false,Battlefield.Caldera);
        [UnityTest, Timeout(220000)] public IEnumerator BarbarianCalderaBase()=>RunCampaign(2,41,false,Battlefield.Caldera);

        [UnityTest, Timeout(220000)] public IEnumerator KnightEast()=>RunCampaign(0,83);
        [UnityTest, Timeout(220000)] public IEnumerator MageEast()=>RunCampaign(1,83);
        [UnityTest, Timeout(220000)] public IEnumerator KnightEquipped()=>RunCampaign(0,127,true);
        [UnityTest, Timeout(220000)] public IEnumerator MageEquipped()=>RunCampaign(1,127,true);

        [UnityTest, Timeout(220000)] public IEnumerator BarbarianSnow()=>RunCampaign(2,41,false,Battlefield.Pass);
        [UnityTest] public IEnumerator TrainedUltimatesChangeCombatForEachHero()
        {
            for(int who=0;who<4;who++)
            {
                typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,who);
                yield return Start();
                var p=Read<HeroProfile>("profile");
                var money=Read<VillageLedger>("wallet");
                var vault=Read<CampaignSaveData>("account").progress.vault;
                var academy=Resources.Load<StudyBook>("StudyBook");
                p.Win(HeroProfile.MaxXP);
                for(int r=0;r<3;r++)
                {
                    var c=academy.Cost(12,r);
                    money.gold+=c.gold;
                    void Stock(LootKind type,int n)=>Assert.IsTrue(vault.Collect(new LootAward{
                        kind=type,quantity=n,source=LootSource.Elite,run="study",level="forest-05"},p));
                    Stock(c.plant,c.herbs);
                    Stock(c.rare,c.gems);
                    Assert.IsTrue(p.study.Train(12,r,p,academy,money,vault));
                }
                var hero=Read<Transform>("hero");
                hero.SetPositionAndRotation(Vector3.forward*8,Quaternion.identity);
                m.StartWave();m.timer=20;
                Health Target(float x,float z)
                {
                    var f=Call("CreateEnemy",Breed.Elite,0,0f);
                    Set(f,"max",5000f);
                    Set(f,"hp",new Health(5000));
                    Get<Transform>(f,"body").position=hero.position+new Vector3(x,0,z);
                    return Get<Health>(f,"hp");
                }
                var center=Target(0,who==3?27:4);
                var edge=who switch {0=>Target(-6.8f,0),1=>Target(-7.25f,4),2=>Target(-7.3f,0),_=>Target(12,10)};
                var far=Target(8,0);
                Assert.IsTrue((bool)Call("ActivateUltimate"));
                Assert.IsFalse((bool)Call("ActivateUltimate"));
                Assert.AreEqual(new[]{18,22,19,16}[who]*.85f,Read<float>("ultimateLeft"),.001f);
                Assert.Less(center.Value,5000);
                Assert.Less(edge.Value,5000);
                Assert.AreEqual(5000,far.Value);
                if(who==0)
                {
                    Assert.AreEqual(6.5f,Read<float>("shieldLeft"));
                    var body=Read<Health>("hp");
                    float before=body.Value;
                    Call("HitHero",40f);
                    Assert.AreEqual(10,before-body.Value,.001f);
                }
                if(who==1)
                {
                    var slow=Get<StatusEffectController>(foes[1],"status");
                    Assert.AreEqual(.65f,slow.Slow,.001f);
                    Assert.AreEqual(4.5f,slow.MagicDuration,.001f);
                }
                if(who==2)
                {
                    for(int i=0;i<3;i++)
                    {
                        float before=edge.Value;
                        Call("TickUltimate",.3f);
                        Assert.Less(edge.Value,before);
                    }
                    Assert.Zero(Read<int>("spins"));
                }
                if(who==3)
                {
                    Assert.AreEqual(7.8f,p.Ultimate.ArrowPower(50),.001f);
                    Assert.AreEqual(9.75f,p.Ultimate.ArrowPower(10),.001f);
                }
            }
        }

        [UnityTest] public IEnumerator FrontierAbilitiesRespectRangeAndVictoryCount()
        {
            for(int who=2;who<=3;who++)
            {
                typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,who);
                yield return Start();
                var hero=Read<Transform>("hero");
                hero.SetPositionAndRotation(Vector3.forward*18,Quaternion.identity);
                m.StartWave();
                m.timer=20;
                Health Target(Vector3 offset)
                {
                    var f=Call("CreateEnemy",Breed.Elite,0,0f);
                    Get<Transform>(f,"body").position=hero.position+offset;
                    return Get<Health>(f,"hp");
                }
                var front=Target(Vector3.forward*4);
                var behind=Target(Vector3.back*4);
                var far=Target(Vector3.forward*12);
                var outside=Target(Vector3.right*10);
                float start=front.Value;
                var profile=Read<HeroProfile>("profile");
                profile.Win(500);
                Assert.IsFalse((bool)Call("ActivateUltimate"));
                profile.Win(500);
                Assert.IsTrue((bool)Call("ActivateUltimate"));
                Assert.IsFalse((bool)Call("ActivateUltimate"));
                Assert.Less(front.Value,start);
                Assert.AreEqual(who==2,behind.Value<start);
                Assert.AreEqual(who==3,far.Value<start);
                Assert.AreEqual(start,outside.Value);
                if(who==2)
                {
                    Call("TickUltimate",.3f);
                    Call("TickUltimate",.3f);
                    Assert.AreEqual(0,Read<int>("spins"));
                }
                Assert.AreEqual(0,Read<HeroProfile[]>("profiles")[who==2?3:2].victories);
            }
        }
        [UnityTest, Timeout(220000)] public IEnumerator RangerEmber()=>RunCampaign(3,41,false,Battlefield.Caldera);
        [UnityTest, Timeout(220000)] public IEnumerator BarbarianEmber()=>RunCampaign(2,127,true,Battlefield.Caldera);
        [UnityTest, Timeout(220000)] public IEnumerator RangerSnow()=>RunCampaign(3,127,true,Battlefield.Pass);

        IEnumerator Arrive()
        {
            yield return null;
            yield return null;
            game=Object.FindAnyObjectByType<Session>();
            m=Read<Match>("match");
            foes=Read<IList>("foes");
            Assert.IsFalse(Read<bool>("saveError"));
        }

        [UnityTest, Timeout(360000)] public IEnumerator ForestChapterJourney()=>Journey(10);
        [UnityTest, Timeout(900000)] public IEnumerator FullChapterJourney()=>Journey(30);
        [UnityTest, Timeout(450000)] public IEnumerator ForestClassSamples()
        {
            for(int who=0;who<4;who++)
            {
                if(who>0) yield return Start();
                var account=Read<CampaignSaveData>("account");
                var levels=Resources.Load<CampaignDefinition>("ForestCampaign").levels;
                var hero=Read<HeroProfile[]>("profiles")[who];
                for(int index=0;index<10;index++)
                {
                    if(index!=0 && index!=5 && index!=9)
                    {
                        account.progress.Win("fixture-"+index,levels[index],hero,account.wallet,.8f,5,new Spoil(who,1,0));
                        continue;
                    }
                    Call("Load","MainMenu");
                    yield return Arrive();
                    Call("SelectHero",who);
                    Call("StartCampaign");
                    yield return Arrive();
                    Assert.AreEqual(levels[index].id,Read<LevelDefinition>("stage").id);
                    yield return RunCampaign(who,levels[index].seed,chapter:true);
                    account=Read<CampaignSaveData>("account");
                    hero=Read<HeroProfile>("profile");
                }
            }
        }
        IEnumerator Journey(int total)
        {
            Call("Load","MainMenu");
            yield return Arrive();
            Call("SelectHero",0);
            Assert.IsFalse((bool)Call("SelectChapter",1));
            Call("StartCampaign");
            yield return Arrive();
            int gold=0;
            for(int i=0;i<total;i++)
            {
                var level=Read<LevelDefinition>("stage");
                string region=new[]{"forest","pass","caldera"}[i/10];
                Assert.AreEqual($"{region}-{i%10+1:D2}",level.id);
                Assert.AreEqual(0,m.wave);
                Assert.AreEqual(0,m.souls);
                Assert.AreEqual(0,m.built);
                Assert.AreEqual(1,Read<Progression>("talents").Level);
                Assert.AreEqual(0,m.xp);
                Assert.AreEqual(game.rules.coreHP,m.core.Value);
                Assert.AreEqual(level.startingGold,m.gold);
                foreach(var plot in Read<List<Plot>>("plots"))
                    if(plot.blocked) Assert.IsFalse(m.Buy(plot,0,0));
                yield return RunCampaign(i==0?0:1,level.seed,arena:(Battlefield)(i/10),chapter:true);
                gold+=level.Reward(true);
                Call("FinishRun");
                Assert.AreEqual(gold,Read<VillageLedger>("wallet").gold);
                Assert.AreEqual(i+1,Read<CampaignSaveData>("account").progress.victories.Count);
                var vault=Read<CampaignSaveData>("account").progress.vault;
                Assert.AreEqual(i+1+(i+1)/10,vault.chests.Count);
                if(level.boss)
                {
                    Assert.AreEqual(1,vault.Count((LootKind)(10+level.chapter)));
                    Assert.AreEqual(Progression.LevelCap,Read<Progression>("talents").Level);
                }
                Debug.Log($"LOOT {level.id} count={vault.items.Count} gain={level.Reward(true)} xp={Read<CampaignReceipt>("receipt").experience}");
                if(i==total-1) break;
                if(i==0)
                {
                    Call("Load","MainMenu");
                    yield return Arrive();
                    Assert.AreEqual(1,Read<int>("selectedStage"));
                    Call("SelectHero",1);
                    Call("StartCampaign");
                    yield return Arrive();
                    Assert.AreEqual(0,Read<HeroProfile>("profile").experience);
                    Assert.AreEqual("forest-02",Read<LevelDefinition>("stage").id);
                    m.StartWave();
                    var lost=Read<CampaignSaveData>("account").progress.vault;
                    int oldOre=lost.Count(LootKind.Ore);
                    Call("CollectAwards",new List<LootAward>{new LootAward{kind=LootKind.Ore,quantity=3,level="forest-02",run="lost"}});
                    m.core.Hit(100000);
                    m.Resolve(0);
                    Call("FinishRun");
                    Assert.AreEqual(Phase.Defeat,m.phase);
                    Assert.AreEqual(oldOre+3,lost.Count(LootKind.Ore));
                    Assert.AreEqual(gold,Read<VillageLedger>("wallet").gold);
                }
                Call("ContinueBattle");
                yield return Arrive();
            }
            Assert.AreEqual(1,Read<HeroProfile[]>("profiles")[0].victories);
            Assert.AreEqual(total-1,Read<HeroProfile[]>("profiles")[1].victories);
            Assert.IsTrue(Read<BestRun[]>("records").All(r=>r==null));
        }

        [UnityTest] public IEnumerator DeathDissolvesAndPoolRestoresSkin()
        {
            var foe=Call("CreateEnemy",Breed.Spore,0,0f);
            var body=Get<Transform>(foe,"body");
            var renderer=body.GetComponentInChildren<SkinnedMeshRenderer>();
            var original=renderer.sharedMaterial;
            Call("Hurt",foe,999999f);
            Call("TickEnemies",.01f);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual("Astra/Sightline",renderer.sharedMaterial.shader.name);
            var block=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Assert.Greater(block.GetFloat("_Dissolve"),0);
            yield return new WaitForSeconds(.55f);
            Assert.AreSame(foe,Call("CreateEnemy",Breed.Spore,1,0f));
            Assert.AreSame(original,renderer.sharedMaterial);
            Assert.IsFalse(renderer.HasPropertyBlock());
        }

        [UnityTest, Timeout(3600000)] public IEnumerator Balance30Knight()=>BalanceJourney(0);
        [UnityTest, Timeout(3600000)] public IEnumerator Balance30Mage()=>BalanceJourney(1);
        [UnityTest, Timeout(3600000)] public IEnumerator Balance30Barbarian()=>BalanceJourney(2);
        [UnityTest, Timeout(3600000)] public IEnumerator Balance30Ranger()=>BalanceJourney(3);

        IEnumerator BalanceJourney(int who)
        {
            Assert.IsTrue(Read<bool>("isolated"),"Use Unity CLI batch mode with an isolated account");
            Assert.AreEqual(0,Read<CampaignSaveData>("account").progress.victories.Count);
            Call("Load","MainMenu");
            yield return Arrive();
            Call("SelectHero",who);
            Call("StartCampaign");
            yield return Arrive();
            int gold=0;
            for(int i=0;i<30;i++)
            {
                for(int attempt=1;attempt<=2;attempt++)
                {
                    var level=Read<LevelDefinition>("stage");
                    var hero=Read<HeroProfile>("profile");
                    Assert.AreEqual(i/10,level.chapter);
                    Assert.AreEqual(i%10+1,level.order);
                    Assert.AreEqual(who,hero.hero);
                    Assert.AreEqual(i,hero.victories);
                    Assert.AreEqual(0,m.wave+m.souls+m.built+m.xp);
                    Assert.AreEqual(game.rules.coreHP,m.core.Value);
                    Assert.AreEqual(1,Read<Progression>("talents").Level);
                    Assert.AreEqual(level.startingGold,m.gold);
                    int before=hero.experience;
                    game.view.enabled=false;
                    yield return RunCampaign(who,level.seed,false,(Battlefield)level.chapter,true,attempt);
                    Assert.IsFalse(Read<bool>("saveError") || Read<bool>("testRun"));
                    Assert.AreEqual(m.dealt,m.totals.Total,Mathf.Max(1f,m.dealt*.0001f));
                    if(m.phase!=Phase.Victory)
                    {
                        Assert.AreEqual(gold,Read<VillageLedger>("wallet").gold);
                        Assert.IsNull(Read<CampaignReceipt>("receipt"));
                        Assert.Less(attempt,2,"Repeat failed at "+level.id);
                        Call("ContinueBattle");
                        yield return Arrive();
                        continue;
                    }
                    var receipt=Read<CampaignReceipt>("receipt");
                    Assert.AreEqual(level.id,receipt.level);
                    Assert.AreEqual(who,receipt.hero);
                    Assert.AreEqual(level.Reward(true),receipt.gold);
                    Assert.AreEqual(hero.experience-before,receipt.experience);
                    gold+=receipt.gold;
                    Assert.AreEqual(gold,Read<VillageLedger>("wallet").gold);
                    Assert.AreEqual(i+1,Read<CampaignSaveData>("account").progress.victories.Count);
                    Assert.AreEqual(i+1+(i+1)/10,Read<CampaignSaveData>("account").progress.vault.chests.Count);
                    Assert.AreEqual(level.boss?1:0,m.bosses);
                    break;
                }
                if(i==29) break;
                Call("ContinueBattle");
                yield return Arrive();
            }
            Assert.AreEqual(30,Read<HeroProfile>("profile").victories);
        }

        void RecordBalance(int who,int attempt,int casts)
        {
            var level=Read<LevelDefinition>("stage");
            var receipt=Read<CampaignReceipt>("receipt");
            var stats=m.totals;
            var plots=Read<List<Plot>>("plots");
            int Towers(int kind)=>plots.Count(p=>p.kind==kind && p.level>0);
            var hero=Read<HeroProfile>("profile");
            int cards=Read<Progression>("talents").ranks.Sum();
            int drops=Read<int[]>("collected").Sum();
            int chests=Read<CampaignSaveData>("account").progress.vault.chests.Count(c=>c.level==level.id);
            var dmg=stats.towers;
            Debug.Log(System.FormattableString.Invariant($"QA01,{who},{level.id},{attempt},{m.phase},{m.seconds:F1},{m.core.Value:F1},{m.wave+1},{m.kills},{stats.deaths},{cards},{m.built},{m.upgraded},{Towers(0)},{Towers(1)},{Towers(2)},{casts},{stats.squad:F1},{dmg[0]:F1},{dmg[1]:F1},{dmg[2]:F1},{stats.reactionDamage:F1},{stats.reactions[0]},{stats.reactions[1]},{stats.reactions[2]},{m.gold},{receipt?.gold??0},{receipt?.experience??0},{hero.Level},{drops},{chests},{receipt?.itemHero??-1},{receipt?.slot??-1},{receipt?.rarity??-1},{m.seed}"));
        }

        [UnityTest, Timeout(240000)] public IEnumerator CampaignIncomeOnFirstRepeatAndDefeat()
        {
            Assert.IsTrue(Read<bool>("isolated"));
            int total=0;
            for(int i=0;i<4;i++)
            {
                Call("Load","MainMenu");
                yield return Arrive();
                Call("SelectHero",1);
                typeof(Session).GetField("selectedStage",Private).SetValue(game,i==0?0:1);
                Call("StartCampaign");
                yield return Arrive();
                var level=Read<LevelDefinition>("stage");
                Assert.AreEqual(i==0?"forest-01":"forest-02",level.id);
                game.view.enabled=false;
                if(i==3)
                {
                    m.core.Hit(100000);
                    m.Resolve(0);
                    Call("FinishRun");
                    Assert.AreEqual(Phase.Defeat,m.phase);
                    Assert.IsNull(Read<CampaignReceipt>("receipt"));
                }
                else
                {
                    yield return RunCampaign(1,level.seed,chapter:true,repeat:i==2);
                    var receipt=Read<CampaignReceipt>("receipt");
                    Assert.AreEqual(level.Reward(i<2),receipt.gold);
                    total+=receipt.gold;
                    Call("FinishRun");
                }
                Assert.IsFalse(Read<bool>("saveError"));
                Assert.AreEqual(total,Read<VillageLedger>("wallet").gold);
                Debug.Log(System.FormattableString.Invariant($"QA02_STORY,{level.id},{i},{m.phase},{m.seconds:F1},{total}"));
            }
            Assert.AreEqual(47+57+36,total);
        }

        [UnityTest, Timeout(1200000)] public IEnumerator SurvivalIncomeForest()=>SurvivalIncome(Battlefield.Forest);
        [UnityTest, Timeout(1200000)] public IEnumerator SurvivalIncomePass()=>SurvivalIncome(Battlefield.Pass);
        [UnityTest, Timeout(1200000)] public IEnumerator SurvivalIncomeCaldera()=>SurvivalIncome(Battlefield.Caldera);

        IEnumerator SurvivalIncome(Battlefield arena)
        {
            Assert.IsTrue(Read<bool>("isolated"));
            Call("Load","MainMenu");
            yield return Arrive();
            Call("SelectHero",1);
            typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,arena);
            Call("StartEndless");
            yield return Arrive();
            Assert.IsTrue(m.Endless);
            // Replace the random queue before the first purchase, leaving all combat rules intact.
            game.rules.seed=41;
            m=new Match(game.rules,Read<EndlessRules>("survival"),arena);
            typeof(Session).GetField("match",Private).SetValue(game,m);
            game.view.enabled=false;
            yield return RunCampaign(1,41,false,arena,true,1);
            var paid=Read<EndlessScore>("attempt");
            Assert.IsTrue(paid.closed);
            Assert.AreEqual(m.wave,paid.paid);
            Assert.AreEqual(paid.gold,Read<VillageLedger>("wallet").gold);
            Assert.AreEqual(0,Read<CampaignSaveData>("account").progress.victories.Count);
            Assert.Greater(paid.paid,0);
        }

        void LogPayout(string state)
        {
            var paid=Read<EndlessScore>("attempt");
            var rules=Read<EndlessRules>("survival");
            int expected=0;
            for(int w=1;w<=m.wave;w++) expected+=rules.Reward(game.Terrain,w,w%rules.bossEvery==0?1:0);
            Assert.AreEqual(expected,paid.gold);
            int built=0,raised=0;
            foreach(var p in Read<List<Plot>>("plots"))
            for(int t=0;t<p.level;t++)
            {
                int cost=game.rules.Tower(p.kind)[t].cost;
                if(t==0) built+=cost;else raised+=cost;
            }
            Assert.AreEqual(game.rules.gold+m.earned-m.gold,built+raised);
            Debug.Log(System.FormattableString.Invariant($"QA02,{game.Terrain},{state},{m.wave},{m.seconds:F1},{m.core.Value:F1},{m.kills},{paid.gold},{built},{raised},{m.gold},{Read<int[]>("collected").Sum()}"));
        }

        IEnumerator RunCampaign(int who,int seed=41,bool equipped=false,Battlefield arena=Battlefield.Forest,bool chapter=false,int attempt=0,bool repeat=false)
        {
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,who);
            typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,arena);
            if(!chapter) yield return Start();
            var talents=Read<Progression>("talents");
            var plots=Read<List<Plot>>("plots");
            var hero=Read<Transform>("hero");
            var yaw=typeof(Session).GetField("yaw",Private);
            var health=Read<Health>("hp");
            Assert.AreEqual(chapter?game.rules.gold:100,m.gold);
            Assert.IsTrue(game.champions[who].activeSelf);
            Random.InitState(seed);
            if(!chapter) System.Array.Copy(WavePlan.Create(game.rules.waves,seed),m.plans,m.plans.Length);
            Time.captureDeltaTime=.1f;
            int deaths=0,orders=0,ultimates=0;
            var profile=Read<HeroProfile>("profile");
            if(!chapter) Assert.AreEqual(1,profile.Level);
            Assert.IsTrue(profile.equipped.All(id=>id<0));
            if(equipped)
            {
                profile.Win(500);profile.Win(500);
                foreach(int item in new[]{0,2,4}) Assert.IsTrue(profile.Toggle(item));
                Assert.AreEqual(who==2?145:who==3?110:120,(float)typeof(Session).GetProperty("MaxHp",Private).GetValue(game));
                health.Heal(profile.ExtraHP,(float)typeof(Session).GetProperty("MaxHp",Private).GetValue(game));
            }
            bool alive=true;
            string name=new[]{"Knight","Mage","Barbarian","Ranger"}[who]+" "+arena;
            Assert.AreEqual(arena,game.Terrain);
            Assert.AreEqual(1,game.champions.Count(actor=>actor.activeSelf));
            Assert.IsTrue(game.champions[who].GetComponentInChildren<Animator>().isHuman);
            Assert.AreEqual(12,plots.Select(p=>p.position).Distinct().Count());
            while(!m.Finished)
            {
                if(talents.Choosing)
                {
                    int slot=System.Array.IndexOf(talents.options,(int)Talent.Engineer);
                    if(slot<0) slot=System.Array.IndexOf(talents.options,(int)Talent.Regeneration);
                    Call("Pick",slot<0?2:slot);
                    continue;
                }
                if(m.phase==Phase.Waiting)
                {
                    if(m.Endless && m.wave>0)
                    {
                        LogPayout("clear");
                        if(m.wave==40){Call("LeaveEndless");break;}
                    }
                    Debug.Log($"RUN {name} wave={m.wave+1} core={m.core.Value:F0} level={talents.Level} kills={m.kills} deaths={deaths} towers={m.built}");
                    // Skip walking between pads. Only classic simulations skip the intermissions.
                    for(int pad=0;pad<3;pad++)
                    for(int rank=0;rank<5;rank++)
                    foreach(int lane in m.Plan.lanes)
                    {
                        var plot=plots[lane*3+pad];
                        int kind=pad==0?0:pad==1?2:1;
                        if(attempt==1) kind=(pad+lane)%3;
                        if(!plot.blocked && plot.level==rank && m.gold>=game.rules.Tower(kind)[rank].cost)
                        {
                            Assert.IsTrue((bool)Call("Build",plot,kind,rank));
                            orders++;
                        }
                    }
                    if(!chapter || m.wave==0) m.StartWave();
                    else while(m.phase==Phase.Waiting) yield return null;
                }
                if(!health.Alive) health=Read<Health>("hp");
                if(alive && !health.Alive) deaths++;
                alive=health.Alive;
                if(alive)
                {
                    float best=float.MaxValue;
                    Vector3 target=Vector3.zero;
                    foreach(object f in foes)
                    {
                        if(!Get<Health>(f,"hp").Alive) continue;
                        var pos=Get<Transform>(f,"body").position;
                        float score=pos.magnitude+Vector3.Distance(pos,hero.position)*.35f;
                        if(score>=best) continue;
                        best=score;target=pos;
                    }
                    if(best<float.MaxValue)
                    {
                        var aim=target-hero.position;
                        if(aim.sqrMagnitude>.0001f)
                        {
                            hero.rotation=Quaternion.LookRotation(aim);
                            yaw.SetValue(game,hero.eulerAngles.y);
                        }
                        float range=talents.Range(who%2==1?game.rules.spellReach:game.rules.reach+(who==2?.6f:0));
                        if(aim.magnitude>range*.82f)
                        {
                            var dir=aim.normalized;
                            if(hero.position.magnitude<3.35f && Vector3.Dot(dir,hero.position.normalized)<-.34f)
                            {
                                var tangent=Vector3.Cross(Vector3.up,hero.position.normalized);
                                dir=Vector3.Dot(tangent,aim)>=0?tangent:-tangent;
                            }
                            Call("PlaceHero",hero.position+dir*(game.rules.speed*.1f*(1+profile.Speed+talents.Bonus(Talent.Steps))));
                        }
                        if(aim.magnitude<=range) Call("BeginAttack");
                        if(aim.magnitude<=(who%2==0?4.7f:18) && (bool)Call("ActivateUltimate")) ultimates++;
                    }
                }
                Assert.Less(m.seconds,m.Endless?3600:1500);
                yield return null;
            }
            if(m.Endless)
            {
                LogPayout(m.core.Alive?"retired":"defeat");
                yield break;
            }
            Debug.Log($"COMPLETE {name} seed={seed} equipped={equipped} result={m.phase} wave={m.wave+1} core={m.core.Value:F1} kills={m.kills} orders={orders} deaths={deaths} ultimates={ultimates} gold={m.gold} level={talents.Level} mastery={profile.Level} time={m.seconds:F1}");
            if(attempt>0)
            {
                RecordBalance(who,attempt,ultimates);
                if(m.phase==Phase.Defeat) yield break;
            }
            Assert.AreEqual(Phase.Victory,m.phase);
            if(chapter)
            {
                Assert.AreEqual(m.plans.Length,m.wave+1);
                Assert.AreEqual(m.plans.Sum(plan=>plan.queue.Length),m.kills);
                Assert.AreEqual(!repeat,Read<CampaignReceipt>("receipt").first);
                yield break;
            }
            Assert.AreEqual(20,m.wave+1);
            int gain=HeroProfile.Reward(m.core.Value/game.rules.coreHP,m.built)+50*(int)arena;
            Assert.AreEqual((equipped?1000:0)+gain,profile.experience);
            Assert.AreEqual(equipped?3:1,profile.victories);
            if(equipped) Assert.Greater(ultimates,0);
            else Assert.AreEqual(0,ultimates);
            Assert.AreEqual(860,m.kills);
        }

        [UnityTest, Timeout(180000)] public IEnumerator StartingBudgetSimulation()=>Budget(false);
        [UnityTest, Timeout(180000)] public IEnumerator AutomaticMageSimulation()=>Budget(true);

        IEnumerator Budget(bool mage)
        {
            // Automated build orders ignore player travel. No injected money, damage or health.
            if(mage)
            {
                var choice=typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic);
                choice.SetValue(null,1);
                yield return Start();
                Assert.IsTrue(game.champions[1].activeSelf);
            }
            var plots=Read<List<Plot>>("plots");
            var talents=Read<Progression>("talents");
            var hero=Read<Transform>("hero");
            hero.position=new Vector3(27,0,27);
            Assert.AreEqual(100,m.gold);
            System.Array.Copy(WavePlan.Create(game.rules.waves,41),m.plans,m.plans.Length);
            float began=Time.time;
            int builds=0;
            while(!m.Finished)
            {
                if(talents.Choosing)
                {
                    int option=System.Array.IndexOf(talents.options,(int)Talent.Engineer);
                    Call("Pick",option<0?(mage?2:3):option);
                }
                else
                {
                    if(m.phase==Phase.Waiting)
                    {
                        var lanes=m.Plan.lanes;
                        if(mage) hero.position=Quaternion.Euler(0,90*lanes[0],0)*new Vector3(1,0,4);
                        for(int pad=0;pad<3;pad++)
                        for(int rank=0;rank<5;rank++)
                        foreach(int lane in lanes)
                        {
                            var plot=plots[lane*3+pad];
                            int kind=pad==0?0:pad==1?2:1;
                            if(plot.level==rank && m.gold>=game.rules.Tower(kind)[rank].cost)
                            {
                                Assert.IsTrue((bool)Call("Build",plot,kind,rank));
                                builds++;
                            }
                        }
                        m.StartWave();
                    }
                    if(mage && hero.gameObject.activeSelf)
                    {
                        float best=float.MaxValue;
                        var aim=Vector3.zero;
                        foreach(object f in foes)
                        {
                            var pos=Get<Transform>(f,"body").position;
                            if(!Get<Health>(f,"hp").Alive || pos.sqrMagnitude>=best ||
                               Vector3.Distance(pos,hero.position)>talents.Range(game.rules.spellReach)) continue;
                            best=pos.sqrMagnitude; aim=pos-hero.position;
                        }
                        if(aim.sqrMagnitude>.001f)
                        {
                            hero.rotation=Quaternion.LookRotation(aim);
                            typeof(Session).GetField("yaw",Private).SetValue(game,hero.eulerAngles.y);
                            Call("BeginAttack");
                        }
                    }
                    Time.timeScale=mage?6:16;
                }
                Assert.Less(Time.time-began,1500,"Timed out on wave "+(m.wave+1));
                yield return null;
            }
            Debug.Log($"BUDGET mage={mage} result={m.phase} wave={m.wave+1} core={m.core.Value} kills={m.kills} orders={builds} gold={m.gold} earned={m.earned} souls={m.souls} dealt={m.dealt:F0} level={talents.Level} time={m.seconds:F1}");
            Assert.Greater(builds,0);
            if(mage) Assert.Greater(m.kills,8);
            Assert.AreEqual(m.core.Alive?Phase.Victory:Phase.Defeat,m.phase);
        }

        [UnityTest, Timeout(180000)] public IEnumerator FullDefenseCombat()
        {
            // Fixed stress loadout. All kills come from normal tower attack logic.
            m.gold=8880;
            var plots=Read<List<Plot>>("plots");
            for(int i=0;i<plots.Count;i++)
            {
                int element=i%3==0?0:i%3==1?2:1;
                for(int rank=0;rank<5;rank++)
                    Assert.IsTrue((bool)Call("Build",plots[i],element,rank));
            }
            Assert.AreEqual(0,m.gold);
            var talents=Read<Progression>("talents");
            var hero=Read<Transform>("hero");
            hero.position=new Vector3(30,0,30);
            float began=Time.time;
            int last=-1;
            while(!m.Finished)
            {
                if(talents.Choosing)
                {
                    int i=System.Array.IndexOf(talents.options,(int)Talent.Engineer);
                    Call("Pick",i<0?3:i);
                }
                else
                {
                    if(last!=m.wave)
                    {
                        last=m.wave;
                        Debug.Log($"DEFENSE wave={last+1} core={m.core.Value} kills={m.kills}");
                    }
                    if(m.phase==Phase.Waiting) m.StartWave();
                    Time.timeScale=16;
                }
                Assert.Less(Time.time-began,1500,"Stalled on wave "+(m.wave+1));
                yield return null;
            }
            Debug.Log($"DEFENSE result={m.phase} core={m.core.Value} kills={m.kills} seconds={Time.time-began}");
            Assert.AreEqual(Phase.Victory,m.phase);
            Assert.AreEqual(860,m.kills);
        }

        [UnityTest] public IEnumerator AllWavesWithAssistedDamage()
        {
            // Run real spawning, movement, tower logic, XP, death and recycling.
            // Test damage removes survivors so the run checks flow independently of balance.
            m.gold=10000;
            var plots=Read<List<Plot>>("plots");
            for(int i=0;i<plots.Count;i++)
                Assert.IsTrue((bool)Call("Build",plots[i],i%3,0));
            int bosses=0,peak=0,total=m.plans.Sum(p=>p.queue.Length);
            var talents=Read<Progression>("talents");
            for(int w=0;w<20;w++)
            {
                Assert.AreEqual(w,m.wave);
                m.StartWave();
                while(m.pending>0)
                {
                    int before=m.pending;
                    Call("Spawn");
                    Assert.Less(m.pending,before);
                }
                peak=Mathf.Max(peak,foes.Count);
                Assert.AreEqual(game.rules.waves[w].Total,foes.Count);
                Assert.LessOrEqual(foes.Count,80);
                for(int tick=0;tick<6;tick++)
                {
                    Call("TickEnemies",.1f);
                    Call("TickTowers",.1f);
                    Call("TickEffects",.1f);
                }
                foreach(object f in foes)
                {
                    if(Get<Breed>(f,"breed")==Breed.Boss) bosses++;
                    Call("Hurt",f,99999f);
                }
                yield return null;
                while(talents.Choosing) Call("Pick",1);
                Assert.AreEqual(0,foes.Count);
                Assert.AreEqual(w==19?Phase.Victory:Phase.Waiting,m.phase);
                // Advance the animation retirement clock for the following wave.
                Time.timeScale=15;
                yield return new WaitForSeconds(.85f);
                Time.timeScale=1;
            }
            Assert.AreEqual(80,peak);
            Assert.AreEqual(4,bosses);
            Assert.AreEqual(total,m.kills);
            Debug.Log($"CAMPAIGN waves=20 kills={m.kills} bosses={bosses} peak={peak}");
        }
    }
}

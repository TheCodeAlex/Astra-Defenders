using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;

namespace Astra.Tests
{
    public sealed class VillageChecks : InputTestFixture
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        Session session;
        T Read<T>(string field)=>(T)typeof(Session).GetField(field,Private).GetValue(session);
        object Call(string method,params object[] args)=>typeof(Session).GetMethod(method,Private).Invoke(session,args);

        [Test] public void WalletAndRanksPersist()
        {
            string key="Astra.Test."+System.Guid.NewGuid();
            try
            {
                var ledger=new VillageLedger();
                var trainee=new HeroProfile();
                Assert.IsFalse(ledger.Hire());
                Assert.IsFalse(ledger.Improve(trainee,Lesson.Power));
                ledger.gold=900;
                for(int i=0;i<3;i++)
                {
                    Assert.IsTrue(ledger.Improve(trainee,Lesson.Power));
                    Assert.IsTrue(ledger.Improve(trainee,Lesson.Armor));
                }
                Assert.IsFalse(ledger.Improve(trainee,Lesson.Armor));
                Assert.AreEqual(60,ledger.gold);
                Assert.IsTrue(ledger.Hire());
                Assert.AreEqual(0,ledger.gold);
                trainee.Save(key+"hero");
                ledger.Save(key);
                var trained=HeroProfile.Read(key+"hero");
                Assert.AreEqual(1.15f,trained.Damage,.001f);
                Assert.AreEqual(30,trained.ExtraHP);
                var other=new VillageLedger{gold=160};
                Assert.IsFalse(other.Improve(trained,Lesson.Focus));
                trained.Win(1000);
                Assert.IsTrue(other.Improve(trained,Lesson.Focus));
                Assert.IsTrue(other.Improve(trained,Lesson.Tempo));
                Assert.AreEqual(.96f,trained.Recovery,.001f);
                Assert.AreEqual(.04f,trained.Haste,.001f);
                ledger=VillageLedger.Read(key);
                Assert.IsTrue(ledger.Depart(2,Battlefield.Pass));
                ledger.Save(key);
                var saved=VillageLedger.Read(key);
                Assert.AreEqual(2,saved.lastHero);
                Assert.AreEqual(Battlefield.Pass,saved.lastMap);
                Assert.IsFalse(saved.Depart(2,Battlefield.Pass));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.DeleteKey(key+"hero");
            }
        }

        [Test] public void FavoriteAndGearAreIndependent()
        {
            string key="Astra.Temp."+System.Guid.NewGuid();
            try
            {
                var purse=new VillageLedger{gold=160};
                var p=new HeroProfile();
                Assert.IsTrue(purse.Improve(p,Lesson.Weapon));
                Assert.IsTrue(purse.Improve(p,Lesson.Charm));
                Assert.IsFalse(purse.Improve(p,Lesson.Weapon));
                Assert.IsTrue(purse.Choose(Favorite.Kit));
                Assert.IsFalse(purse.Choose((Favorite)12));
                Assert.IsFalse(purse.Choose(Favorite.Kit));
                p.Save(key+"hero");purse.Save(key);
                var hero=HeroProfile.Read(key+"hero");
                hero.favorite=VillageLedger.Read(key).favorite;
                Assert.AreEqual(.13f,hero.Speed,.0001f);
                Assert.AreEqual(.10f,hero.Haste,.0001f);
                Assert.AreEqual(1.04f,hero.Damage,.0001f);
                hero.favorite=Favorite.Owl;
                Assert.AreEqual(.03f,hero.Speed,.0001f);
                Assert.AreEqual(0,hero.Haste);
                Assert.AreEqual(1.14f,hero.Damage,.0001f);
                hero.favorite=Favorite.Bear;
                Assert.AreEqual(25,hero.ExtraHP);
                Assert.AreEqual(1.04f,hero.Damage,.0001f);
                Assert.IsTrue(purse.Choose(Favorite.None));
                Assert.AreEqual(0,purse.gold);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+"hero");
            }
        }

        [UnityTest] public IEnumerator PortalRestoresWorldLighting()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            var menuMist=RenderSettings.fogColor;
            var menuLight=RenderSettings.sun.color;
            Call("EnterVillage");
            var sky=RenderSettings.ambientSkyColor;
            var villageMist=RenderSettings.fogColor;
            var villageLight=RenderSettings.sun.color;
            float fogStart=RenderSettings.fogStartDistance;
            typeof(Session).GetField("testingClock",Private).SetValue(session,true);
            Assert.AreNotEqual(menuMist,villageMist);
            Assert.AreNotEqual(menuLight,villageLight);
            for(int i=0;i<3;i++)
            {
                Read<Transform>("traveller").position=Read<Transform>("gate").position;
                Call("Interact");
                Assert.IsTrue(Read<bool>("choosingHero"));
                Assert.AreEqual(menuMist,RenderSettings.fogColor);
                Assert.AreEqual(menuLight,RenderSettings.sun.color);
                Call("LeavePortal");
                yield return null;
                Assert.AreEqual(villageMist,RenderSettings.fogColor);
                Assert.AreEqual(villageLight,RenderSettings.sun.color);
                Assert.AreEqual(sky,RenderSettings.ambientSkyColor);
                Assert.AreEqual(fogStart,RenderSettings.fogStartDistance);
            }
        }

        [UnityTest] public IEnumerator TownLightsFollowCameraAndQuality()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Call("EnterVillage");
            var lights=session.GetComponentsInChildren<Light>(true);
            int Count(string name,bool enabledOnly=true)=>System.Array.FindAll(lights,l=>l.name==name &&
                (!enabledOnly || l.isActiveAndEnabled)).Length;
            var lanterns=System.Array.FindAll(session.GetComponentsInChildren<Transform>(true),t=>t.name=="Lantern halo");
            Assert.AreEqual(30,lanterns.Length);
            Assert.AreEqual(5,Count("Shop light",false));
            Assert.AreEqual(2,Count("Hearth light",false));
            Assert.AreEqual(0,Count("Hearth light"));
            Read<CampaignSaveData>("account").villageHour=23;
            Call("LightVillage");
            Call("UpdateTownLights");
            int previous=QualitySettings.GetQualityLevel();
            try
            {
                for(int q=0;q<4;q++)
                {
                    QualitySettings.SetQualityLevel(q);
                    Call("VillageCamera");
                    Assert.AreEqual(q>0?2:0,Count("Hearth light"));
                    Assert.AreEqual(q>1,Count("Shop light")>0);
                    Assert.AreEqual(q>0,System.Array.Exists(lanterns,t=>t.gameObject.activeInHierarchy));
                }
                Read<Transform>("traveller").position=Read<Transform>("gate").position;
                Call("Interact");
                Assert.Zero(Count("Hearth light")+Count("Shop light"));
                Assert.IsFalse(System.Array.Exists(lanterns,t=>t.gameObject.activeInHierarchy));
                Call("LeavePortal");
                Assert.AreEqual(2,Count("Hearth light"));
                Assert.AreEqual(lights.Length,session.GetComponentsInChildren<Light>(true).Length);
            }
            finally
            {
                QualitySettings.SetQualityLevel(previous);
                Call("VillageCamera");
            }
        }

        [UnityTest] public IEnumerator TownRouteRetriesAndSharesActivitySlots()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Call("EnterVillage");
            var people=Read<System.Array>("people");
            var busy=Read<System.Collections.Generic.HashSet<int>>("occupied");
            var first=people.GetValue(0);
            int Slot()=> (int)first.GetType().GetField("point").GetValue(first);
            Assert.AreEqual(12,busy.Count);
            Assert.IsFalse((bool)Call("Route",first,new Vector2(90,90),41));
            busy.Add(48);
            Call("PlanTrip",first,DailyAction.Eating);
            Assert.AreEqual(49,Slot());
            Call("PlanTrip",first,DailyAction.Resting);
            for(int i=48;i<60;i++) busy.Add(i);
            Call("PlanTrip",first,DailyAction.Eating);
            Assert.AreEqual(-1,Slot());
            busy.Remove(52);
            Read<CampaignSaveData>("account").villageHour=12.25f;
            Call("MoveMarket",2f);
            Assert.AreEqual(52,Slot());
        }

        [UnityTest] public IEnumerator BuildingHotkeysAndPathValidation()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Call("EnterVillage");
            void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
            Keys(Key.B);yield return null;
            Keys();yield return null;
            Assert.IsTrue(Read<bool>("yardOpen"));
            Assert.IsTrue(session.view.orthographic);
            var save=Read<CampaignSaveData>("account");
            var wallet=Read<VillageLedger>("wallet");
            wallet.gold=500;
            for(int i=0;i<3;i++) save.progress.vault.Collect(new LootAward{kind=(LootKind)i,
                run="yard-test",level="test",quantity=50},Read<HeroProfile[]>("profiles")[0]);
            Call("SelectLot",YardKind.Fence,-1);
            Call("ShiftLot",0,0);
            Assert.IsFalse((bool)Call("CommitYard"));
            Assert.AreEqual(500,wallet.gold);
            Call("SelectLot",YardKind.Workshop,-1);
            Keys(Key.R);yield return null;
            Keys();yield return null;
            Assert.IsTrue(Read<bool>("yardOpen"));
            Assert.IsTrue(Read<bool>("hasLot"));
            Assert.AreEqual(1,Read<Lot>("proposed").turn);
            Assert.IsTrue((bool)Call("CommitYard"),Read<string>("yardReason"));
            Assert.AreEqual(448,wallet.gold);
            Assert.IsFalse((bool)Call("CommitYard"));
            Call("CloseYard");
            Assert.IsFalse(session.view.orthographic);
            var door=save.village.lots[1].Door;
            Read<Transform>("traveller").position=Read<Transform>("gate").position+new Vector3(door.x,0,door.y);
            Call("Interact");
            Assert.IsTrue(Read<bool>("treasury"));
        }

        [UnityTest] public IEnumerator GardenHotkeysGrowthAndOrbit()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("isolated"));
            Call("EnterVillage");
            void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
            Keys(Key.G);yield return null;
            Keys();yield return null;
            Assert.IsTrue(Read<bool>("yardOpen"));
            Assert.AreEqual(YardKind.Garden,Read<Lot>("proposed").kind);
            var save=Read<CampaignSaveData>("account");
            Read<VillageLedger>("wallet").gold=50;
            foreach(var kind in new[]{LootKind.Wood,LootKind.Stone})
                save.progress.vault.Collect(new LootAward{kind=kind,run="garden",level="test",quantity=5},Read<HeroProfile[]>("profiles")[0]);
            Assert.IsTrue((bool)Call("CommitYard"),Read<string>("yardReason"));
            Call("CloseYard");
            var before=session.view.transform.position;
            Keys(Key.G);yield return null;
            Keys();yield return null;
            Assert.IsTrue(Read<bool>("gardenOpen"));
            Call("BuySeed");Call("PlantCrop");
            Assert.IsFalse(save.farm.slots[0].Empty);
            Call("InspectGarden",true);
            var mouse=InputSystem.AddDevice<Mouse>();
            yield return null;
            yield return null;
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(70,0));
            yield return null;
            Assert.Greater(Read<float>("gardenOrbit"),-12f);
            Assert.Greater(save.farm.slots[0].elapsed,0);
            Keys(Key.Escape);yield return null;
            Keys();yield return null;
            Assert.IsFalse(Read<bool>("gardenInspect"));
            Assert.IsTrue(Read<bool>("gardenOpen"));
            Assert.AreEqual(before,session.view.transform.position);
            Keys(Key.G);yield return null;
            Keys();yield return null;
            Assert.IsFalse(Read<bool>("gardenOpen"));
            Keys(Key.Escape);yield return null;
            Keys();yield return null;
            var elapsed=save.farm.slots[0].elapsed;
            yield return null;
            Assert.AreEqual(elapsed,save.farm.slots[0].elapsed);
        }

        [UnityTest] public IEnumerator BothDistrictsAllowWalkingAndSavedBuildings()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("isolated"));
            Call("EnterVillage");
            var data=Read<CampaignSaveData>("account");
            var centre=Read<Transform>("gate").position;
            var actor=Read<Transform>("traveller");
            Read<VillageLedger>("wallet").gold=200;
            for(int i=0;i<3;i++) data.progress.vault.Collect(new LootAward{kind=(LootKind)i,
                run="districts",level="test",quantity=35},Read<HeroProfile[]>("profiles")[0]);
            foreach(int side in new[]{-1,1})
            {
                var p=(Vector3)Call("ConstrainVillage",new Vector3(side*30,0,-1.9f));
                Assert.That(side*p.x,Is.InRange(25f,26f));
                actor.position=centre+p;
                Call("OpenYard");
                Call("SelectLot",YardKind.Lamp,-1);
                Call("ShiftLot",43*side,0);
                Assert.IsTrue((bool)Call("CommitYard"),Read<string>("yardReason"));
                Call("CloseYard");
            }
            var saved=JsonUtility.FromJson<VillageLayout>(JsonUtility.ToJson(data.village));
            Assert.IsTrue(saved.Valid());
            Assert.AreEqual(-43,saved.lots[1].x);
            Assert.AreEqual(43,saved.lots[2].x);
            Assert.IsTrue((bool)Call("Accessible",saved.lots));
        }

        [UnityTest] public IEnumerator HeroMaterialsAndStaffGesture()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("isolated"));
            var roster=Read<HeroProfile[]>("profiles");
            for(int id=0;id<4;id++)
            {
                Call("SetWorkshop",id);
                var actor=session.champions[id];
                for(int grade=-1;grade<3;grade++)
                {
                    if(grade>=0) for(int slot=0;slot<3;slot++)
                    {
                        var gear=new Spoil(id,slot,grade);
                        Assert.IsTrue(roster[id].Gain(gear));
                        Assert.IsTrue((bool)Call("WearLoot",gear));
                    }
                    yield return null;
                    int worn=0;
                    foreach(var r in actor.GetComponentsInChildren<Renderer>())
                    {
                        if(!r.enabled) continue;
                        foreach(var mat in r.sharedMaterials)
                        {
                            Assert.IsTrue(mat && mat.shader.isSupported && !mat.shader.name.Contains("Error"),r.name);
                            if(mat.HasProperty("_BaseMap")) Assert.IsNotNull(mat.GetTexture("_BaseMap"),r.name);
                        }
                        if(!r.name.StartsWith("Spoil")) continue;
                        var m=r.GetComponent<MeshFilter>().sharedMesh;
                        Assert.IsTrue(m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0),m.name);
                        worn++;
                    }
                    Assert.AreEqual(grade<0?0:3,worn,"hero "+id+" grade "+grade);
                    if(id!=1) continue;
                    var grip=actor.GetComponentInChildren<StaffGrip>();
                    Assert.IsNotNull(grip);
                    Call("PreviewPose",id);
                    for(int i=0;i<16;i++)
                    {
                        if(i==8) Call("PreviewPose",-1);
                        yield return null;
                        var delta=grip.transform.position-grip.head.position;
                        var side=Vector3.ProjectOnPlane(delta,grip.actor.up);
                        Assert.Greater(Vector3.Dot(side,grip.transform.up),0,"staff must tilt away from head");
                    }
                }
            }
        }

        [UnityTest] public IEnumerator ResidentArtAndOrbit()
        {
            var key=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Call("EnterVillage");
            var actors=Read<Transform[]>("locals");
            Assert.AreEqual(7,actors.Length);
            var bodies=new System.Collections.Generic.HashSet<Mesh>();
            for(int i=1;i<actors.Length;i++)
            {
                var parts=actors[i].GetComponentsInChildren<MeshFilter>();
                Assert.IsNull(actors[i].GetComponentInChildren<Animator>());
                for(int part=0;part<4;part++) Assert.IsTrue(bodies.Add(parts[part].sharedMesh));
            }
            var arm=Read<Transform[]>("mainArms")[1];
            var pose=arm.localRotation;
            var camera=session.view.transform.rotation;
            bool MouseLook()=>(bool)typeof(Session).GetProperty("VillageLook",Private).GetValue(session);
            Assert.IsTrue(MouseLook());
            yield return null;
            yield return null;
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(100,50));
            yield return new WaitForSecondsRealtime(.32f);
            Assert.AreEqual(13f,Read<float>("azimuth"),.1f);
            Assert.AreEqual(19.5f,Read<float>("tilt"),.1f);
            Assert.Greater(Quaternion.Angle(camera,session.view.transform.rotation),1);
            Assert.Greater(Quaternion.Angle(pose,arm.localRotation),.01f);
            Press(key.leftAltKey);
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(-60,-80));
            yield return null;
            Assert.IsFalse(MouseLook());
            Assert.AreEqual(13f,Read<float>("azimuth"),.1f);
            Assert.AreEqual(19.5f,Read<float>("tilt"),.1f);
            Release(key.leftAltKey);
            yield return null;
            Call("OpenYard");
            Assert.IsFalse(MouseLook());
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(250,-10));
            yield return null;
            Assert.AreEqual(13f,Read<float>("azimuth"),.1f);
            Call("CloseYard");
            Assert.IsTrue(MouseLook());
            yield return null;
            Press(key.homeKey);yield return null;Release(key.homeKey);
            Assert.Less(Quaternion.Angle(camera,session.view.transform.rotation),.2f);
            var player=Read<Transform>("traveller");
            var start=player.position;
            typeof(Session).GetField("azimuth",Private).SetValue(session,90f);
            Press(key.wKey);
            yield return new WaitForSecondsRealtime(.28f);
            Release(key.wKey);
            Assert.Greater(player.position.x,start.x);
            Assert.AreEqual(start.z,player.position.z,.03f);
        }

        [UnityTest] public IEnumerator PetsDetourAroundBuiltTowerAtWalkingSpeed()
        {
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("isolated"));
            var hero=Read<Transform>("hero");
            var plot=Read<System.Collections.Generic.List<Plot>>("plots")[0];
            var centre=plot.position=new Vector3(0,0,14);
            plot.kind=1;plot.level=1;
            Call("RaiseTower",plot);
            var offset=Vector3.right*1.52f-Vector3.forward*.85f;
            foreach(var pet in new[]{Favorite.Kit,Favorite.Owl,Favorite.Bear,Favorite.Fox,Favorite.Hare})
            {
                Read<HeroProfile>("profile").favorite=pet;
                hero.SetPositionAndRotation(centre-Vector3.right*3-offset,Quaternion.identity);
                Call("FollowPet",.02f);
                var model=Read<Transform>("petRoot");
                Assert.IsTrue(model && model.gameObject.activeSelf);
                Assert.IsEmpty(model.GetComponentsInChildren<Collider>());
                hero.position+=Vector3.right*6;
                float side=0;
                for(int i=0;i<80;i++)
                {
                    var previous=model.position;
                    Call("FollowPet",.05f);
                    Assert.LessOrEqual(Vector3.Distance(previous,model.position),.501f);
                    Assert.GreaterOrEqual(Vector3.Distance(centre,model.position),1.89f);
                    side=Mathf.Max(side,Mathf.Abs(centre.z-model.position.z));
                }
                Assert.Greater(side,1.85f);
                Assert.Less(Vector3.Distance(centre+Vector3.right*3,model.position),.2f);
                Assert.Less(Vector3.Distance(centre+Vector3.right*3-offset,hero.position),.001f);
            }
        }

        [UnityTest] public IEnumerator PetWalkAndSwitch()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Call("EnterVillage");
            var actor=Read<Transform>("traveller");
            var stops=Read<Transform[]>("locals");
            foreach(var kind in new[]{Favorite.Kit,Favorite.Owl,Favorite.Bear})
            {
                actor.position=stops[4].position+Vector3.back*1.35f;
                Call("Interact");
                Assert.AreEqual(4,Read<int>("visiting"));
                Assert.IsTrue((bool)Call("ChooseFavorite",kind));
                yield return null;
                var root=Read<Transform>("petRoot");
                Assert.IsTrue(root && root.gameObject.activeInHierarchy);
                Assert.AreEqual(kind,Read<Favorite>("petKind"));
                Assert.AreEqual(0,root.GetComponentsInChildren<Collider>().Length);
                var limbs=Read<Transform[]>("limbs");
                Assert.IsTrue(limbs[0] && limbs[1]);
                Assert.AreEqual(kind==Favorite.Kit,(bool)Read<Transform>("petTail"));
                Assert.IsTrue(Read<bool>("showingPet"));
                Press(keyboard.escapeKey);yield return null;Release(keyboard.escapeKey);
                yield return null;
                Assert.IsTrue(actor.gameObject.activeSelf && root.gameObject.activeSelf);
                Assert.IsFalse(Read<bool>("showingPet"));
                Assert.AreEqual(Vector3.one,root.localScale);
                Vector3 p=root.position;
                actor.position+=Vector3.left*2;
                Call("FollowPet",.1f);
                Assert.Greater(Vector3.Distance(p,root.position),.05f,$"{kind} owner={actor.position} pet={p} now={root.position} active={root.gameObject.activeSelf}");
                Assert.LessOrEqual(Vector3.Distance(p,root.position),1.01f);
                var hold=root.position;
                Call("FollowPet",0f);
                Assert.AreEqual(hold,root.position);
                foreach(var profile in Read<HeroProfile[]>("profiles")) Assert.AreEqual(kind,profile.favorite);
            }
            actor.position=stops[4].position+Vector3.back*1.35f;
            Call("Interact");
            Assert.IsTrue((bool)Call("ChooseFavorite",Favorite.None));
            yield return null;
            Assert.IsNull(Read<Transform>("petRoot"));
        }

        [UnityTest] public IEnumerator VanguardHitsOnlyTheFrontArcAfterWindup()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("isolated"));
            var money=Read<VillageLedger>("wallet");
            money.gold=500;
            Read<HeroProfile[]>("profiles")[2].Win(HeroProfile.MaxXP);
            Call("EnterVillage");
            var actor=Read<Transform>("traveller");
            actor.position=Read<Transform[]>("locals")[3].position+Vector3.back*1.35f;
            Call("Interact");
            Call("PreviewRecruit",2);
            Assert.IsTrue((bool)Call("Enlist",true,0));
            Assert.IsTrue((bool)Call("Purchase"));
            Assert.AreEqual(325,money.gold);
            Assert.IsFalse((bool)Call("Purchase"));
            Call("SelectHero",0);
            Call("StartSelected");
            yield return null;yield return null;
            session=Object.FindAnyObjectByType<Session>();
            var ally=Read<Transform>("ally");
            Assert.AreEqual("Бран",ally.name);
            Assert.AreEqual(1,Read<int>("allyRank"));
            var match=Read<Match>("match");
            match.StartWave();
            Health Spawn(Vector3 delta)
            {
                var foe=Call("CreateEnemy",Breed.Spore,0,0f);
                ((Transform)foe.GetType().GetField("body").GetValue(foe)).position=ally.position+delta;
                var hp=new Health(100);
                foe.GetType().GetField("hp").SetValue(foe,hp);
                return hp;
            }
            var aim=Spawn(Vector3.forward*2);
            var side=Spawn(Vector3.forward*2+Vector3.right*2);
            var behind=Spawn(Vector3.back*2.5f);
            var outside=Spawn(Vector3.forward*4);
            Call("TickAlly",.01f);
            Call("TickAlly",.17f);
            Call("AimCrossbow");
            Assert.AreEqual(0,match.dealt);
            Call("TickAlly",.04f);
            Call("AimCrossbow");
            Call("AimCrossbow");
            Assert.AreEqual(71,aim.Value,.001f);
            Assert.AreEqual(71,side.Value,.001f);
            Assert.AreEqual(100,behind.Value);
            Assert.AreEqual(100,outside.Value);
            Assert.AreEqual(58,match.dealt,.001f);
        }

        [UnityTest] public IEnumerator VillageToBattle()
        {
            var key=InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("isolated"));
            var money=Read<VillageLedger>("wallet");
            money.gold=240;
            Call("EnterVillage");
            var actor=Read<Transform>("traveller");
            var start=actor.position;
            Call("Interact");
            Assert.IsFalse(Read<bool>("choosingHero"));
            Press(key.wKey);
            yield return null;yield return null;
            Release(key.wKey);
            Assert.Greater(actor.position.z,start.z);
            var centre=Read<Transform>("gate").position;
            for(int i=1;i<=4;i++)
            {
                actor.position=Read<Transform[]>("locals")[i].position+Vector3.back*1.35f;
                yield return null;
                Assert.AreEqual(i,(int)Call("NearStop"),"in range");
                Press(key.eKey);yield return null;Release(key.eKey);
                Assert.AreEqual(i,Read<int>("visiting"));
                if(i==4) Assert.IsTrue((bool)Call("ChooseFavorite",Favorite.Kit));
                else Assert.IsTrue((bool)Call("Purchase"));
                if(i==3) Assert.IsFalse((bool)Call("Purchase"));
                yield return null;
                Press(key.escapeKey);yield return null;Release(key.escapeKey);
                yield return null;
                Assert.AreEqual(-1,Read<int>("visiting"),"closed");
            }
            Assert.AreEqual(20,money.gold);
            var profiles=Read<HeroProfile[]>("profiles");
            Assert.AreEqual(10,profiles[0].ExtraHP);
            Assert.AreEqual(0,profiles[1].ExtraHP);
            Assert.AreEqual(1.05f,profiles[0].Damage,.001f);
            actor.position=centre+Vector3.back*3;
            Call("Interact");
            Assert.IsTrue(Read<bool>("choosingHero"));
            Call("SelectHero",2);
            Call("LeavePortal");
            Assert.AreEqual(0,money.lastHero);
            Assert.IsTrue(money.contract);
            Call("Interact");
            Call("SelectHero",3);
            typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,Battlefield.Caldera);
            Call("StartSelected");
            yield return null;yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.AreEqual(3,money.lastHero);
            Assert.IsFalse(money.contract);
            Assert.AreEqual(3,Read<int>("owner"));
            Assert.AreEqual(.1f,Read<HeroProfile>("profile").Haste,.0001f);
            Assert.AreEqual(.1f,Read<HeroProfile>("profile").Speed,.0001f);
            Call("FollowPet",.02f);
            Assert.AreEqual(Favorite.Kit,Read<Favorite>("petKind"));
            Assert.IsTrue(Read<Transform>("petRoot").gameObject.activeSelf);
            var ally=Read<Transform>("ally");
            Assert.IsTrue(ally);
            Assert.IsTrue(Read<Transform>("allyWeapon"));
            var match=Read<Match>("match");
            match.StartWave();
            var foe=Call("CreateEnemy",(Breed)0,0,0f);
            var body=(Transform)foe.GetType().GetField("body").GetValue(foe);
            Assert.AreEqual(session.rules.EnemyHP((Breed)0,0)*1.16f,(float)foe.GetType().GetField("max").GetValue(foe),.001f);
            body.position=ally.position+Vector3.forward*5;
            Call("TickAlly",.01f);
            Call("AimCrossbow");
            Assert.AreEqual(0,match.dealt);
            Call("TickAlly",.11f);
            Call("AimCrossbow");
            Assert.AreEqual(0,match.dealt,"Bow must rise before release");
            Call("TickAlly",.05f);
            Assert.AreEqual(0,match.dealt,"Release waits for the grip pose");
            Call("AimCrossbow");
            Assert.AreEqual(19,match.dealt,.01f);
            Assert.Greater(Vector3.Dot(ally.forward,Read<Transform>("allyWeapon").forward),.999f);
            float dealt=match.dealt;
            Call("TickAlly",.1f);
            Call("AimCrossbow");
            Assert.AreEqual(dealt,match.dealt);
            Call("TickAlly",1.3f);
            Assert.AreSame(foe,Read<object>("allyTarget"));
            Call("Hurt",foe,99999f);
            float finalDamage=match.dealt;
            Call("TickAlly",.19f);
            Call("AimCrossbow");
            Assert.IsNull(Read<object>("allyTarget"));
            Assert.AreEqual(finalDamage,match.dealt);
            match.phase=Phase.Victory;
            Call("FinishRun");Call("FinishRun");
            Assert.AreEqual(260,Read<VillageLedger>("wallet").gold);
            Assert.AreEqual(480,Read<HeroProfile>("profile").experience);
            Call("Load","MainMenu");
            yield return null;yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(Read<bool>("inVillage"));
            Assert.AreEqual(3,Read<int>("owner"));
            Assert.AreEqual(260,Read<VillageLedger>("wallet").gold);
            Assert.AreEqual(Favorite.Kit,Read<VillageLedger>("wallet").favorite);
            Assert.AreEqual(Battlefield.Caldera,Read<VillageLedger>("wallet").lastMap);
            Assert.IsFalse(Read<VillageLedger>("wallet").contract);
        }
    }
}

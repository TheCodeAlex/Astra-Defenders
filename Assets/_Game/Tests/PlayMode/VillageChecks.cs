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
                Assert.AreEqual(17,RenderSettings.fogStartDistance);
            }
        }

        [UnityTest] public IEnumerator ResidentArtAndOrbit()
        {
            var key=InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            Call("EnterVillage");
            var actors=Read<Transform[]>("locals");
            Assert.AreEqual(5,actors.Length);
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
            Press(key.rKey);
            yield return new WaitForSecondsRealtime(.32f);
            Release(key.rKey);
            Assert.Greater(Quaternion.Angle(camera,session.view.transform.rotation),1);
            Assert.Greater(Quaternion.Angle(pose,arm.localRotation),.01f);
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
            var centre=start+Vector3.forward*7.6f;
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

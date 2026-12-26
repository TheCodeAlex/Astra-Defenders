using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astra.Tests
{
    public class SceneChecks
    {
        [UnityTest] public IEnumerator SelectThenStartWithSpoils()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Object.FindAnyObjectByType<Session>();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            object Call(string method,params object[] args)=>typeof(Session).GetMethod(method,flags).Invoke(menu,args);
            typeof(Session).GetField("isolated",flags).SetValue(menu,true);
            var profiles=(HeroProfile[])typeof(Session).GetField("profiles",flags).GetValue(menu);
            var choice=typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic);
            var map=typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic);
            try
            {
                typeof(Session).GetField("choosingHero",flags).SetValue(menu,true);
                for(int id=0;id<4;id++)
                {
                    Call("SelectHero",id);
                    Assert.IsTrue(menu.champions[id].activeSelf);
                    Assert.AreEqual("MainMenu",SceneManager.GetActiveScene().name);
                    Call("SetWorkshop",id);
                    for(int slot=0;slot<3;slot++)
                    for(int q=0;q<3;q++)
                    {
                        var item=new Spoil(id,slot,q);
                        Assert.IsFalse((bool)Call("WearLoot",item));
                        profiles[id].Gain(item);
                        Assert.IsTrue((bool)Call("WearLoot",item));
                        Assert.IsTrue(menu.champions[id].GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled && r.name==item.Model && r.GetComponent<MeshFilter>().sharedMesh));
                    }
                    Assert.IsFalse((bool)Call("WearLoot",new Spoil((id+1)%4,0,2)));
                    Call("SetWorkshop",-1);
                }
                map.SetValue(null,Battlefield.Pass);
                Call("StartSelected");
                yield return null;
                yield return null;
                var battle=Object.FindAnyObjectByType<Session>();
                Assert.IsFalse(battle.menu);
                Assert.IsTrue(battle.champions[3].activeSelf);
                Assert.AreEqual(Battlefield.Pass,battle.Terrain);
            }
            finally
            {
                choice.SetValue(null,0);
                map.SetValue(null,Battlefield.Forest);
            }
        }

        [UnityTest] public IEnumerator ForgeFollowsEquipmentAndRig()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Object.FindAnyObjectByType<Session>();
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(Session).GetField("isolated",flags).SetValue(menu,true);
            object Call(string method,params object[] args)=>typeof(Session).GetMethod(method,flags).Invoke(menu,args);
            var profiles=(HeroProfile[])typeof(Session).GetField("profiles",flags).GetValue(menu);
            var standard=new[]{"DawnBlade","CometStaff","MountainFang","HawkBow"};
            var variant=new[]{"DawnRapier","StormRod","TempestAxe","WindBow"};
            for(int i=0;i<4;i++)
            {
                var hero=menu.champions[i];
                Call("ShowHero",i);
                var before=hero.transform.rotation;
                Call("SetWorkshop",i);
                var renderers=hero.GetComponentsInChildren<MeshRenderer>(true);
                MeshRenderer Part(string name)=>renderers.Single(r=>r.name==name);
                var weapon=Part(standard[i]);
                var baseMesh=weapon.GetComponent<MeshFilter>().sharedMesh;
                var plate=Part("Lamellar");
                Assert.AreEqual("handslot.r",weapon.transform.parent.name);
                Assert.AreEqual("chest",plate.transform.parent.name);
                Assert.IsFalse(plate.enabled);
                Assert.AreEqual(1,weapon.transform.parent.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.enabled));
                Assert.IsFalse((bool)Call("Equip",i,3));
                foreach(int item in new[]{0,2,4}) Assert.IsTrue((bool)Call("Equip",i,item));
                Assert.IsTrue(plate.enabled);
                Assert.IsTrue(Part("SwiftCharm").enabled);
                for(int win=0;win<5;win++) profiles[i].Win(500);
                foreach(int item in new[]{1,3,5}) Assert.IsTrue((bool)Call("Equip",i,item));
                Assert.AreSame(weapon,Part(variant[i]));
                Assert.AreNotSame(baseMesh,weapon.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreSame(plate,Part("Aegis"));
                Assert.IsTrue(Part("StarCharm").enabled);
                Call("TurnHero",150f);
                Assert.Greater(Quaternion.Angle(before,hero.transform.rotation),145);
                Call("SetWorkshop",-1);
                Assert.Less(Quaternion.Angle(before,hero.transform.rotation),.1f);
                foreach(int item in new[]{1,3,5}) Assert.IsTrue((bool)Call("Equip",i,item));
                Assert.AreSame(baseMesh,weapon.GetComponent<MeshFilter>().sharedMesh);
                Assert.IsFalse(plate.enabled);
                Assert.AreEqual(renderers.Length,hero.GetComponentsInChildren<MeshRenderer>(true).Length);
                yield return null;
            }
        }

        [UnityTest] public IEnumerator ShrinesStayOutsidePaths()
        {
            var map=typeof(Session).GetField("map",BindingFlags.Static|BindingFlags.NonPublic);
            var old=map.GetValue(null);
            try
            {
                foreach(var terrain in new[]{Battlefield.Forest,Battlefield.Pass,Battlefield.Caldera})
                {
                    map.SetValue(null,terrain);
                    yield return SceneManager.LoadSceneAsync("Arena_01");
                    yield return null;
                    var game=Object.FindAnyObjectByType<Session>();
                    var shrines=game.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.EndsWith("Shrine")).ToArray();
                    Assert.AreEqual(16,shrines.Length);
                    Assert.IsNotNull(game.transform.Find("CoreLanterns"));
                    foreach(var r in shrines)
                    {
                        Assert.IsNull(r.GetComponent<Collider>());
                        Assert.IsNotNull(r.sharedMaterial.GetTexture("_BaseMap"));
                        Assert.IsTrue(game.pads.All(p=>Vector3.Distance(p.position,r.transform.position)>4));
                        foreach(var lane in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
                            for(int z=5;z<=45;z++)
                                Assert.Greater(Vector3.Distance(ArenaLayout.Road(terrain,lane,z),r.transform.position),4);
                    }
                }
            }
            finally {map.SetValue(null,old);}
        }

        [UnityTest] public IEnumerator LoadBothScenes()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Object.FindAnyObjectByType<Session>();
            Assert.IsTrue(menu.menu);
            Assert.AreEqual(4,menu.champions.Length);
            foreach(var hero in menu.champions)
            {
                var a=hero.GetComponentInChildren<Animator>(true);
                Assert.IsTrue(a.isHuman);
                Assert.IsNotNull(a.runtimeAnimatorController);
                foreach(var renderer in hero.GetComponentsInChildren<Renderer>(true))
                    Assert.AreEqual("Universal Render Pipeline/Lit",renderer.sharedMaterial.shader.name);
            }
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            var game=Object.FindAnyObjectByType<Session>();
            Assert.AreEqual(12,game.pads.Length);
            Assert.IsTrue(game.champions[0].activeSelf);
            Assert.IsFalse(game.champions[1].activeSelf);
            Assert.IsTrue(game.view.enabled);
            var active=game.champions[0].transform;
            Assert.IsTrue(System.Array.Exists(game.pads,p=>Vector3.Distance(active.position,p.position)<game.rules.interact));
            Assert.Greater(Vector3.Dot(active.position,active.forward),7);
            Assert.AreEqual(20,game.rules.waves.Length);
            Assert.AreEqual(6,game.rules.enemies.Length);
            Assert.IsNotNull(game.goblin);
            Assert.IsNotNull(game.coreGem);
        }
    }
}

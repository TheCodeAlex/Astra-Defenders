using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astra.Tests
{
    public class SceneChecks
    {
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

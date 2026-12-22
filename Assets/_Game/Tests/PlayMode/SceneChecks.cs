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
            var menu=Object.FindFirstObjectByType<Session>();
            Assert.IsTrue(menu.menu);
            foreach(var hero in menu.champions)
            {
                var a=hero.GetComponentInChildren<Animator>();
                Assert.IsTrue(a.isHuman);
                Assert.IsNotNull(a.runtimeAnimatorController);
                foreach(var renderer in hero.GetComponentsInChildren<Renderer>())
                    Assert.AreEqual("Universal Render Pipeline/Lit",renderer.sharedMaterial.shader.name);
            }
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            var game=Object.FindFirstObjectByType<Session>();
            Assert.AreEqual(12,game.pads.Length);
            Assert.IsTrue(game.champions[0].activeSelf);
            Assert.IsFalse(game.champions[1].activeSelf);
            Assert.IsTrue(game.view.enabled);
            Assert.AreEqual(3,game.rules.counts.Length);
            Assert.IsNotNull(game.goblin);
            Assert.IsNotNull(game.coreGem);
        }
    }
}

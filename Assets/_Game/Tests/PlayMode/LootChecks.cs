using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astra.Tests
{
    public class LootChecks
    {
        Session session;
        Match match;
        Health hp;
        Progression talents;
        Transform hero;
        List<Transform> orbs;
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        T Read<T>(string field)=>(T)typeof(Session).GetField(field,Private).GetValue(session);
        void Call(string method,params object[] args)=>typeof(Session).GetMethod(method,Private).Invoke(session,args);

        [UnitySetUp] public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Arena_01");
            yield return null;
            session=Object.FindAnyObjectByType<Session>();
            match=Read<Match>("match");
            hp=Read<Health>("hp");
            talents=Read<Progression>("talents");
            hero=Read<Transform>("hero");
            orbs=Read<List<Transform>>("orbs");
        }
        [TearDown] public void ResetClock()=>Time.timeScale=1;

        [UnityTest] public IEnumerator BountyUsesActualGainsAndRecycles()
        {
            int gold=match.gold,souls=match.souls;
            talents.ranks[(int)Talent.Gold]=3;
            talents.ranks[(int)Talent.Souls]=3;
            Call("DropReward",hero.position+Vector3.right*12,0f,20,20);
            var flask=orbs[0];
            var wisp=session.transform.Find("Bounty/AetherWisp");
            Assert.IsTrue(wisp && wisp.gameObject.activeInHierarchy);
            Assert.AreEqual("SpringVessel",flask.GetChild(0).name);
            var point=flask.position;
            Call("AnimateLoot");
            Assert.AreEqual(point,flask.position);
            Call("UpdateLoot",true,.1f);
            Assert.IsFalse(wisp.gameObject.activeInHierarchy);
            Assert.IsFalse(flask.gameObject.activeSelf);
            Assert.Greater(match.gold-gold,20);
            Call("DropReward",hero.position,0f,8,7);
            Assert.AreSame(flask,orbs[0]);
            Assert.IsTrue(wisp.gameObject.activeInHierarchy);
            hp.Hit(10);
            Call("UpdateLoot",false,1f);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(match.gold-gold,Read<int>("gainCoins"));
            Assert.AreEqual(match.souls-souls,Read<int>("gainSouls"));
            Assert.AreEqual(0,orbs.Count);
            Assert.AreEqual(1,Read<Stack<Transform>>("savedOrbs").Count);
            yield return null;
        }

        [UnityTest] public IEnumerator CrowdedLootPreservesHeroAndCredits()
        {
            var gold=match.gold;
            Call("DropReward",hero.position,0f,1,1);
            var first=session.transform.Find("Bounty");
            var point=first.position;
            for(int i=1;i<32;i++) Call("DropReward",hero.position,1f,1,1);
            Call("AnimateLoot");
            Assert.AreEqual(point,first.position);
            Assert.Less(first.localScale.x,.4f);
            Assert.GreaterOrEqual(orbs[0].localScale.x,.63f);
            Call("UpdateLoot",true,.1f);
            Assert.AreEqual(gold+32,match.gold);
            Call("DropReward",hero.position+Vector3.right*12,0f,1,1);
            Call("AnimateLoot");
            Assert.AreEqual(Vector3.one,first.localScale);
            Assert.AreEqual(Vector3.one,orbs[0].localScale);
            yield return null;
        }

        [UnityTest] public IEnumerator SharedVisualPreservesPickupRadiusAndIcon()
        {
            var start=hero.position;
            int gold=match.gold;
            int souls=match.souls;
            float radius=session.rules.pickup;
            Call("DropReward",start+Vector3.right*(radius-.3f),1f,7,0);
            Call("DropReward",start+Vector3.right*(radius+.3f),1f,0,9);
            Assert.AreEqual(1,Read<IList>("loot").Count);
            var art=session.transform.Find("Bounty");
            Assert.IsTrue(art.Find("AetherWisp").gameObject.activeSelf);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(gold+7,match.gold);
            Assert.AreEqual(souls,match.souls);
            Assert.AreEqual(1,Read<int>("pickupCount"));
            Assert.AreEqual(radius+.3f,art.position.x-start.x,.001f);
            Assert.IsFalse(art.GetChild(0).gameObject.activeSelf);
            hero.position+=Vector3.right;
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(souls+9,match.souls);
            Assert.IsFalse(art.gameObject.activeSelf);
            Assert.Zero(Read<int>("pickupCount"));
            Call("DropReward",start,1f,1,0);
            Assert.IsTrue(art.gameObject.activeSelf);
            Assert.IsFalse(art.Find("AetherWisp").gameObject.activeSelf);
            yield return null;
        }

        [UnityTest] public IEnumerator StackedRewardsRetainBonusesAcrossWaveClear()
        {
            int before=match.gold;
            var expected=new Match(session.rules);
            var control=new Progression(session.rules.growth);
            talents.ranks[(int)Talent.Gold]=control.ranks[(int)Talent.Gold]=2;
            talents.ranks[(int)Talent.Souls]=control.ranks[(int)Talent.Souls]=3;
            for(int i=0;i<720;i++)
            {
                var location=hero.position+Vector3.forward*10+Vector3.right*(i%3)*4;
                Call("DropReward",location,1f,i%7+1,i%3+1);
                control.Collect(expected,i%7+1,i%3+1);
            }
            Assert.AreEqual(3,Read<IList>("loot").Count);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(before,match.gold);
            Call("UpdateLoot",true,.1f);
            Call("UpdateLoot",true,.1f);
            Assert.AreEqual(expected.gold,match.gold);
            Assert.AreEqual(expected.souls,match.souls);
            Assert.AreEqual(expected.xp,match.xp);
            Assert.AreEqual(expected.earned,match.earned);
            Assert.Zero(Read<int>("pickupCount"));
            Assert.Zero(Read<IList>("loot").Count);
            yield return null;
        }

        [UnityTest] public IEnumerator LightningProtectsHeroWithoutFadingWarnings()
        {
            Call("Beam",hero.position+Vector3.left*3,hero.position+Vector3.right*3,2,1);
            Call("ClearHeroView");
            var arc=Read<Material>("lightningSkin");
            Assert.IsTrue(arc.shader.isSupported);
            Assert.AreEqual(1,arc.GetVector("_Focus").w);
            var warning=(Material)typeof(Session).GetMethod("RuneMaterial",Private).Invoke(session,new object[]{3,0});
            Assert.AreNotSame(arc,warning);
            Assert.AreEqual(0,warning.GetVector("_Focus").w);
            typeof(Session).GetField("planning",Private).SetValue(session,true);
            Call("ClearHeroView");
            Assert.AreEqual(0,arc.GetVector("_Focus").w);
            typeof(Session).GetField("planning",Private).SetValue(session,false);
            yield return null;
        }

        [UnityTest] public IEnumerator HealingIsLocalSingleUseAndCapped()
        {
            match.core.Hit(100);
            Call("Drop",hero.position,.051f);
            Assert.AreEqual(0,orbs.Count);
            Call("Drop",hero.position,.049f);
            Assert.AreEqual(1,orbs.Count);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(1,orbs.Count,"full HP must preserve orb");
            hp.Hit(30);
            Call("UpdateLoot",false,1f);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(80,hp.Value);
            Assert.AreEqual(0,orbs.Count);
            Assert.AreEqual(110,match.gold);
            Assert.AreEqual(4,match.xp);
            talents.ranks[(int)Talent.Healer]=4;
            talents.ranks[(int)Talent.Healing]=4;
            Call("Drop",hero.position,.24f);
            Call("Drop",hero.position,.26f);
            Assert.AreEqual(1,orbs.Count);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(100,hp.Value);
            hp.Hit(1);
            Call("Drop",hero.position,0f);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(100,hp.Value);
            Assert.AreEqual(900,match.core.Value);
            yield return null;
        }

        [UnityTest] public IEnumerator NoHealingOnClearOrDeath()
        {
            hp.Hit(50);
            Call("Drop",hero.position+Vector3.forward*10,0f);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(1,orbs.Count);
            Assert.AreEqual(100,match.gold);
            Call("UpdateLoot",true,1f);
            Assert.AreEqual(0,orbs.Count);
            Assert.AreEqual(50,hp.Value);
            Assert.AreEqual(105,match.gold);
            Assert.AreEqual(2,match.xp);
            hp.Hit(50);
            Call("Drop",hero.position,0f);
            Call("UpdateLoot",false,1f);
            Assert.AreEqual(1,orbs.Count);
            Assert.IsFalse(hp.Alive);
            Call("UpdateLoot",true,1f);
            Assert.IsFalse(hp.Alive);
            Assert.AreEqual(110,match.gold);
            yield return null;
        }

        [UnityTest] public IEnumerator ChoicesPauseAndResume()
        {
            match.StartWave();
            match.xp=49;
            Call("CheckLevel");
            float timer=match.timer;
            int pending=match.pending;
            yield return null;
            yield return null;
            Assert.AreEqual(0,Time.timeScale);
            Assert.AreEqual(timer,match.timer);
            Assert.AreEqual(pending,match.pending);
            Call("Pick",1);
            Assert.AreEqual(0,Time.timeScale);
            Call("Pick",2);
            Assert.AreEqual(1,Time.timeScale);
            Assert.AreEqual(3,talents.Level);
            Assert.AreEqual(5,match.xp);
            yield return null;
            Assert.Less(match.pending,pending);
        }
    }
}

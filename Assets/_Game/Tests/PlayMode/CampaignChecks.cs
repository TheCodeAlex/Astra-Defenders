using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Astra.Tests
{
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
            Time.timeScale=1;
            typeof(Session).GetField("choice",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,0);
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
            Assert.IsTrue(Read<Animator>("animator").GetCurrentAnimatorStateInfo(0).IsName("Cast"));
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
            Call("TickEffects",1f);
            Assert.AreEqual(992,m.core.Value);
            m.core.Hit(992);
            yield return null;
            Assert.AreEqual(Phase.Defeat,m.phase);
            Assert.AreEqual(0,m.pending);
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
                    Call("Pick",option<0?(mage?1:2):option);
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
            Debug.Log($"BUDGET mage={mage} result={m.phase} wave={m.wave+1} core={m.core.Value} kills={m.kills} orders={builds} gold={m.gold}");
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
                    Call("Pick",i<0?2:i);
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

using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace Astra.Tests
{
    public sealed class EndlessTests
    {
        Rules rules;
        EndlessRules mode;
        [SetUp] public void Setup()
        {
            rules=ScriptableObject.CreateInstance<Rules>();
            rules.seed=113;
            mode=Resources.Load<EndlessRules>("EndlessRules");
            Assert.IsNotNull(mode);
        }
        [TearDown] public void Teardown()=>Object.DestroyImmediate(rules);

        static void Clear(Match m)
        {
            m.StartWave();
            m.kills+=m.pending;
            if(m.Plan.bossLane>=0) m.bosses++;
            m.pending=0;
            m.Resolve(0);
        }

        [Test] public void EndlessRetainsOnlyCurrentQueueAndKeepsGoingAfterCap()
        {
            foreach(Battlefield map in System.Enum.GetValues(typeof(Battlefield)))
            {
                var m=new Match(rules,mode,map){xp=1000000};
                var growth=new Progression(rules.growth);
                growth.Check(m);
                while(growth.Choosing) growth.Choose(0,m);
                Assert.That(growth.Level,Is.EqualTo(25));
                for(int i=1;i<=1000;i++)
                {
                    Assert.That(m.Plan.queue.Length,Is.LessThanOrEqualTo(mode.waveLimit+1));
                    Assert.AreEqual(i%mode.bossEvery==0?1:0,m.Plan.queue.Count(b=>b==Breed.Boss));
                    if(m.Plan.bossLane>=0)
                        Assert.Greater(rules.EnemyHP(Breed.Boss,m.wave,m.CurrentWave),rules.enemies[5].health);
                    Clear(m);
                    growth.Check(m);
                    Assert.IsFalse(growth.Choosing);
                    Assert.AreEqual(Phase.Waiting,m.phase);
                }
                Assert.AreEqual(1000,m.wave);
                Assert.IsEmpty(m.plans);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnlySevenWavesPaidAfterReloadAndRetry(bool retired)
        {
            string key="Astra.Test.Endless."+System.Guid.NewGuid().ToString("N");
            try
            {
                var data=new CampaignSaveData();
                var heroes=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
                var records=new BestRun[4];
                var m=new Match(rules,mode);
                var run=data.endless.Begin(0,Battlefield.Forest);
                int initial=data.wallet.gold,expected=0;
                for(int wave=1;wave<=7;wave++)
                {
                    Clear(m);
                    Assert.IsTrue(data.endless.Pay(run.id,m,data.wallet,mode));
                    expected+=mode.Reward(Battlefield.Forest,wave,wave==5?1:0);
                    Assert.IsFalse(data.endless.Pay(run.id,m,data.wallet,mode));
                }
                data.Pack(heroes,records);
                CampaignStore.Write(data,key);
                data=CampaignStore.Read(key);
                Assert.IsFalse(data.endless.Pay(run.id,m,data.wallet,mode));
                m.StartWave();
                m.seconds=124;
                m.dealt=3104;
                if(retired) m.phase=Phase.Defeat;
                else {m.core.Hit(100000);m.Resolve(0);}
                Assert.IsTrue(data.endless.Finish(run.id,m,retired));
                Assert.IsFalse(data.endless.Finish(run.id,m,retired));
                CampaignStore.Write(data,key);
                data=CampaignStore.Read(key);
                Assert.AreEqual(7,data.endless.Latest.paid);
                Assert.AreEqual(retired,data.endless.Latest.retired);
                Assert.AreEqual(initial+expected,data.wallet.gold);
                Assert.AreEqual(124,data.endless.Best(0,Battlefield.Forest).seconds);
                Assert.IsNull(data.endless.Best(1,Battlefield.Forest));
                Assert.IsNull(data.endless.Best(0,Battlefield.Pass));
                Assert.IsEmpty(data.progress.victories);
                var next=data.endless.Begin(0,Battlefield.Forest);
                var retry=new Match(rules,mode);
                Clear(retry);
                Assert.IsFalse(data.endless.Pay(run.id,retry,data.wallet,mode));
                Assert.IsTrue(data.endless.Pay(next.id,retry,data.wallet,mode));
                Assert.AreEqual(initial+expected+mode.Reward(Battlefield.Forest,1,0),data.wallet.gold);
                Assert.AreEqual(7,data.endless.Best(0,Battlefield.Forest).paid);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key+".0");
                PlayerPrefs.DeleteKey(key+".1");
            }
        }

        [Test] public void PreviousProfileOpensWithCleanJournalAndItsOriginalArchive()
        {
            var data=new CampaignSaveData();
            data.Pack(Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray(),new BestRun[4]);
            data.archive[2]=JsonUtility.ToJson(new BestRun{waves=17,kills=582});
            data.wallet.gold=357;
            var raw=JsonUtility.ToJson(data);
            int begin=raw.IndexOf("\"endless\":",System.StringComparison.Ordinal);
            int end=raw.IndexOf("\"heroes\":",System.StringComparison.Ordinal);
            Assert.Greater(end,begin);
            var legacy=JsonUtility.FromJson<CampaignSaveData>(raw.Remove(begin,end-begin));
            Assert.IsTrue(legacy.Unpack(new HeroProfile[4],new BestRun[4]));
            Assert.AreEqual(357,legacy.wallet.gold);
            Assert.AreEqual(data.archive[2],legacy.archive[2]);
            Assert.IsEmpty(legacy.endless.records);
            Assert.IsEmpty(legacy.endless.history);
        }

        [Test] public void HistoryBoundedAndOriginalRecordRetained()
        {
            var j=new EndlessJournal();
            var wallet=new VillageLedger();
            for(int i=0;i<60;i++)
            {
                var m=new Match(rules,mode);
                var run=j.Begin(0,Battlefield.Forest);
                m.dealt=i==0?400:100;
                Clear(m);
                Assert.IsTrue(j.Pay(run.id,m,wallet,mode));
            }
            Assert.IsTrue(j.Valid());
            Assert.AreEqual(EndlessJournal.Limit,j.history.Count);
            Assert.AreEqual(400,j.Best(0,Battlefield.Forest).damage);
            Assert.Greater(mode.Reward(Battlefield.Caldera,5,1),mode.Reward(Battlefield.Forest,5,1));
            Assert.Greater(mode.Reward(Battlefield.Forest,5,1),mode.Reward(Battlefield.Forest,5,0));
        }
    }
}

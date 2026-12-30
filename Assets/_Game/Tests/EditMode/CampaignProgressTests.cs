using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace Astra.Tests
{
    public class CampaignProgressTests
    {
        CampaignDefinition chapter;
        string key;
        string[] heroes,records;
        [SetUp] public void Setup()
        {
            chapter=Resources.Load<CampaignDefinition>("ForestCampaign");
            key="Astra.Test."+System.Guid.NewGuid().ToString("N");
            heroes=Enumerable.Range(0,4).Select(i=>key+"hero"+i).ToArray();
            records=Enumerable.Range(0,4).Select(i=>key+"record"+i).ToArray();
        }
        [TearDown] public void Cleanup()
        {
            foreach(var k in heroes.Concat(records)) PlayerPrefs.DeleteKey(k);
            foreach(string suffix in new[]{".0",".1",".backup",".wallet"}) PlayerPrefs.DeleteKey(key+suffix);
            PlayerPrefs.Save();
        }

        [Test] public void ChapterPreservesClassicAndEndsInBoss()
        {
            var source=ScriptableObject.CreateInstance<Rules>();
            try
            {
                Assert.AreEqual(10,chapter.levels.Length);
                var progress=new CampaignProgress();
                var hero=new HeroProfile();
                for(int i=0;i<chapter.levels.Length;i++)
                {
                    Assert.AreEqual(i,chapter.Frontier(progress));
                    var level=chapter.levels[i];
                    Assert.AreEqual(i,chapter.IndexOf(level.id));
                    var runtime=level.CreateRules(source);
                    try
                    {
                        var battle=new Match(runtime);
                        Assert.GreaterOrEqual(battle.plans.Length,4);
                        Assert.AreEqual(i==9?1:0,battle.plans.Count(p=>p.bossLane>=0));
                        Assert.AreEqual(level.startingGold,battle.gold);
                        while(!battle.Finished)
                        {
                            battle.StartWave();
                            battle.pending=0;
                            battle.Resolve(0);
                        }
                        Assert.AreEqual(Phase.Victory,battle.phase);
                        progress.Win("win"+i,level,hero,new VillageLedger(),1,4,new Spoil(0,1,1));
                    }
                    finally {Object.DestroyImmediate(runtime);}
                }
                Assert.AreEqual(9,chapter.Frontier(progress));
                Assert.AreEqual(20,source.waves.Length);
                Assert.AreEqual(4,source.waves.Count(w=>w.Boss));
            }
            finally {Object.DestroyImmediate(source);}
        }

        [Test] public void FirstClearSharedDuplicateRequestAndStorage()
        {
            var progress=new CampaignProgress();
            var wallet=new VillageLedger();
            var knight=new HeroProfile(0);
            var mage=new HeroProfile(1);
            var level=chapter.levels[0];
            var drop=new Spoil(1,2,2);
            var first=progress.Win("a",level,knight,wallet,1,8,drop);
            Assert.AreSame(first,progress.Win("a",level,knight,wallet,1,8,drop));
            Assert.AreEqual(1,knight.victories);
            Assert.AreEqual(level.Reward(true),wallet.gold);
            Assert.AreEqual(0,progress.Claim(knight));
            Assert.AreEqual(1,progress.Claim(mage));
            Assert.AreEqual(0,progress.Claim(mage));
            Assert.IsFalse(progress.Win("b",level,mage,wallet,.5f,2,drop).first);
            Assert.AreEqual(2,mage.Copies(drop));
            Assert.AreEqual(level.Reward(true)+level.baseGold,wallet.gold);
            while(mage.ItemCount<CampaignProgress.Capacity) mage.Gain(drop);
            Assert.IsTrue(progress.Win("c",level,mage,wallet,.5f,2,drop).stored);
            Assert.AreEqual(0,progress.Claim(mage));
            Assert.AreEqual(1,progress.StoredFor(1));
            Assert.IsTrue(mage.Wear(drop));
            Assert.IsTrue(progress.Deposit(mage,drop));
            Assert.AreEqual(2,progress.Stored(drop));
            Assert.IsFalse(progress.Withdraw(knight,drop));
            Assert.IsTrue(progress.Withdraw(mage,drop));
            Assert.AreEqual(2,mage.Worn(2));
            var old=new Spoil(0,0,0);
            knight.Gain(old);
            knight.Wear(old);
            Assert.IsFalse(progress.Deposit(knight,old));
            knight.Gain(old);
            Assert.IsTrue(progress.Deposit(knight,old));
            Assert.AreEqual(1,knight.Copies(old));
            Assert.AreEqual(1,progress.Claim(knight));
            Assert.AreEqual(2,knight.Copies(old));
            Assert.IsTrue(progress.Valid());
        }

        [Test] public void MigrationPreservesEquippedCopiesAndRestoresLastValidSnapshot()
        {
            var p=new HeroProfile(2);
            var drop=new Spoil(2,1,2);
            p.Gain(drop);p.Gain(drop);p.Wear(drop);p.Win(700);p.Save(heroes[2]);
            new BestRun{waves=18,kills=670}.Write(records[2]);
            new VillageLedger{gold=55,lastHero=2}.Save(key+".wallet");
            var roster=new HeroProfile[4];
            var best=new BestRun[4];
            var data=CampaignStore.Import(records,roster,best,key,heroes,key+".wallet");
            Assert.IsTrue(PlayerPrefs.HasKey(key+".backup"));
            Assert.AreEqual(2,roster[2].Copies(drop));
            Assert.AreEqual(2,roster[2].Worn(1));
            Assert.AreEqual(700,roster[2].experience);
            Assert.AreEqual(18,JsonUtility.FromJson<BestRun>(data.archive[2]).waves);
            data.progress.Win("battle",chapter.levels[0],roster[2],data.wallet,1,2,drop);
            data.Pack(roster,best);
            CampaignStore.Write(data,key);
            var saved=CampaignStore.Read(key);
            Assert.IsTrue(saved.Unpack(roster,best));
            Assert.AreEqual(1,chapter.Frontier(saved.progress));
            saved.progress.Win("battle",chapter.levels[0],roster[2],saved.wallet,1,2,drop);
            Assert.AreEqual(3,roster[2].Copies(drop));
            Assert.AreEqual(55+chapter.levels[0].Reward(true),saved.wallet.gold);
            PlayerPrefs.SetString(key+".0","broken");
            var recovered=CampaignStore.Read(key);
            Assert.IsTrue(recovered.Unpack(roster,best));
            Assert.AreEqual(0,chapter.Frontier(recovered.progress));
            Assert.AreEqual(55,recovered.wallet.gold);
            Assert.AreEqual(2,roster[2].Copies(drop));
            Assert.AreEqual(2,HeroProfile.Read(heroes[2]).ItemCount);
        }

        [Test] public void RejectsBrokenLegacyInventoryWithoutReplacingIt()
        {
            PlayerPrefs.SetString(heroes[0],"{\"inventory\":[0]}");
            Assert.Throws<System.InvalidOperationException>(()=>CampaignStore.Import(records,new HeroProfile[4],
                new BestRun[4],key,heroes,key+".wallet"));
            Assert.IsNull(CampaignStore.Read(key));
            Assert.IsTrue(PlayerPrefs.HasKey(heroes[0]));
        }
    }
}

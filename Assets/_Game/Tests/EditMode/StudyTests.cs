using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Astra.Tests
{
    public sealed class StudyTests
    {
        StudyBook academy;
        CampaignSaveData data;
        HeroProfile[] roster;
        LootVault vault=>data.progress.vault;
        HeroProfile mage=>roster[1];
        string key;

        [SetUp] public void Setup()
        {
            key="Astra.Academy."+System.Guid.NewGuid().ToString("N");
            academy=Resources.Load<StudyBook>("StudyBook");
            data=new CampaignSaveData();
            roster=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
            data.progress.EnableInventory(roster,Resources.Load<LootBook>("TreasureBook"));
        }
        [TearDown] public void Cleanup()
        {
            PlayerPrefs.DeleteKey(key+".0");
            PlayerPrefs.DeleteKey(key+".1");
        }
        void Add(LootKind kind,int n)
        {
            Assert.IsTrue(vault.Collect(new LootAward{kind=kind,quantity=n,source=LootSource.Elite,
                run="academy",level="forest-05"},mage));
        }
        void Supply(Tuition c)
        {
            data.wallet.gold+=c.gold;
            Add(c.plant,c.herbs);
            Add(c.rare,c.gems);
        }
        bool Study(int id,int rank)=>mage.study.Train(id,rank,mage,academy,data.wallet,vault);
        void Reload()
        {
            data.Pack(roster,new BestRun[4]);
            CampaignStore.Write(data,key);
            data=CampaignStore.Read(key);
            Assert.IsTrue(data.Unpack(roster,new BestRun[4]));
        }

        [Test] public void AllThirteenSkillsHaveThreeRanksAndPersistPerHero()
        {
            mage.Win(HeroProfile.MaxXP);
            for(int i=0;i<=Studies.Ultimate;i++)
            {
                if(i!=Studies.Ultimate) Assert.IsTrue(mage.Toggle(i));
                for(int rank=0;rank<3;rank++)
                {
                    var c=academy.Cost(i,rank);
                    Supply(c);
                    Assert.IsTrue(Study(i,rank),$"skill {i}, rank {rank}");
                    Assert.IsFalse(Study(i,rank));
                    Assert.AreEqual(0,data.wallet.gold);
                    Assert.AreEqual(0,vault.Count(c.plant));
                    Assert.AreEqual(0,vault.Count(c.rare));
                }
                Assert.IsFalse(Study(i,3));
            }
            Reload();
            for(int i=0;i<=Studies.Ultimate;i++)
            {
                Assert.AreEqual(3,mage.study.Rank(i));
                foreach(var id in new[]{0,2,3}) Assert.Zero(roster[id].study.Rank(i));
            }
            Assert.IsTrue(mage.Has(7) && mage.Has(9) && mage.Has(11));
            Assert.AreEqual(1.22f,mage.Damage,.001f);
            Assert.AreEqual(.22f,mage.Haste,.001f);
            Assert.AreEqual(.13f,mage.Guard,.001f);
            Assert.AreEqual(27,mage.ExtraHP);
            Assert.AreEqual(.69f,mage.Recovery,.001f);
            Assert.AreEqual(22*.85f*.69f,mage.Ultimate.delay,.001f);
            Assert.IsTrue(mage.Toggle(0));
            Assert.AreEqual(1.27f,mage.Damage,.001f);
            Assert.AreEqual(.09f,mage.Haste,.001f);
            Assert.IsTrue(mage.Toggle(7));
            Assert.AreEqual(1.22f,mage.Damage,.001f);
        }

        [Test] public void FailedTrainingLeavesGoldAndStacksIntact()
        {
            var c=academy.Cost(0,0);
            Supply(c);
            var herb=vault.items.Single(a=>a.kind==c.plant);
            Assert.IsTrue(mage.Toggle(0));
            Assert.IsFalse(Study(0,0),"level");
            mage.Win(500);
            Assert.IsTrue(vault.Transfer(herb,roster[0],false));
            Assert.IsFalse(Study(0,0),"another hero's bag");
            Assert.IsTrue(vault.Transfer(herb,roster[0],true));
            Assert.IsTrue(mage.Toggle(0));
            Assert.IsFalse(Study(0,0),"not active");
            Assert.IsTrue(mage.Toggle(0));
            data.wallet.gold--;
            Assert.IsFalse(Study(0,0),"no gold");
            data.wallet.gold++;
            Assert.IsFalse(Study(-1,0));
            Assert.IsFalse(Study(13,0));
            Assert.IsFalse(Study(0,-1));
            Assert.AreEqual(c.gold,data.wallet.gold);
            Assert.AreEqual(c.herbs,vault.Count(c.plant));
            Assert.AreEqual(c.gems,vault.Count(c.rare));
            Assert.Zero(mage.study.Rank(0));
            Assert.IsTrue(Study(0,0));
            Supply(academy.Cost(0,1));
            mage.Win(2000);
            string before=JsonUtility.ToJson(vault);
            Assert.IsFalse(Study(0,0),"stale price");
            Assert.AreEqual(before,JsonUtility.ToJson(vault));
            Assert.IsTrue(Study(0,1));
        }

        [Test] public void ThirdLevelOpensUltimateWithoutPayingForFirstRank()
        {
            Supply(academy.Cost(12,0));
            mage.Win(999);
            Assert.IsFalse(mage.Unlocked || Study(12,0));
            mage.Win(1);
            Assert.IsTrue(mage.Unlocked);
            Assert.AreEqual(22,mage.Ultimate.delay);
            Assert.IsFalse(Study(12,0));
            mage.Win(500);
            Assert.IsTrue(Study(12,0));
            Assert.AreEqual(6.5f,mage.Ultimate.radius);
            Assert.AreEqual(3.5f,mage.Ultimate.duration);
            Assert.AreEqual(.325f,new Signature(mage,3).Slow(true),.001f);
        }

        [Test] public void OldAccountKeepsItsEquippedSkillsAndBasicLessons()
        {
            mage.Win(1000);
            mage.training=2;
            mage.focus=1;
            Assert.IsTrue(mage.Toggle(0));
            data.Pack(roster,new BestRun[4]);
            var json=JsonUtility.ToJson(data);
            int i=json.IndexOf(",\"studies\":",System.StringComparison.Ordinal);
            Assert.Greater(i,0);
            var legacy=JsonUtility.FromJson<CampaignSaveData>(json.Substring(0,i)+"}");
            Assert.IsTrue(legacy.Unpack(roster,new BestRun[4]));
            Assert.IsTrue(mage.Has(0));
            Assert.AreEqual(1.24f,mage.Damage,.001f);
            Assert.AreEqual(.96f,mage.Recovery,.001f);
            Assert.Zero(mage.Ultimate.rank);
        }
    }
}

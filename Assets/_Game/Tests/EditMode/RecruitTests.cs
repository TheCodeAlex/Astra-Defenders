using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Astra.Tests
{
    public sealed class RecruitTests
    {
        RecruitBook book;
        HeroProfile[] heroes;
        VillageLedger purse;

        [SetUp] public void Setup()
        {
            book=Resources.Load<RecruitBook>("RecruitBook");
            heroes=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
            purse=new VillageLedger{gold=9999};
        }

        [Test] public void RosterHasUniqueKeysAndMonotoneStats()
        {
            Assert.AreEqual(book.roster.Length,book.roster.Select(r=>r.id).Distinct().Count());
            Assert.AreEqual(3,book.roster.Select(r=>r.role).Distinct().Count());
            foreach(var r in book.roster)
            {
                Assert.IsTrue(r.Valid());
                for(int i=1;i<r.tiers.Length;i++)
                {
                    var before=r.tiers[i-1];var after=r.tiers[i];
                    Assert.Greater(after.level,before.level);
                    Assert.Greater(after.damage,before.damage);
                    Assert.Greater(after.range,before.range);
                    Assert.Less(after.period,before.period);
                }
            }
        }

        [Test] public void LegacyContractIsIvaAndConsumedOnlyOnce()
        {
            purse=JsonUtility.FromJson<VillageLedger>("{\"contract\":true,\"gold\":100}");
            Assert.IsTrue(purse.ValidCompany());
            Assert.AreEqual("Ива",book.ById(purse.contractId).title);
            Assert.AreEqual(0,purse.RecruitRank(0));
            Assert.IsFalse(book.RecruitFor(purse,heroes,0));
            Assert.IsTrue(purse.Depart(2,Battlefield.Pass));
            Assert.IsFalse(purse.Depart(2,Battlefield.Pass));
            Assert.IsTrue(book.RecruitFor(purse,heroes,0));
            Assert.AreEqual(40,purse.gold);
        }

        [Test] public void FailedContractAndTrainingCostNothing()
        {
            Assert.IsFalse(book.RecruitFor(purse,heroes,1));
            Assert.IsFalse(book.Promote(purse,heroes,2,0));
            Assert.IsFalse(book.Promote(purse,heroes,0,0));
            Assert.IsFalse(book.RecruitFor(purse,heroes,48));
            Assert.AreEqual(9999,purse.gold);
            heroes[1].Win(HeroProfile.MaxXP);
            purse.gold=74;
            Assert.IsFalse(book.RecruitFor(purse,heroes,2));
            Assert.IsFalse(book.Promote(purse,heroes,0,0));
            Assert.IsFalse(purse.contract);
            Assert.AreEqual(74,purse.gold);
            Assert.AreEqual(0,purse.RecruitRank(0));
        }

        [Test] public void PaidRanksAndContractSurviveAccountReloadAndHeroSwap()
        {
            var key="Astra.Drake."+System.Guid.NewGuid();
            try
            {
                heroes[3].Win(HeroProfile.MaxXP);
                var account=new CampaignSaveData{wallet=purse};
                account.progress.EnableInventory(heroes,Resources.Load<LootBook>("TreasureBook"));
                int gold=purse.gold;
                Assert.IsTrue(book.RecruitFor(purse,heroes,2));
                gold-=75;
                Assert.IsFalse(book.RecruitFor(purse,heroes,0));
                foreach(var r in book.roster)
                {
                    for(int i=0;i<RecruitBook.MaxRank;i++)
                    {
                        Assert.IsTrue(book.Promote(purse,heroes,r.id,i));
                        Assert.IsFalse(book.Promote(purse,heroes,r.id,i));
                        Assert.AreEqual(i+1,purse.RecruitRank(r.id));
                        gold-=r.tiers[i+1].price;
                        Assert.AreEqual(gold,purse.gold);
                    }
                    Assert.IsFalse(book.Promote(purse,heroes,r.id,3));
                }
                account.Pack(heroes,new BestRun[4]);
                CampaignStore.Write(account,key);
                var loaded=CampaignStore.Read(key).wallet;
                Assert.AreEqual(2,loaded.contractId);
                Assert.AreEqual(gold,loaded.gold);
                Assert.IsTrue(loaded.Depart(0,Battlefield.Forest));
                Assert.IsFalse(loaded.Depart(3,Battlefield.Caldera));
                foreach(var r in book.roster) Assert.AreEqual(3,loaded.RecruitRank(r.id));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key+".0");
                PlayerPrefs.DeleteKey(key+".1");
            }
        }
    }
}
using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace Astra.Tests
{
    public sealed class GardenTests
    {
        GardenBook book;
        LootBook loot;
        CampaignSaveData data;
        HeroProfile[] heroes;
        LootVault vault=>data.progress.vault;
        string key;
        System.Random random;
        [SetUp] public void Setup()
        {
            book=Resources.Load<GardenBook>("GardenBook");
            loot=Resources.Load<LootBook>("TreasureBook");
            key="Astra.Test.Garden."+System.Guid.NewGuid().ToString("N");
            data=new CampaignSaveData();
            heroes=Enumerable.Range(0,4).Select(n=>new HeroProfile(n)).ToArray();
            data.progress.EnableInventory(heroes,loot);
            data.village.lots.Add(new Lot{kind=YardKind.Garden,x=-12});
            random=new System.Random(812);
        }
        [TearDown] public void Cleanup()
        {
            PlayerPrefs.DeleteKey(key+".0");
            PlayerPrefs.DeleteKey(key+".1");
        }
        void Reload()
        {
            data.Pack(heroes,new BestRun[4]);
            CampaignStore.Write(data,key);
            data=CampaignStore.Read(key);
            Assert.IsTrue(data.Unpack(heroes,new BestRun[4]));
        }
        LootAward Seeds(int n)=>new LootAward{kind=LootKind.Seed,quantity=n,source=LootSource.Elite,run="test",level="forest-01"};

        LootAward Stock(LootKind type,int count)
        {
            var a=new LootAward{kind=type,quantity=count,source=LootSource.Garden,run="nursery",level="garden"};
            Assert.IsTrue(vault.Collect(a,heroes[0]));
            return a;
        }

        [Test] public void MeasureSeedToSaleForEachCrop()
        {
            var farm=data.farm;
            var hero=heroes[0];
            for(int i=0;i<book.crops.Length;i++)
            {
                var crop=book.crops[i];
                data.wallet.gold=book.seedPrice;
                Assert.IsTrue(farm.Buy(book,data.wallet,vault,hero));
                Assert.AreEqual(0,data.wallet.gold);
                Assert.IsTrue(farm.Plant(book,0,i,vault,hero,random));
                farm.Advance(book,crop.seconds-1);
                Assert.IsFalse(farm.Harvest(book,0,vault,hero));
                farm.Advance(book,1);
                Assert.IsTrue(farm.Harvest(book,0,vault,hero));
                Assert.IsTrue(new GardenTrade(GardenDeal.Sell,crop.amount,i).Accept(book,data.wallet,vault,hero));
                Assert.AreEqual(book.SellPrice(i,loot)*crop.amount,data.wallet.gold);
                Assert.Greater(data.wallet.gold,book.seedPrice);
                Debug.Log($"QA02_GARDEN,{crop.resource},{crop.seconds},{crop.amount},{data.wallet.gold-book.seedPrice}");
            }
        }

        [Test] public void TerracesRetainGrowingCropsAndSurviveReload()
        {
            data.wallet.gold=215;
            var wood=Stock(LootKind.Wood,15);
            Stock(LootKind.Stone,9);
            Stock(LootKind.Seed,12);
            Assert.IsTrue(data.farm.Plant(book,4,0,vault,heroes[0],random));
            data.farm.Advance(book,71);
            Assert.IsTrue(vault.Transfer(wood,heroes[1],false));
            Assert.IsFalse(data.farm.Expand(book,data,6));
            Assert.AreEqual(215,data.wallet.gold);
            Assert.IsTrue(vault.Transfer(wood,heroes[1],true));
            Assert.IsFalse(data.farm.Expand(book,data,9));
            Assert.IsTrue(data.farm.Expand(book,data,6));
            Assert.IsFalse(data.farm.Expand(book,data,6));
            Reload();
            Assert.AreEqual(9,data.farm.slots.Length);
            Assert.AreEqual(71,data.farm.slots[4].elapsed);
            Assert.IsTrue(data.farm.Expand(book,data,9));
            Assert.IsFalse(data.farm.Expand(book,data,12));
            Assert.Zero(data.wallet.gold);
            Assert.Zero(vault.Count(LootKind.Wood));
            Assert.Zero(vault.Count(LootKind.Stone));
            for(int i=0;i<12;i++)
                if(i!=4) Assert.IsTrue(data.farm.Plant(book,i,0,vault,heroes[0],random));
            data.farm.Advance(book,300);
            Reload();
            Assert.AreEqual(12,data.farm.Ready(book));
            for(int i=0;i<12;i++) Assert.IsTrue(data.farm.Harvest(book,i,vault,heroes[0]));
            Assert.AreEqual(36,vault.Count(LootKind.FireBloom));
            Assert.IsFalse(data.farm.Harvest(book,11,vault,heroes[0]));
        }

        [Test] public void TradeProtectsOtherBagsAndRejectsBadQuotes()
        {
            var goods=Stock(LootKind.FireBloom,5);
            Assert.IsTrue(vault.Transfer(goods,heroes[2],false));
            var sale=new GardenTrade(GardenDeal.Sell,3);
            var exchange=new GardenTrade(GardenDeal.Swap,1,0,1);
            Assert.IsFalse(sale.Accept(book,data.wallet,vault,heroes[0]));
            Assert.IsFalse(exchange.Accept(book,data.wallet,vault,heroes[0]));
            Assert.IsTrue(vault.Transfer(goods,heroes[2],true));
            Assert.IsFalse(new GardenTrade(GardenDeal.Swap,1,0,0).Accept(book,data.wallet,vault,heroes[0]));
            Assert.IsFalse(new GardenTrade(GardenDeal.Sell,-1).Accept(book,data.wallet,vault,heroes[0]));
            Assert.IsFalse(new GardenTrade(GardenDeal.Sell,3,7).Accept(book,data.wallet,vault,heroes[0]));
            data.wallet.gold=int.MaxValue;
            Assert.IsFalse(sale.Accept(book,data.wallet,vault,heroes[0]));
            data.wallet.gold=0;
            Assert.IsTrue(sale.Accept(book,data.wallet,vault,heroes[0]));
            Assert.IsTrue(exchange.Accept(book,data.wallet,vault,heroes[0]));
            Assert.IsFalse(exchange.Accept(book,data.wallet,vault,heroes[0]));
            Reload();
            Assert.AreEqual(15,data.wallet.gold);
            Assert.AreEqual(1,vault.Count(LootKind.IceRoot));
            Assert.Zero(vault.Count(LootKind.FireBloom));
        }

        [Test] public void FullWarehouseUsesOnlyExactRoomOrReleasedCell()
        {
            data.wallet.gold=100;
            Stock(LootKind.FireBloom,4);
            Stock(LootKind.Seed,98);
            for(int i=2;i<vault.StorageLimit;i++) Stock(LootKind.Wood,99);
            Assert.AreEqual(vault.StorageLimit,vault.Used(true));
            Assert.IsFalse(new GardenTrade(GardenDeal.Seeds,2).Accept(book,data.wallet,vault,heroes[0]));
            Assert.AreEqual(100,data.wallet.gold);
            Assert.IsTrue(data.farm.Buy(book,data.wallet,vault,heroes[0]));
            Assert.AreEqual(92,data.wallet.gold);
            Assert.AreEqual(99,vault.Count(LootKind.Seed));
            Assert.IsFalse(new GardenTrade(GardenDeal.Swap,1,0,1).Accept(book,data.wallet,vault,heroes[0]));
            Assert.AreEqual(4,vault.Count(LootKind.FireBloom));
            Assert.IsTrue(new GardenTrade(GardenDeal.Swap,2,0,1).Accept(book,data.wallet,vault,heroes[0]));
            Reload();
            Assert.AreEqual(2,vault.Count(LootKind.IceRoot));
            Assert.Zero(vault.Waiting);
            Assert.AreEqual(vault.StorageLimit,vault.Used(true));
        }

        [Test] public void SixCropsHaveThirtyModelsAndDistinctHarvest()
        {
            Assert.AreEqual(6,book.crops.Length);
            Assert.AreEqual(6,book.crops.Select(c=>c.resource).Distinct().Count());
            for(int i=0;i<6;i++)
            {
                var c=book.crops[i];
                Assert.Greater(c.seconds,0);
                Assert.That(c.amount,Is.InRange(1,loot.Get(c.resource).stack));
                Assert.That(c.seedChance,Is.InRange(0,100));
                for(int s=0;s<5;s++)
                {
                    var mesh=Resources.Load<GameObject>("Forge/"+Crop.Model(i,s));
                    Assert.Greater(mesh.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount,10);
                }
            }
        }

        [Test] public void SnapshotAtEveryStageHasNoOfflineGrowthOrDuplicateHarvest()
        {
            Assert.IsTrue(vault.Collect(Seeds(6),heroes[0]));
            for(int i=0;i<6;i++)
            {
                Assert.IsTrue(data.farm.Plant(book,i,i,vault,heroes[0],random));
                Assert.IsFalse(data.farm.Plant(book,i,i,vault,heroes[0],random));
            }
            Assert.Zero(vault.Count(LootKind.Seed));
            Assert.IsFalse(data.farm.Harvest(book,0,vault,heroes[0]));
            var bonus=data.farm.slots.Count(p=>p.bonusSeed);
            for(int stage=0;stage<5;stage++)
            {
                float target=new[]{0f,.19f,.46f,.77f,1f}[stage];
                foreach(var p in data.farm.slots) p.elapsed=target*book.crops[p.species].seconds;
                Reload();
                foreach(var p in data.farm.slots)
                {
                    Assert.AreEqual(stage,p.Stage(book));
                    Assert.AreEqual(target*book.crops[p.species].seconds,p.elapsed,.001f);
                }
            }
            for(int i=0;i<6;i++)
            {
                Assert.IsTrue(data.farm.Harvest(book,i,vault,heroes[0]));
                Assert.IsFalse(data.farm.Harvest(book,i,vault,heroes[0]));
            }
            Reload();
            Assert.AreEqual(bonus,vault.Count(LootKind.Seed));
            foreach(var c in book.crops) Assert.AreEqual(c.amount,vault.Count(c.resource));
            Assert.IsFalse(data.farm.Planted);
            Assert.IsFalse(data.farm.Harvest(book,0,vault,heroes[0]));
        }

        [Test] public void SharedSeedsRespectAnotherHeroesBagAndPrice()
        {
            var seeds=Seeds(2);
            vault.Collect(seeds,heroes[0]);
            Assert.IsTrue(vault.Transfer(seeds,heroes[1],false));
            Assert.IsFalse(data.farm.Plant(book,0,3,vault,heroes[0],random));
            Assert.IsFalse(data.farm.Buy(book,data.wallet,vault,heroes[0]));
            data.wallet.gold=book.seedPrice;
            Assert.IsTrue(data.farm.Buy(book,data.wallet,vault,heroes[0]));
            Assert.Zero(data.wallet.gold);
            Assert.IsFalse(data.farm.Plant(book,-1,3,vault,heroes[0],random));
            Assert.IsFalse(data.farm.Plant(book,0,6,vault,heroes[0],random));
            Assert.IsTrue(data.farm.Plant(book,0,3,vault,heroes[0],random));
            Assert.AreEqual(2,vault.Count(LootKind.Seed,1));
            Assert.IsFalse(data.farm.Advance(book,0));
            Assert.IsTrue(data.farm.Advance(book,book.crops[3].seconds));
            Assert.IsTrue(data.farm.Harvest(book,0,vault,heroes[0]));
            Assert.IsTrue(data.farm.Plant(book,0,2,vault,heroes[1],random));
            Assert.AreEqual(0,data.farm.slots[0].elapsed);
        }

        [Test] public void FullBagAndStoragePreserveBothOutputsAcrossReload()
        {
            vault.Collect(Seeds(1),heroes[0]);
            Assert.IsTrue(data.farm.Plant(book,0,5,vault,heroes[0],random));
            data.farm.slots[0].bonusSeed=true;
            data.farm.Advance(book,500);
            for(int i=0;i<CampaignProgress.Capacity+vault.StorageLimit;i++)
            {
                var item=Seeds(1);item.SetGear(new Spoil(0,0,0));
                vault.Collect(item,heroes[0]);
            }
            data.wallet.gold=100;
            Assert.IsFalse(data.farm.Buy(book,data.wallet,vault,heroes[0]));
            Assert.AreEqual(100,data.wallet.gold);
            Assert.IsTrue(data.farm.Harvest(book,0,vault,heroes[0]));
            Reload();
            Assert.AreEqual(2,vault.Waiting);
            Assert.IsFalse(data.farm.Harvest(book,0,vault,heroes[0]));
            Assert.IsTrue(vault.Expand(data.wallet));
            foreach(var a in vault.items.Where(a=>a.pending).ToArray())
                Assert.IsTrue(vault.Transfer(a,heroes[0],true));
            Reload();
            Assert.AreEqual(book.crops[5].amount,vault.Count(LootKind.BloodLotus));
            Assert.AreEqual(1,vault.Count(LootKind.Seed));
        }

        [Test] public void PreGardenAccountStartsWithSixFreeBeds()
        {
            data.Pack(heroes,new BestRun[4]);
            var json=JsonUtility.ToJson(data);
            string old=json.Replace("\"farm\":"+JsonUtility.ToJson(data.farm)+",","");
            Assert.AreNotEqual(json,old);
            var prior=JsonUtility.FromJson<CampaignSaveData>(old);
            Assert.IsTrue(prior.Unpack(heroes,new BestRun[4]));
            Assert.IsFalse(prior.farm.Planted);
            Assert.AreEqual(6,prior.farm.slots.Length);
        }
    }
}

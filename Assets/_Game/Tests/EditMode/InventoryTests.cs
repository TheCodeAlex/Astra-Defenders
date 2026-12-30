using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace Astra.Tests
{
    public sealed class InventoryTests
    {
        CampaignSaveData data;
        HeroProfile[] roster;
        LootVault v=>data.progress.vault;
        HeroProfile p=>roster[0];
        LootBook book;
        string key;
        [SetUp] public void Setup()
        {
            key="Astra.BagTest."+System.Guid.NewGuid().ToString("N");
            data=new CampaignSaveData();
            data.wallet.gold=500;
            book=Resources.Load<LootBook>("TreasureBook");
            roster=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
            data.progress.EnableInventory(roster,book);
        }
        [TearDown] public void Cleanup()
        {
            PlayerPrefs.DeleteKey(key+".0");
            PlayerPrefs.DeleteKey(key+".1");
        }
        void Reload()
        {
            data.Pack(roster,new BestRun[4]);
            CampaignStore.Write(data,key);
            data=CampaignStore.Read(key);
            Assert.IsTrue(data.Unpack(roster,new BestRun[4]));
        }
        LootAward Drop(int hero=0,int slot=0,int quality=1)
        {
            var a=new LootAward{run="run",level="forest-01",source=LootSource.Elite};
            a.SetGear(new Spoil(hero,slot,quality));
            return a;
        }
        LootAward Material(int amount)=>new LootAward{kind=LootKind.Wood,quantity=amount,run="run",level="forest-01"};
        [Test] public void UpgradedCopySurvivesTransferSaleAndReload()
        {
            var a=Drop();
            var b=Drop();
            Assert.AreEqual(20,a.Price(book));
            Assert.IsTrue(v.Collect(a,p) && v.Collect(b,p));
            Assert.IsTrue(v.Toggle(a,p));
            TemperFirst(a);
            Assert.AreEqual(1.09f,p.Damage,.0001f);
            Assert.IsFalse(v.Transfer(a,p,true));
            Assert.IsFalse(v.Sell(a,p,data.wallet,1));
            Assert.IsTrue(v.Toggle(b,p));
            Assert.AreEqual(1.08f,p.Damage,.0001f);
            Assert.IsTrue(v.Transfer(a,p,true));
            Assert.IsFalse(v.Transfer(a,roster[1],false));
            Reload();
            var saved=v.items.Single(x=>x.id==a.id);
            Assert.AreEqual(1,saved.upgrade);
            Assert.IsTrue(v.Transfer(saved,p,false));
            Assert.IsTrue(v.Toggle(saved,p));
            var other=v.items.Single(x=>x.id==b.id);
            Assert.IsTrue(v.Sell(other,p,data.wallet,1));
            Assert.IsFalse(v.Sell(other,p,data.wallet,1));
            Assert.IsFalse(v.Collect(other,p));
            Reload();
            Assert.AreEqual(1,p.Copies(a.Gear));
            Assert.AreEqual(a.id,v.items.Single(x=>x.worn).id);
            Assert.AreEqual(1.09f,p.Damage,.0001f);
            Assert.AreEqual(520,data.wallet.gold);
        }

        [Test] public void StacksNeverLoseUnitsOrConsumeAnotherBag()
        {
            var stack=Material(85);
            var extra=Material(10);
            Assert.IsTrue(v.Collect(stack,p) && v.Collect(extra,p));
            Assert.AreEqual(95,stack.quantity);
            Assert.IsFalse(v.Collect(extra,p));
            var piece=v.Split(stack,45);
            Assert.IsTrue(v.Transfer(piece,roster[1],false));
            Assert.IsFalse(v.Spend(LootKind.Wood,51,0));
            Assert.AreEqual(95,v.Count(LootKind.Wood,1));
            Assert.IsTrue(v.Transfer(piece,roster[1],true));
            Assert.IsTrue(v.Collect(Material(50),p));
            Assert.AreEqual(99,stack.quantity);
            var split=v.Split(stack,30);
            Assert.IsTrue(v.Place(split,v.items.Single(x=>x.quantity==46).cell));
            Assert.IsTrue(v.Place(stack,17));
            Reload();
            Assert.AreEqual(145,v.Count(LootKind.Wood));
            Assert.AreEqual(2,v.items.Count);
            Assert.AreEqual(69,v.items.Single(x=>x.cell==17).quantity);
            Assert.IsTrue(v.Sell(v.items.First(),p,data.wallet,4));
            Assert.AreEqual(141,v.Count(LootKind.Wood));
        }

        [Test] public void BothFullKeepSealedAndPendingAwardsUntilExpansion()
        {
            for(int i=0;i<CampaignProgress.Capacity+v.StorageLimit;i++) Assert.IsTrue(v.Collect(Drop(),p));
            var reserve=Drop();
            Assert.IsTrue(v.Collect(reserve,p));
            Assert.IsTrue(reserve.pending);
            var level=Resources.Load<CampaignDefinition>("ForestCampaign").levels[0];
            Assert.IsTrue(v.Seal("sealed",LootSource.FirstClear,level,new List<LootAward>{Drop(),Material(8)}));
            Assert.IsNull(v.Open("sealed",p));
            Assert.AreEqual(0,v.Count(LootKind.Wood));
            Reload();
            Assert.AreEqual(1,v.Waiting);
            Assert.AreEqual(1,v.chests.Count);
            Assert.IsTrue(v.Expand(data.wallet));
            var entry=v.items.Single(x=>x.pending);
            Assert.IsTrue(v.Transfer(entry,p,true));
            Assert.IsFalse(v.Transfer(entry,p,true));
            RewardChest first=null,second=null;
            Parallel.Invoke(()=>first=v.Open("sealed",p),()=>second=v.Open("sealed",p));
            Assert.AreNotEqual(first==null,second==null);
            Reload();
            Assert.AreEqual(8,v.Count(LootKind.Wood));
            Assert.AreEqual(0,v.Waiting);
            Assert.AreEqual(75,v.Used(true));
            Assert.AreEqual(96,v.StorageLimit);
            Assert.AreEqual(24,v.Used(false,0));
            Assert.IsNull(v.Open("sealed",p));
        }

        [Test] public void OldReceiptAndTwoEquippedCopiesMigrateOnce()
        {
            data=new CampaignSaveData();
            var level=Resources.Load<CampaignDefinition>("ForestCampaign").levels[0];
            var drop=new Spoil(0,1,1);
            p.Gain(drop);p.Gain(drop);p.Wear(drop);
            data.progress.Win("old",level,p,data.wallet,1,5,drop);
            Assert.IsTrue(v.Collect(Drop(1),p));
            data.progress.EnableInventory(roster,book);
            Reload();
            data.progress.EnableInventory(roster,book);
            Assert.AreEqual(4,v.items.Count);
            Assert.AreEqual(1,v.items.Count(x=>x.worn));
            Assert.AreEqual(1,data.progress.StoredFor(1));
            Assert.AreEqual(20,p.ExtraHP);
            var reward=v.items.Single(x=>x.id=="victory/old");
            if(reward.worn) v.Toggle(reward,p);
            Assert.IsTrue(v.Sell(reward,p,data.wallet,1));
            Reload();
            data.progress.Win("old",level,p,data.wallet,1,5,drop);
            Assert.AreEqual(2,p.Copies(drop));
            Assert.AreEqual(3,v.items.Count);
        }

        [Test] public void DistinctRollsPersistAndChangeStatsWithoutChangingRarity()
        {
            var a=Drop(0,1,1);
            var b=Drop(0,1,1);
            b.roll=2;
            Assert.IsTrue(v.Collect(a,p) && v.Collect(b,p));
            Assert.IsTrue(v.Toggle(a,p));
            Assert.AreEqual(20,p.ExtraHP);
            Assert.IsTrue(v.Toggle(b,p));
            Assert.AreEqual(24,p.ExtraHP);
            TemperFirst(b);
            Reload();
            Assert.AreEqual(28,p.ExtraHP);
            Assert.AreEqual(1,p.Worn(1));
            Assert.AreEqual(b.id,v.items.Single(x=>x.worn).id);
            Assert.IsFalse(v.Collect(Material(100),p));
        }

        void Stock(LootKind kind,int n)
        {
            Assert.IsTrue(v.Collect(new LootAward{kind=kind,quantity=n,run="smith",level="forest-05"},p));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void FiveRanksFollowOnlyOneCopyThroughStorageAndReload(int slot)
        {
            var smith=Resources.Load<SmithBook>("SmithBook");
            var a=Drop(0,slot,2);
            var b=Drop(0,slot,2);
            a.roll=b.roll=2;
            Assert.IsTrue(v.Collect(a,p) && v.Collect(b,p) && v.Toggle(a,p));
            p.edge=1;p.smith=2;
            int basePower=a.Power;
            for(int i=0;i<5;i++)
            {
                var step=smith.Next(a);
                Assert.IsTrue(step.Valid(slot));
                Stock(LootKind.Ore,step.ore);
                Stock(step.Plant(slot),step.plants);
                if(i>=2)
                {
                    Assert.AreEqual((LootKind)((int)LootKind.Chitin+i-2),step.trophy);
                    Assert.IsFalse(v.Temper(a,p,smith,i));
                    Assert.AreEqual(step.ore,v.Count(LootKind.Ore));
                    Assert.AreEqual(step.plants,v.Count(step.Plant(slot)));
                    Stock(step.trophy,step.trophies);
                }
                Assert.IsTrue(v.Temper(a,p,smith,i));
                Assert.Zero(v.Count(LootKind.Ore));
                Assert.Zero(v.Count(step.Plant(slot)));
                Assert.Zero(v.Count(step.trophy));
                Assert.IsFalse(v.Temper(a,p,smith,i));
                Assert.AreEqual(basePower+(i+1)*a.PerRank,a.Power);
                Assert.AreEqual(basePower,b.Power);
                Assert.AreEqual(500,data.wallet.gold);
            }
            Assert.IsNull(smith.Next(a));
            Assert.IsFalse(v.Temper(a,p,smith,5));
            Assert.IsTrue(v.Toggle(b,p) && v.Transfer(a,p,true));
            Reload();
            var saved=v.items.Single(x=>x.id==a.id);
            Assert.AreEqual(5,saved.upgrade);
            Assert.IsTrue(saved.stored && v.Transfer(saved,p,false) && v.Toggle(saved,p));
            Reload();
            Assert.AreEqual(a.id,v.items.Single(x=>x.worn).id);
            Assert.Zero(v.items.Single(x=>x.id==b.id).upgrade);
            Assert.AreEqual(1.04f+(slot==0?.19f:0),p.Damage,.0001f);
            Assert.AreEqual(slot==1?74:20,p.ExtraHP);
        }

        [Test] public void TemperUsesOnlySharedMaterialsAndCurrentBag()
        {
            var smith=Resources.Load<SmithBook>("SmithBook");
            var a=Drop();
            Assert.IsTrue(v.Collect(a,p));
            Stock(LootKind.Ore,4);
            var ore=v.items.Single(x=>x.kind==LootKind.Ore);
            Assert.IsTrue(v.Transfer(ore,roster[1],false));
            Stock(LootKind.Ore,1);
            Stock(LootKind.FireBloom,2);
            string before=JsonUtility.ToJson(v);
            Assert.IsFalse(v.Temper(a,p,smith,0));
            Assert.IsFalse(v.ImproveCharm(a,p,data.wallet));
            Assert.AreEqual(before,JsonUtility.ToJson(v));
            Assert.IsTrue(v.Transfer(v.items.Single(x=>x.kind==LootKind.Ore && x.stored),p,false));
            Stock(LootKind.Ore,1);
            Assert.IsFalse(v.Temper(a,roster[1],smith,0));
            Assert.IsFalse(v.Temper(a,p,smith,1));
            Assert.IsTrue(v.Transfer(a,p,true));
            Assert.IsFalse(v.Temper(a,p,smith,0));
            Assert.IsTrue(v.Transfer(a,p,false));
            Assert.IsTrue(v.Temper(a,p,smith,0));
            Assert.AreEqual(4,v.Count(LootKind.Ore));
            Assert.AreEqual(1,v.Count(LootKind.FireBloom));
            Assert.IsFalse(v.Temper(a,p,smith,0));
            Assert.AreEqual(1,a.upgrade);
        }

        [Test] public void LegacyCharmAndWeaponRanksRemainIndependent()
        {
            var smith=Resources.Load<SmithBook>("SmithBook");
            var charm=Drop(0,2);
            var weapon=Drop();
            charm.upgrade=2;
            weapon.upgrade=3;
            Assert.IsTrue(v.Collect(charm,p) && v.Collect(weapon,p));
            Reload();
            charm=v.items.Single(x=>x.slot==2);
            weapon=v.items.Single(x=>x.slot==0);
            Assert.IsTrue(v.ImproveCharm(charm,p,data.wallet));
            Assert.IsFalse(v.ImproveCharm(charm,p,data.wallet));
            Assert.IsFalse(v.Temper(charm,p,smith,3));
            Assert.AreEqual(3,weapon.upgrade);
            Assert.AreEqual(LootKind.FrostHeart,smith.Next(weapon).trophy);
            Assert.AreEqual(11,weapon.Power);
            Assert.AreEqual(430,data.wallet.gold);
        }

        void TemperFirst(LootAward item)
        {
            var smith=Resources.Load<SmithBook>("SmithBook");
            var bill=smith.Next(item);
            Assert.IsTrue(v.Collect(new LootAward{kind=LootKind.Ore,quantity=bill.ore,run="mine",level="forest-01"},p));
            Assert.IsTrue(v.Collect(new LootAward{kind=bill.Plant(item.slot),quantity=bill.plants,run="garden",level="garden"},p));
            Assert.IsTrue(v.Temper(item,p,smith,0));
        }

        [Test] public void VillageLayoutSurvivesLegacyImportAndStorageMove()
        {
            data.Pack(roster,new BestRun[4]);
            string json=JsonUtility.ToJson(data);
            var old=json.Replace("\"village\":"+JsonUtility.ToJson(data.village)+",","");
            Assert.AreNotEqual(json,old);
            data=JsonUtility.FromJson<CampaignSaveData>(old);
            Assert.IsTrue(data.Unpack(roster,new BestRun[4]));
            Assert.IsTrue(data.village.lots[0].Original);
            var item=Drop(2);
            Assert.IsTrue(v.Collect(item,p));
            data.village.lots[0]=new Lot{kind=YardKind.Store,x=-12,z=0,turn=3};
            data.village.lots.Add(new Lot{kind=YardKind.Lamp,x=10,z=0,turn=2});
            Assert.IsTrue(v.Expand(data.wallet));
            Reload();
            Assert.AreEqual(2,data.village.lots.Count);
            Assert.AreEqual(3,data.village.lots[0].turn);
            Assert.AreEqual(96,v.StorageLimit);
            Assert.AreEqual(item.id,v.items.Single(a=>a.stored).id);
            data.village.lots.Add(data.village.lots[1]);
            Assert.IsFalse(data.village.Valid());
        }

        [Test] public void CatalogUsesRealMeshesAndPaymentIsAtomic()
        {
            var book=Resources.Load<BuildingCatalog>("BuildingCatalog");
            Assert.AreEqual(13,book.plans.Select(plan=>plan.kind).Distinct().Count());
            foreach(var entry in book.plans)
            {
                Assert.IsNotNull(Resources.Load<GameObject>("Forge/Yard"+entry.kind),entry.kind.ToString());
                Assert.Greater(entry.width*entry.depth,0);
                Assert.That(Mathf.Min(entry.gold,entry.wood,entry.stone,entry.ore),Is.GreaterThanOrEqualTo(0));
            }
            var work=book.Find(YardKind.Workshop);
            var wood=Material(work.wood);
            var ore=Material(work.ore);ore.kind=LootKind.Ore;
            var stone=Material(work.stone);stone.kind=LootKind.Stone;
            Assert.IsTrue(v.Collect(wood,p) && v.Collect(ore,p) && v.Collect(stone,p));
            Assert.IsTrue(v.Transfer(ore,roster[2],false));
            Assert.IsFalse(work.Pay(data.wallet,v,p));
            Assert.AreEqual(500,data.wallet.gold);
            Assert.AreEqual(work.wood,v.Count(LootKind.Wood));
            Assert.IsTrue(v.Transfer(ore,roster[2],true));
            Assert.IsTrue(work.Pay(data.wallet,v,p));
            Assert.IsFalse(work.Pay(data.wallet,v,p));
            Assert.AreEqual(500-work.gold,data.wallet.gold);
            Assert.Zero(v.items.Count);
            Reload();
            Assert.Zero(v.items.Count);
        }

        [Test] public void NightPersistsAcrossAccountSnapshots()
        {
            var cycle=Resources.Load<VillageCycle>("VillageCycle");
            Assert.AreEqual(20,cycle.minutes);
            Assert.AreEqual(8,cycle.Advance(8,1200),.001f);
            data.villageHour=cycle.Advance(8,750);
            data.villageDays=3;
            Reload();
            Assert.AreEqual(3,data.villageDays);
            Assert.AreEqual(23,data.villageHour,.001f);
            Assert.AreEqual(DayPeriod.Night,VillageCycle.Period(data.villageHour));
            Assert.AreEqual(DailyAction.Working,VillageCycle.Plan(2,data.villageHour));
            Assert.AreEqual(DailyAction.Sleeping,VillageCycle.Plan(1,data.villageHour));
            Assert.AreEqual(0,VillageCycle.Lamps(12));
            Assert.AreEqual(1,VillageCycle.Lamps(23));
            Assert.AreEqual(1,cycle.Advance(23,100),.001f);
        }

        [Test] public void BrokenCellFallsBackToPreviousSnapshot()
        {
            v.Collect(Drop(),p);v.Collect(Drop(),p);
            Reload();
            v.items[0].cell=v.items[1].cell;
            data.revision++;
            string raw=JsonUtility.ToJson(data);
            PlayerPrefs.SetString(key+".0",Hash128.Compute(raw).ToString()+raw);
            var restored=CampaignStore.Read(key);
            Assert.AreEqual(1,restored.revision);
            Assert.AreEqual(2,restored.progress.vault.items.Count);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

namespace Astra.Tests
{
    public class LootBookTests
    {
        LootBook book;
        [Test] public void SixAwardsShareSlotsAcrossReloadAndHeroes()
        {
            var rng=new System.Random(2146);
            var vault=new LootVault();
            var table=Resources.Load<LootBook>("TreasureBook");
            var level=Resources.Load<CampaignDefinition>("ForestCampaign").levels[9];
            Assert.AreEqual(3,table.Get(LootKind.Relic).rarity);
            int[] streak=new int[4],last={-1,-1,-1,-1};
            for(int cycle=0;cycle<100;cycle++)
            {
                int[,] counts=new int[4,4];
                for(int n=0;n<6;n++)
                {
                    if(n==3) vault=JsonUtility.FromJson<LootVault>(JsonUtility.ToJson(vault));
                    for(int hero=0;hero<4;hero++)
                    {
                        var rewards=table.Roll(rng,LootSource.Level,level,"sample",hero);
                        var a=vault.Distribute(rewards,hero,rng).Single();
                        Assert.IsTrue(a.Valid);
                        counts[hero,a.hero]++;
                        streak[hero]=last[hero]==a.hero?streak[hero]+1:1;
                        last[hero]=a.hero;
                        Assert.LessOrEqual(streak[hero],2);
                        var chapter=table.Roll(rng,LootSource.Chapter,level,"final",hero);
                        Assert.AreEqual(hero,vault.Distribute(chapter,hero,rng).Single(x=>x.IsGear).hero);
                    }
                }
                for(int i=0;i<4;i++) for(int j=0;j<4;j++) Assert.AreEqual(i==j?3:1,counts[i,j]);
            }
        }

        [Test] public void TreasuryAndGuardiansHavePaletteMeshes()
        {
            void Check(string key)
            {
                var asset=Resources.Load<GameObject>("Forge/"+key);
                Assert.That(asset,Is.Not.Null,key);
                var mesh=asset.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount,Is.GreaterThan(12),key);
                Assert.That(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0),Is.True,key);
            }
            for(int i=0;i<(int)LootKind.Gear;i++) Check("Cache"+(LootKind)i);
            Check("CacheBase");
            Check("CacheLid");
            for(int hero=0;hero<4;hero++)
            for(int slot=0;slot<3;slot++)
            for(int rank=0;rank<3;rank++) Check(new Spoil(hero,slot,rank).Model);
            foreach(var prefix in new[]{"Rime","Cinder"})
            foreach(var piece in new[]{"Body","Mask","Left","Right","Orbit","West","East"}) Check(prefix+piece);
        }

        [Test] public void ThaleahCoversRussianAndHudSymbols()
        {
            var font=Resources.Load<Font>("ThaleahAstra");
            Assert.That(font,Is.Not.Null);
            foreach(char c in "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789×≈∞→•−")
                Assert.That(font.HasCharacter(c),Is.True,c.ToString());
        }
        LevelDefinition[] forest;
        readonly System.Random rng=new System.Random(812);
        [SetUp] public void Setup()
        {
            book=Resources.Load<LootBook>("TreasureBook");
            forest=Resources.Load<CampaignDefinition>("ForestCampaign").levels;
        }

        [Test] public void TablesRespectGatesAndGuaranteedRewards()
        {
            for(int i=0;i<book.definitions.Length;i++)
            {
                var def=book.Get((LootKind)i);
                Assert.AreEqual(i,(int)def.kind);
                Assert.Greater(def.stack,0);
                Assert.IsNotEmpty(def.icon);
            }
            foreach(var row in book.rows)
            {
                Assert.GreaterOrEqual(row.min,1);
                Assert.GreaterOrEqual(row.max,row.min);
                Assert.IsTrue(row.guaranteed || row.weight>0);
            }
            var copy=Object.Instantiate(book);
            try
            {
                copy.commonChance=0;
                Assert.IsNull(copy.Roll(rng,LootSource.Common,forest[0],"test",0));
                copy.commonChance=100;
                for(int n=0;n<100;n++)
                {
                    Assert.IsFalse(copy.Roll(rng,LootSource.Common,forest[0],"test",0).Any(a=>a.kind==LootKind.Gear));
                    Assert.AreEqual(1,copy.Roll(rng,LootSource.FirstClear,forest[0],"test",0).Single(a=>a.kind==LootKind.Gear).rarity);
                }
                for(int c=0;c<3;c++)
                {
                    var level=new LevelDefinition{chapter=c,id="boss"+c,order=10,boss=true};
                    var boss=copy.Roll(rng,LootSource.Boss,level,"run",0);
                    Assert.AreEqual(4,boss.Count);
                    Assert.AreEqual(1,boss.Single(a=>a.kind==LootKind.Seed).quantity);
                    Assert.IsTrue(boss.Any(a=>a.kind==(LootKind)(10+c)));
                    var gear=copy.Roll(rng,LootSource.Chapter,level,"run",2).Single(a=>a.kind==LootKind.Gear);
                    Assert.AreEqual(2,gear.rarity);
                    Assert.AreEqual(2,gear.hero);
                }
            }
            finally {Object.DestroyImmediate(copy);}
        }

        [Test] public void ClosedAndOpenedChestSurviveReloadWithoutDuplication()
        {
            var roster=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
            var data=new CampaignSaveData();
            var level=forest[0];
            var p=data.progress;
            var first=p.Win("first",level,roster[0],data.wallet,1,3,new Spoil(0,0,0));
            p.vault.SealVictory(first,level,book,rng);
            p.vault.SealVictory(first,level,book,rng);
            Assert.AreEqual(1,p.vault.chests.Count);
            var id=p.vault.chests[0].id;
            var contents=JsonUtility.ToJson(p.vault.chests[0]);
            string key="Astra.Test."+System.Guid.NewGuid().ToString("N");
            try
            {
                var records=new BestRun[4];
                data.Pack(roster,records);
                CampaignStore.Write(data,key);
                data=CampaignStore.Read(key);
                Assert.IsTrue(data.Unpack(roster,records));
                p=data.progress;
                Assert.AreEqual(contents,JsonUtility.ToJson(p.vault.chests.Single()));
                var chest=p.vault.Open(id,roster[1]);
                Assert.IsNotNull(chest);
                var item=chest.contents.Single(a=>a.kind==LootKind.Gear);
                Assert.AreEqual(item.hero!=1,item.stored);
                Assert.AreEqual(1,p.vault.Count(LootKind.Potion));
                Assert.IsNull(p.vault.Open(id,roster[1]));
                p.vault.SealVictory(first,level,book,rng);
                Assert.IsEmpty(p.vault.chests);
                data.Pack(roster,records);
                CampaignStore.Write(data,key);
                data=CampaignStore.Read(key);
                Assert.IsTrue(data.Unpack(roster,records));
                p=data.progress;
                Assert.IsNull(p.vault.Open(id,roster[1]));
                Assert.AreEqual(1,p.vault.Count(LootKind.Potion));
                Assert.IsTrue(p.vault.Spend(LootKind.Potion,1));
                Assert.IsFalse(p.vault.Spend(LootKind.Potion,1));
                Assert.AreEqual(1,p.vault.items.Count(a=>a.id==item.id));
                var second=p.Win("second",level,roster[2],data.wallet,1,3,new Spoil(2,0,1));
                p.vault.SealVictory(second,level,book,rng);
                Assert.IsFalse(p.vault.chests.Any(c=>c.source==LootSource.FirstClear));
            }
            finally {PlayerPrefs.DeleteKey(key+".0");PlayerPrefs.DeleteKey(key+".1");PlayerPrefs.Save();}
        }

        [Test] public void IdenticalLootKeepsItsIdThroughStorageAndFullBag()
        {
            var p=new CampaignProgress();
            var hero=new HeroProfile(0);
            var gear=new Spoil(0,0,1);
            for(int i=0;i<CampaignProgress.Capacity;i++) hero.Gain(gear);
            var item=new LootAward{level="forest-01",run="test",source=LootSource.Elite};
            item.SetGear(gear);
            Assert.IsTrue(p.vault.Collect(item,hero));
            Assert.IsFalse(p.vault.Collect(item,hero));
            Assert.AreEqual(1,p.Stored(gear));
            Assert.IsFalse(p.Withdraw(hero,gear));
            Assert.IsTrue(p.Deposit(hero,gear));
            Assert.IsTrue(p.Withdraw(hero,gear));
            Assert.IsFalse(item.stored);
            Assert.IsTrue(p.Valid());
        }

        [Test] public void ReloadEveryChapterWithDropsChestsAndDuplicateGear()
        {
            string key="Astra.Test."+System.Guid.NewGuid().ToString("N");
            var data=new CampaignSaveData();
            var roster=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
            var records=new BestRun[4];
            var regions=new[]{"Forest","Pass","Caldera"};
            int earned=0;
            var old=new Spoil(0,1,1);
            roster[0].Gain(old);roster[0].Gain(old);roster[0].Wear(old);
            data.progress.IdentifyOldGear(roster);
            try
            {
                for(int c=0;c<3;c++)
                {
                    var chapter=Resources.Load<CampaignDefinition>(regions[c]+"Campaign");
                    Assert.AreEqual(10,chapter.levels.Length);
                    for(int i=0;i<10;i++)
                    {
                        var level=chapter.levels[i];
                        Assert.AreEqual(c,level.chapter);
                        Assert.AreEqual(i+1,level.order);
                        Assert.AreEqual(i,chapter.Frontier(data.progress));
                        var hero=roster[(10*c+i)%4];
                        string run="win"+level.id;
                        if(level.boss)
                            foreach(var drop in book.Roll(rng,LootSource.Boss,level,run,hero.hero))
                                Assert.IsTrue(data.progress.vault.Collect(drop,hero));
                        var award=data.progress.Win(run,level,hero,data.wallet,1,8,
                            book.Roll(rng,LootSource.Level,level,run,hero.hero).Single().Gear);
                        data.progress.vault.SealVictory(award,level,book,rng);
                        earned+=level.Reward(true);
                    }
                    data.Pack(roster,records);
                    CampaignStore.Write(data,key);
                    data=CampaignStore.Read(key);
                    Assert.IsTrue(data.Unpack(roster,records));
                    data.progress.IdentifyOldGear(roster);
                    Assert.AreEqual(11*(c+1),data.progress.vault.chests.Count);
                    Assert.AreEqual(earned,data.wallet.gold);
                    Assert.AreEqual(1,roster[0].Worn(1));
                    Assert.IsTrue(data.progress.Cleared(chapter.levels[9].id));
                    Assert.AreEqual(1,data.progress.vault.Count((LootKind)(10+c)));
                }
                var ids=data.progress.vault.chests.Select(chest=>chest.id).ToArray();
                foreach(string id in ids) Assert.IsNotNull(data.progress.vault.Open(id,roster[0]));
                data.Pack(roster,records);CampaignStore.Write(data,key);
                var restored=CampaignStore.Read(key);
                Assert.IsTrue(restored.Unpack(roster,records));
                Assert.IsEmpty(restored.progress.vault.chests);
                foreach(string id in ids) Assert.IsNull(restored.progress.vault.Open(id,roster[0]));
                Assert.AreEqual(33,restored.progress.vault.opened.Count);
                Assert.AreEqual(2,restored.progress.vault.items.Count(a=>a.source==LootSource.Legacy));
            }
            finally {PlayerPrefs.DeleteKey(key+".0");PlayerPrefs.DeleteKey(key+".1");PlayerPrefs.Save();}
        }

        [Test] public void PreLootAccountRetainsClearsAndWornGear()
        {
            string key="Astra.Test."+System.Guid.NewGuid().ToString("N");
            try
            {
                var data=new CampaignSaveData();
                var roster=Enumerable.Range(0,4).Select(i=>new HeroProfile(i)).ToArray();
                var old=new Spoil(2,1,1);
                roster[2].Gain(old);roster[2].Wear(old);
                data.progress.Win("v2",forest[0],roster[2],data.wallet,1,5,old);
                data.Pack(roster,new BestRun[4]);
                string payload=JsonUtility.ToJson(data);
                string previous=payload.Replace("\"vault\":"+JsonUtility.ToJson(data.progress.vault)+",","")
                    .Replace(",\"chestRolled\":false","");
                Assert.IsFalse(previous.Contains("\"vault\""));
                PlayerPrefs.SetString(key+".0",Hash128.Compute(previous).ToString()+previous);
                var loaded=CampaignStore.Read(key);
                Assert.IsTrue(loaded.Unpack(roster,new BestRun[4]));
                loaded.progress.IdentifyOldGear(roster);
                Assert.AreEqual(2,roster[2].Copies(old));
                Assert.AreEqual(1,roster[2].Worn(1));
                Assert.AreEqual(1,loaded.progress.vault.items.Count);
                Assert.AreEqual(1,loaded.progress.victories.Count);
                Assert.AreEqual(1,Resources.Load<CampaignDefinition>("ForestCampaign").Frontier(loaded.progress));
            }
            finally { PlayerPrefs.DeleteKey(key+".0");PlayerPrefs.Save(); }
        }

        [Test] public void NoResubmissionOfSpentItemsOrEmptyChest()
        {
            var vault=new LootVault();
            var hero=new HeroProfile();
            var a=new LootAward{kind=LootKind.Ore,quantity=3,run="ore",level="forest-01"};
            Assert.IsTrue(vault.Collect(a,hero));
            var copy=JsonUtility.FromJson<LootAward>(JsonUtility.ToJson(a));
            Assert.IsFalse(vault.Spend(LootKind.Ore,4));
            Assert.AreEqual(3,vault.Count(LootKind.Ore));
            Assert.IsTrue(vault.Spend(LootKind.Ore,3));
            var saved=JsonUtility.FromJson<LootVault>(JsonUtility.ToJson(vault));
            Assert.IsTrue(saved.Valid());
            Assert.IsFalse(saved.Collect(copy,hero));
            Assert.IsFalse(saved.Seal("empty",LootSource.Repeat,forest[0],new List<LootAward>()));
            Assert.IsNull(saved.Open("empty",hero));
        }
    }
}

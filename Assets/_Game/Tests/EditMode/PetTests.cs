using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Astra.Tests
{
    public sealed class PetTests
    {
        CampaignSaveData account;
        HeroProfile[] heroes;
        PetBook prices;
        LootVault vault=>account.progress.vault;
        VillageLedger wallet=>account.wallet;

        [SetUp] public void Setup()
        {
            heroes=Enumerable.Range(0,4).Select(id=>new HeroProfile(id)).ToArray();
            account=new CampaignSaveData();
            account.progress.EnableInventory(heroes,Resources.Load<LootBook>("TreasureBook"));
            prices=Resources.Load<PetBook>("PetBook");
        }
        LootAward Supply(LootKind type,int count,int owner=0)
        {
            var a=new LootAward{kind=type,quantity=count,source=LootSource.Elite,run="pets",level="forest-05"};
            Assert.IsTrue(vault.Collect(a,heroes[owner]));
            return a;
        }
        bool Pay(Favorite pet,int level)=>wallet.pets.Raise(pet,level,prices,wallet,vault);

        [Test] public void LegacyAccountKeepsPetAndThreeBaseChoices()
        {
            var old=JsonUtility.FromJson<VillageLedger>("{\"gold\":90,\"favorite\":2}");
            Assert.IsTrue(old.ValidPets());
            Assert.AreEqual(Favorite.Owl,old.favorite);
            Assert.AreEqual(3,old.pets.Owned);
            Assert.AreEqual(1,old.pets.Level(Favorite.Bear));
            Assert.IsFalse(old.Choose(Favorite.Fox));
            Assert.IsFalse(old.Choose(Favorite.Hare));
            Assert.IsFalse(old.Choose((Favorite)99));
            Assert.AreEqual(90,old.gold);
            Assert.AreEqual(Favorite.Owl,old.favorite);
            Assert.IsTrue(old.Choose(Favorite.None));
            Assert.IsFalse(JsonUtility.FromJson<VillageLedger>("{\"favorite\":5}").ValidPets());
        }
        [Test] public void InsufficientFundsAndOtherBagsAreProtected()
        {
            wallet.gold=100;
            var leaves=Supply(LootKind.FireBloom,2,2);
            Assert.IsTrue(vault.Transfer(leaves,heroes[2],false));
            Supply(LootKind.Crystal,1);
            Assert.IsFalse(Pay(Favorite.Fox,0));
            Assert.IsTrue(vault.Transfer(leaves,heroes[2],true));
            wallet.gold=99;
            Assert.IsFalse(Pay(Favorite.Fox,0));
            Assert.AreEqual(1,vault.Count(LootKind.Crystal));
            Assert.AreEqual(2,vault.Count(LootKind.FireBloom));
            wallet.gold=100;
            Assert.IsTrue(Pay(Favorite.Fox,0));
            Assert.AreEqual(0,wallet.gold);
            Assert.AreEqual(0,vault.Count(LootKind.FireBloom));
            Assert.AreEqual(0,vault.Count(LootKind.Crystal));
            Assert.IsFalse(Pay(Favorite.Fox,0));
            Assert.AreEqual(Favorite.None,wallet.favorite);
        }
        [Test] public void FivePetsProgressIndependentlyAndSurviveReload()
        {
            string key="Astra.Pets."+System.Guid.NewGuid();
            try
            {
                for(int id=1;id<=5;id++)
                {
                    var kind=(Favorite)id;
                    for(int rank=wallet.pets.Level(kind);rank<4;rank++)
                    {
                        var price=prices.Price(kind,rank);
                        wallet.gold=price.gold;
                        Supply(price.plant,price.herbs);
                        Supply(price.rare,price.gems);
                        Assert.IsTrue(Pay(kind,rank));
                        Assert.IsFalse(Pay(kind,rank));
                        Assert.AreEqual(0,wallet.gold);
                        Assert.AreEqual(rank+1,wallet.pets.Level(kind));
                        if(id<5) Assert.AreEqual(id<3?1:0,wallet.pets.Level((Favorite)(id+1)));
                    }
                    Assert.IsFalse(Pay(kind,4));
                    Assert.IsTrue(wallet.Choose(kind));
                }
                account.Pack(heroes,new BestRun[4]);
                CampaignStore.Write(account,key);
                var restored=CampaignStore.Read(key).wallet;
                Assert.AreEqual(Favorite.Hare,restored.favorite);
                Assert.AreEqual(5,restored.pets.Owned);
                for(int i=1;i<=5;i++) Assert.AreEqual(4,restored.pets.Level((Favorite)i));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key+".0");
                PlayerPrefs.DeleteKey(key+".1");
            }
        }
        [Test] public void PassiveEffectsReplaceOneAnother()
        {
            var p=heroes[0];p.petLevel=4;
            p.favorite=Favorite.Kit;
            Assert.AreEqual(.16f,p.Speed,.0001f);
            Assert.AreEqual(.16f,p.Haste,.0001f);
            p.favorite=Favorite.Owl;
            Assert.Zero(p.Haste);
            Assert.AreEqual(1.16f,p.Damage,.0001f);
            p.favorite=Favorite.Bear;
            Assert.AreEqual(55,p.ExtraHP);
            Assert.AreEqual(1,p.Damage);
            p.favorite=Favorite.Fox;
            Assert.AreEqual(.8f,p.Recovery,.0001f);
            Assert.Zero(p.ExtraHP);
            p.favorite=Favorite.Hare;
            Assert.AreEqual(.14f,p.Guard,.0001f);
            Assert.AreEqual(1,p.Recovery);
            p.favorite=Favorite.None;
            Assert.Zero(p.Guard);
        }
    }
}
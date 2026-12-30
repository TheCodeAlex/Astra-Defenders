using System;
using UnityEngine;
using Random=System.Random;

namespace Astra
{
    [Serializable] public sealed class Crop
    {
        public LootKind resource;
        public string use;
        public int seconds,amount,seedChance;
        public static string Model(int species,int stage)=>"Flora"+species+"_"+stage;
    }

    [CreateAssetMenu(menuName="Astra/Garden crops")]
    public sealed class GardenBook:ScriptableObject
    {
        public Crop[] crops;
        [Min(1)] public int seedPrice=8;
        public GardenUpgrade firstTier,secondTier;
        public GardenUpgrade Upgrade(int count)=>count==6?firstTier:count==9?secondTier:default;
        public int SellPrice(int species,LootBook goods)=>goods.Get(crops[species].resource).value+1;
    }

    [Serializable] public sealed class GardenPlot
    {
        public int species=-1;
        public float elapsed;
        public bool bonusSeed;
        public bool Empty=>species<0;
        public int Stage(GardenBook book)
        {
            if(Empty) return -1;
            float age=elapsed/book.crops[species].seconds;
            return age>=1?4:age>=.68f?3:age>=.35f?2:age>=.10f?1:0;
        }
    }

    [Serializable] public sealed class FarmSaveData
    {
        public const int Capacity=6,MaxCapacity=12;
        public bool Expand(GardenBook book,CampaignSaveData data,int expected)
        {
            if(data.farm!=this || expected!=slots.Length || !data.village.lots.Exists(l=>l.kind==YardKind.Garden)) return false;
            var cost=book.Upgrade(expected);
            var vault=data.progress.vault;
            if(!cost.CanPay(data.wallet,vault)) return false;
            vault.Spend(LootKind.Wood,cost.wood,data.wallet.lastHero);
            vault.Spend(LootKind.Stone,cost.stone,data.wallet.lastHero);
            data.wallet.gold-=cost.gold;
            Array.Resize(ref slots,expected+3);
            for(int i=expected;i<slots.Length;i++) slots[i]=new GardenPlot();
            return true;
        }
        public GardenPlot[] slots=new GardenPlot[Capacity];
        public FarmSaveData(){for(int i=0;i<Capacity;i++) slots[i]=new GardenPlot();}
        public bool Valid()
        {
            if(slots==null || slots.Length is not (Capacity or 9 or MaxCapacity)) return false;
            foreach(var p in slots)
                if(p==null || p.species< -1 || p.species>=6 || float.IsNaN(p.elapsed) ||
                    float.IsInfinity(p.elapsed) || p.elapsed<0 || p.Empty && (p.elapsed!=0 || p.bonusSeed)) return false;
            return true;
        }
        public bool Planted=>Array.Exists(slots,p=>!p.Empty);
        public int Ready(GardenBook book)
        {
            int n=0;
            foreach(var p in slots) if(p.Stage(book)==4) n++;
            return n;
        }

        // Only explicit seconds of active play enter this clock. No wall-clock catch-up.
        public bool Advance(GardenBook book,float seconds)
        {
            if(!(seconds>0) || float.IsInfinity(seconds)) return false;
            bool dirty=false;
            foreach(var p in slots)
            {
                if(p.Empty) continue;
                float limit=book.crops[p.species].seconds;
                if(p.elapsed>=limit) continue;
                p.elapsed=Mathf.Min(limit,p.elapsed+seconds);
                dirty=true;
            }
            return dirty;
        }

        public bool Plant(GardenBook book,int slot,int species,LootVault vault,HeroProfile hero,Random rng)
        {
            if((uint)slot>=slots.Length || !slots[slot].Empty || (uint)species>=book.crops.Length ||
                !vault.Spend(LootKind.Seed,1,hero.hero)) return false;
            slots[slot]=new GardenPlot{species=species,bonusSeed=rng.Next(100)<book.crops[species].seedChance};
            return true;
        }

        static LootAward Produce(LootKind kind,int n)=>new LootAward{kind=kind,quantity=n,source=LootSource.Garden,
            level="garden",run=Guid.NewGuid().ToString("N")};

        public bool Buy(GardenBook book,VillageLedger wallet,LootVault vault,HeroProfile hero)
        {
            return new GardenTrade(GardenDeal.Seeds,1).Accept(book,wallet,vault,hero);
        }

        public bool Harvest(GardenBook book,int slot,LootVault vault,HeroProfile hero)
        {
            if((uint)slot>=slots.Length || slots[slot].Stage(book)!=4) return false;
            var p=slots[slot];
            var crop=book.crops[p.species];
            if(!vault.Collect(Produce(crop.resource,crop.amount),hero)) return false;
            slots[slot]=new GardenPlot();
            if(p.bonusSeed) vault.Collect(Produce(LootKind.Seed,1),hero);
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Random=System.Random;

namespace Astra
{
    // Values are stored in player profiles. Append new definitions rather than reordering.
    public enum LootKind { Wood,Ore,Stone,Crystal,Herb,Flower,Root,Seed,Potion,Elixir,
        Chitin,FrostHeart,EmberHeart,Relic,Gear,FireBloom,IceRoot,StormLeaf,BloodLotus }
    public enum LootSource { Common,Elite,Boss,Level,FirstClear,Chapter,Repeat,Forge,Classic,Legacy,Endless,Garden }

    [Serializable]
    public sealed class LootDefinition
    {
        public LootKind kind;
        public string title,description,icon;
        public int rarity,value,stack;
    }

    [Serializable]
    public sealed class LootRow
    {
        public LootSource source;
        public LootKind kind;
        public int chapter=-1,minLevel=1,weight,min=1,max=1,quality;
        public bool guaranteed;
        public bool Allows(LootSource pool,int arena,int level)=>
            source==pool && (chapter<0 || chapter==arena) && level>=minLevel;
    }

    [CreateAssetMenu(menuName="Astra/Loot book")]
    public sealed class LootBook : ScriptableObject
    {
        public LootDefinition[] definitions;
        public int[] gearPrices={8,20,45};
        public LootRow[] rows;
        [Range(0,100)] public int commonChance=6,eliteChance=28,repeatChance=20;
        public LootDefinition Get(LootKind kind)=>definitions[(int)kind];

        // Keep the chance per kill equal within a breed. Large waves give diminishing
        // returns without excluding the enemies defeated last or touching wave gold.
        [Min(1)] public int commonBudget=20,eliteBudget=2,fullBossEvery=20;
        public List<LootAward> RollSurvival(Random rng,LootSource source,LevelDefinition level,string run,int hero,WaveDefinition wave)
        {
            if(source==LootSource.Boss)
                return Roll(rng,level.order%Mathf.Max(1,fullBossEvery)==0?LootSource.Boss:LootSource.Endless,level,run,hero);
            if(source==LootSource.Common || source==LootSource.Elite)
            {
                int elite=Mathf.RoundToInt(wave.count*wave.specialPercent.w*.01f);
                int count=source==LootSource.Common?wave.count-elite:elite;
                int budget=source==LootSource.Common?commonBudget:eliteBudget;
                if(count>budget && rng.Next(count)>=budget) return null;
            }
            return Roll(rng,source,level,run,hero);
        }

        public List<LootAward> Roll(Random rng,LootSource pool,LevelDefinition level,string run,int hero)
        {
            int chance=pool==LootSource.Common?commonChance:pool==LootSource.Elite?eliteChance:
                pool==LootSource.Repeat?repeatChance:100;
            if(chance<=0 || chance<100 && rng.Next(100)>=chance) return null;
            List<LootAward> items=null;
            void Give(LootRow row)
            {
                items??=new List<LootAward>();
                int amount=rng.Next(row.min,row.max+1);
                var def=Get(row.kind);
                while(amount>0)
                {
                    int count=Math.Min(amount,Math.Max(1,def.stack));
                    var item=new LootAward{kind=row.kind,quantity=count,source=pool,run=run,level=level.id};
                    if(row.kind==LootKind.Gear)
                    {
                        int target=rng.Next(6);
                        int recipient=target<3?hero:(hero+target-2)%4;
                        if(pool==LootSource.Chapter) recipient=hero;
                        item.SetGear(new Spoil(recipient,rng.Next(3),row.quality));
                        item.roll=rng.Next(3);
                    }
                    items.Add(item);
                    amount-=count;
                }
            }
            int total=0;
            foreach(var row in rows)
            {
                if(!row.Allows(pool,level.chapter,level.order)) continue;
                if(row.guaranteed) Give(row);
                else total+=row.weight;
            }
            if(total>0)
            {
                int roll=rng.Next(total);
                foreach(var row in rows)
                {
                    if(row.guaranteed || !row.Allows(pool,level.chapter,level.order)) continue;
                    if((roll-=row.weight)<0){Give(row);break;}
                }
            }
            return items;
        }
    }

    [Serializable]
    public sealed class LootAward
    {
        public string id=Guid.NewGuid().ToString("N"),run,level;
        public LootSource source;
        public LootKind kind;
        public int quantity,hero,slot,rarity,upgrade,bonus;
        public bool stored,pending,worn;
        public int cell,roll;
        [NonSerialized] public int issuedQuantity;
        public bool IsGear=>kind==LootKind.Gear;
        public int PerRank=>slot==1?4:1;
        public int Power=>bonus+roll*(slot==1?2:1)+upgrade*PerRank;
        public string Stat=>slot==1?"здоровье":slot==0?"урон":"скорость атак";
        public string Unit=>slot==1?"":"%";
        public string Key=>IsGear?Gear.Model:kind>LootKind.Gear?Crop.Model(CropIndex(kind),4):"Cache"+kind;
        public static int CropIndex(LootKind type)=>type==LootKind.BloodLotus?5:(int)type-(int)LootKind.FireBloom;
        public int Price(LootBook book)=>IsGear?book.gearPrices[rarity]+upgrade*5:book.Get(kind).value;
        public int ForgeCost=>20*(upgrade+1)+rarity*10;
        public int Grade(LootBook book)=>IsGear?rarity:book.Get(kind).rarity;
        public int Category=>IsGear?slot:kind<=LootKind.Crystal?3:kind<=LootKind.Seed || kind>LootKind.Gear?4:kind<=LootKind.Elixir?5:6;
        public int StackSize(LootBook book)=>IsGear?1:book.Get(kind).stack;
        public bool InBag(int owner)=>!stored && !pending && hero==owner;
        public Spoil Gear=>new Spoil(hero,slot,rarity);
        public void SetGear(Spoil item)
        {
            kind=LootKind.Gear;
            hero=item.hero;slot=item.slot;rarity=item.rarity;bonus=item.Bonus;quantity=1;
        }
        public bool Matches(Spoil item)=>kind==LootKind.Gear && hero==item.hero && slot==item.slot && rarity==item.rarity;
        public bool Valid=>!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(run) && !string.IsNullOrEmpty(level) &&
            (uint)kind<=(int)LootKind.BloodLotus && (uint)source<=(int)LootSource.Garden && quantity>0 &&
            (uint)upgrade<=(IsGear?slot==2?3:SmithBook.Limit:0) && (uint)roll<=2 && (!worn || IsGear && !pending && !stored) &&
            (kind!=LootKind.Gear || quantity==1 && Gear.Valid && bonus==Gear.Bonus);
    }

    [Serializable]
    public sealed class RewardChest
    {
        public string id,level;
        public LootSource source;
        public List<LootAward> contents;
    }

    [Serializable]
    public sealed partial class LootVault
    {
        public List<LootAward> items=new();
        public List<RewardChest> chests=new();
        public List<string> opened=new();
        public List<string> consumed=new();
        [NonSerialized] HashSet<string> ids;
        public bool Valid()
        {
            if(items==null || chests==null || opened==null) return false;
            consumed??=new List<string>();
            ids=new HashSet<string>(consumed);
            if(ids.Count!=consumed.Count) return false;
            foreach(var a in items) if(a==null || !a.Valid || !ids.Add(a.id)) return false;
            var seals=new HashSet<string>(opened);
            if(seals.Count!=opened.Count) return false;
            var pending=new HashSet<string>();
            foreach(var chest in chests)
            {
                if(chest==null || string.IsNullOrEmpty(chest.id) || !seals.Add(chest.id) ||
                    chest.contents==null || chest.contents.Count==0) return false;
                foreach(var a in chest.contents)
                    if(a==null || !a.Valid || ids.Contains(a.id) || !pending.Add(a.id)) return false;
            }
            return true;
        }

        public int Count(LootKind kind,int owner=-1)
        {
            int n=0;
            foreach(var item in items)
                if(item.kind==kind && !item.pending && (owner<0 || item.stored || item.hero==owner)) n+=item.quantity;
            return n;
        }

        public bool Collect(LootAward award,HeroProfile hero)
        {
            if(award==null || !award.Valid || catalog && award.quantity>award.StackSize(definitions) ||
               ids==null && !Valid() || !ids.Add(award.id)) return false;
            if(catalog)
            {
                award.issuedQuantity=award.quantity;
                PlaceAward(award,hero);
                return true;
            }
            if(award.kind==LootKind.Gear)
            {
                award.stored=award.hero!=hero.hero || hero.ItemCount>=CampaignProgress.Capacity;
                if(!award.stored) hero.Gain(award.Gear);
            }
            items.Add(award);
            return true;
        }

        public bool Spend(LootKind kind,int amount,int owner=-1)
        {
            if(amount<=0 || kind==LootKind.Gear || Count(kind,owner)<amount) return false;
            for(int i=items.Count-1;i>=0 && amount>0;i--)
            {
                var item=items[i];
                if(item.kind!=kind || item.pending || owner>=0 && !item.stored && item.hero!=owner) continue;
                int take=Math.Min(amount,item.quantity);
                amount-=take;
                item.quantity-=take;
                if(item.quantity==0)
                {
                    consumed.Add(item.id);
                    items.RemoveAt(i);
                }
            }
            return true;
        }

        public bool Seal(string id,LootSource source,LevelDefinition level,List<LootAward> contents)
        {
            if(contents==null || contents.Count==0 || opened.Contains(id) || chests.Exists(c=>c.id==id)) return false;
            chests.Add(new RewardChest{id=id,level=level.id,source=source,contents=contents});
            return true;
        }

        public RewardChest Open(string id,HeroProfile hero)
        {
            lock(this) return OpenOnce(id,hero);
        }

        RewardChest OpenOnce(string id,HeroProfile hero)
        {
            var chest=chests.Find(c=>c.id==id);
            if(chest==null || !Valid()) return null;
            if(catalog && !Fits(chest,hero)) return null;
            chests.Remove(chest);
            opened.Add(id);
            foreach(var item in chest.contents) Collect(item,hero);
            return chest;
        }

        public void SealVictory(CampaignReceipt receipt,LevelDefinition level,LootBook book,Random rng)
        {
            if(receipt.chestRolled) return;
            void Add(LootSource source,string id)
            {
                Seal(id,source,level,Distribute(book.Roll(rng,source,level,receipt.run,receipt.hero),receipt.hero,rng));
            }
            if(receipt.first) Add(LootSource.FirstClear,"first/"+level.id);
            else Add(LootSource.Repeat,"repeat/"+receipt.run);
            if(level.boss && receipt.first) Add(LootSource.Chapter,"chapter/"+level.id);
            receipt.chestRolled=true;
        }
    }
}

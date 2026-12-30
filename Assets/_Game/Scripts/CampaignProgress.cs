using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public sealed class CampaignReceipt
    {
        public string run,level;
        public int hero,experience,gold,itemHero,slot,rarity;
        public bool first,stored,chestRolled;
        public Spoil Item=>new Spoil(itemHero,slot,rarity);
    }

    [Serializable]
    public sealed class CampaignProgress
    {
        public const int Capacity=24;
        public LootVault vault=new();
        public List<CampaignReceipt> victories=new();
        // Gear imported from v1 and classic rewards have no campaign receipt.
        [SerializeField] int[] reserve=new int[36];
        public bool Cleared(string id)=>victories.Exists(r=>r.level==id);
        public CampaignReceipt Win(string run,LevelDefinition level,HeroProfile hero,VillageLedger wallet,
            float health,int towers,Spoil item)
        {
            if(string.IsNullOrEmpty(run)) throw new ArgumentException(nameof(run));
            var previous=victories.Find(r=>r.run==run);
            if(previous!=null) return previous;
            if(!item.Valid) throw new ArgumentException(nameof(item));
            bool first=!Cleared(level.id);
            var reward=new CampaignReceipt{
                run=run,level=level.id,hero=hero.hero,first=first,
                experience=Math.Min(HeroProfile.MaxXP-hero.experience,level.Experience(health,towers)),
                gold=Math.Min(int.MaxValue-wallet.gold,level.Reward(first)),
                stored=item.hero!=hero.hero || hero.ItemCount>=Capacity,
                itemHero=item.hero,slot=item.slot,rarity=item.rarity
            };
            hero.Win(reward.experience);
            wallet.gold+=reward.gold;
            if(vault.catalog)
            {
                var drop=FromReceipt(reward);
                if(!vault.Collect(drop,hero)) throw new InvalidOperationException("Duplicate completion item");
                reward.stored=drop.stored;
            }
            else if(!reward.stored) hero.Gain(item);
            victories.Add(reward);
            return reward;
        }

        static int Slot(Spoil item)=>item.hero*9+item.Index;
        static bool Same(CampaignReceipt r,Spoil item)=>r.itemHero==item.hero && r.slot==item.slot && r.rarity==item.rarity;
        public int Stored(Spoil item)
        {
            int count=reserve[Slot(item)];
            foreach(var a in vault.items) if(a.stored && a.Matches(item)) count++;
            if(!vault.catalog) foreach(var r in victories) if(r.stored && Same(r,item)) count++;
            return count;
        }
        public long StoredFor(int hero)
        {
            long total=0;
            foreach(var a in vault.items) if(a.kind==LootKind.Gear && a.hero==hero && a.stored) total++;
            for(int i=0;i<9;i++) total+=reserve[hero*9+i];
            if(!vault.catalog) foreach(var r in victories) if(r.stored && r.itemHero==hero) total++;
            return total;
        }
        public bool Deposit(HeroProfile hero,Spoil item)
        {
            if(vault.catalog) return vault.Transfer(vault.items.Find(a=>a.InBag(hero.hero) && !a.worn && a.Matches(item)),hero,true);
            if(!item.Valid || reserve[Slot(item)]==int.MaxValue || !hero.RemoveSpare(item)) return false;
            foreach(var a in vault.items)
                if(!a.stored && a.Matches(item)){a.stored=true;return true;}
            foreach(var r in victories)
                if(!r.stored && Same(r,item)){r.stored=true;return true;}
            reserve[Slot(item)]++;
            return true;
        }
        public bool Withdraw(HeroProfile hero,Spoil item)
        {
            if(vault.catalog) return vault.Transfer(vault.items.Find(a=>a.stored && a.Matches(item)),hero,false);
            if(!item.Valid || item.hero!=hero.hero || hero.ItemCount>=Capacity) return false;
            foreach(var a in vault.items)
                if(a.stored && a.Matches(item)){a.stored=false;return hero.Gain(item);}
            foreach(var r in victories)
                if(r.stored && Same(r,item)){r.stored=false;return hero.Gain(item);}
            if(reserve[Slot(item)]==0) return false;
            reserve[Slot(item)]--;
            return hero.Gain(item);
        }
        public int Claim(HeroProfile hero)
        {
            int count=0;
            for(int i=0;i<9;i++)
                while(Withdraw(hero,new Spoil(hero.hero,i/3,i%3))) count++;
            return count;
        }
        public bool Valid()
        {
            vault??=new LootVault();
            if(!vault.Valid()) return false;
            var ids=new HashSet<string>();
            var levels=new HashSet<string>();
            if(victories==null || reserve?.Length!=36 || Array.Exists(reserve,n=>n<0)) return false;
            foreach(var r in victories)
                if(r==null || string.IsNullOrEmpty(r.run) || !ids.Add(r.run) || string.IsNullOrEmpty(r.level)
                    || levels.Add(r.level)!=r.first || (uint)r.hero>=4 || !r.Item.Valid || r.gold<0 || r.experience<0)
                    return false;
            return true;
        }

        // Old equipped gear already counts as a copy. Do not grant the copy again.
        public void IdentifyOldGear(HeroProfile[] roster)
        {
            if(vault.catalog) return;
            for(int hero=0;hero<4;hero++)
            for(int index=0;index<9;index++)
            {
                var item=new Spoil(hero,index/3,index%3);
                int missing=roster[hero].Copies(item);
                foreach(var a in vault.items) if(!a.stored && a.Matches(item)) missing--;
                foreach(var r in victories) if(!r.stored && Same(r,item)) missing--;
                int stored=reserve[Slot(item)];
                if(missing<0 || missing>10000 || stored>10000) throw new InvalidOperationException("Invalid equipment totals");
                for(int i=0;i<missing+stored;i++)
                {
                    var a=new LootAward{source=LootSource.Legacy,level="legacy",run="migration",stored=i>=missing};
                    a.SetGear(item);
                    vault.items.Add(a);
                }
                reserve[Slot(item)]=0;
            }
        }
        static LootAward FromReceipt(CampaignReceipt r)
        {
            var a=new LootAward{id="victory/"+r.run,level=r.level,run=r.run,source=LootSource.Level,stored=r.stored};
            a.SetGear(r.Item);
            return a;
        }

        public void EnableInventory(HeroProfile[] roster,LootBook definitions)
        {
            if(vault.catalog)
            {
                if(!vault.Bind(roster,definitions)) throw new InvalidOperationException("Invalid item layout");
                return;
            }
            IdentifyOldGear(roster);
            foreach(var receipt in victories) vault.items.Add(FromReceipt(receipt));
            var original=vault.items;
            vault.items=new List<LootAward>();
            vault.definitions=definitions;
            var worn=new bool[4,3];
            // Select one of each formerly equipped type before moving any excess.
            foreach(var a in original)
                if(a.IsGear && !a.stored && !worn[a.hero,a.slot] && roster[a.hero].Worn(a.slot)==a.rarity)
                    a.worn=worn[a.hero,a.slot]=true;
            original.Sort((a,b)=>b.worn.CompareTo(a.worn));
            foreach(var a in original)
            {
                if(!a.IsGear)
                {
                    if(vault.Used(true)>=vault.StorageLimit) vault.expansions++;
                    vault.PlaceAward(a,roster[0]);
                    continue;
                }
                if(!a.stored && vault.Used(false,a.hero)>=Capacity)
                {
                    if(!roster[a.hero].RemoveSpare(a.Gear)) throw new InvalidOperationException("Cannot transfer old gear");
                    a.stored=true;
                }
                a.cell=vault.Used(a.stored,a.hero);
                if(a.stored && a.cell>=vault.StorageLimit) vault.expansions++;
                vault.items.Add(a);
            }
            vault.catalog=true;
            if(!vault.Bind(roster,definitions)) throw new InvalidOperationException("Cannot restore legacy gear");
        }
    }

    // One independently verifiable snapshot. The registry keys of v1 are never overwritten.
    [Serializable]
    public sealed class CampaignSaveData
    {
        public int version=2,revision;
        public float villageHour=8;
        public int villageDays;
        public VillageLayout village=new();
        public FarmSaveData farm=new();
        public VillageLedger wallet=new();
        public CampaignProgress progress=new();
        public EndlessJournal endless=new();
        public string[] heroes=new string[4],classic=new string[4],archive=new string[4];
        public Studies[] studies;

        public void Pack(HeroProfile[] profiles,BestRun[] records)
        {
            studies=new Studies[4];
            for(int i=0;i<4;i++)
            {
                studies[i]=profiles[i].study;
                heroes[i]=JsonUtility.ToJson(profiles[i]);
                classic[i]=records[i]==null?"":JsonUtility.ToJson(records[i]);
            }
        }

        public bool Unpack(HeroProfile[] profiles,BestRun[] records)
        {
            endless??=new EndlessJournal();
            village??=new VillageLayout();
            farm??=new FarmSaveData();
            if(!farm.Valid()) return false;
            if(studies!=null && studies.Length!=0 && studies.Length!=4) return false;
            if(!village.Valid()) return false;
            if(!endless.Valid() || version!=2 || revision<0 || wallet==null || !wallet.ValidCompany() || wallet.gold<0 || (uint)wallet.lastHero>=4 ||
               (uint)wallet.lastMap>=3 || !wallet.ValidPets() || progress==null || !progress.Valid() ||
               heroes?.Length!=4 || classic?.Length!=4 || archive?.Length!=4) return false;
            for(int i=0;i<4;i++)
            {
                var p=new HeroProfile(i);
                if(string.IsNullOrEmpty(heroes[i])) return false;
                JsonUtility.FromJsonOverwrite(heroes[i],p);
                if(studies?.Length==4) p.study=studies[i];
                if(p.study==null || !p.study.Valid(p.Level)) return false;
                if(!p.ValidInventory() || (uint)p.experience>HeroProfile.MaxXP || p.victories<0 ||
                    JsonUtility.ToJson(p)!=heroes[i]) return false;
                profiles[i]=p;
                records[i]=string.IsNullOrEmpty(classic[i])?null:JsonUtility.FromJson<BestRun>(classic[i]);
                if(!string.IsNullOrEmpty(archive[i]) && JsonUtility.FromJson<BestRun>(archive[i])==null) return false;
            }
            return !progress.vault.catalog || progress.vault.Bind(profiles,Resources.Load<LootBook>("TreasureBook"));
        }
    }

    public static class CampaignStore
    {
        public const string Key="Astra.Account.v2";
        static string Encode(CampaignSaveData data)
        {
            string body=JsonUtility.ToJson(data);
            return Hash128.Compute(body).ToString()+body;
        }
        static CampaignSaveData Decode(string raw)
        {
            if(raw.Length<34) return null;
            string body=raw.Substring(32);
            if(Hash128.Compute(body).ToString()!=raw.Substring(0,32)) return null;
            try
            {
                var data=JsonUtility.FromJson<CampaignSaveData>(body);
                return data!=null && data.Unpack(new HeroProfile[4],new BestRun[4])?data:null;
            }
            catch(ArgumentException){return null;}
        }

        public static CampaignSaveData Read(string key=Key)
        {
            var a=Decode(PlayerPrefs.GetString(key+".0",""));
            var b=Decode(PlayerPrefs.GetString(key+".1",""));
            if(a!=null || b!=null) return b==null || a!=null && a.revision>b.revision?a:b;
            if(PlayerPrefs.HasKey(key+".0") || PlayerPrefs.HasKey(key+".1"))
                throw new InvalidOperationException("Both account snapshots failed validation.");
            return null;
        }

        public static void Write(CampaignSaveData data,string key=Key)
        {
            data.revision++;
            var raw=Encode(data);
            string slot=key+"."+(data.revision%2);
            if(Decode(raw)==null) throw new InvalidOperationException("Invalid account snapshot.");
            PlayerPrefs.SetString(slot,raw);
            PlayerPrefs.Save();
            if(PlayerPrefs.GetString(slot)!=raw) throw new InvalidOperationException("Account write failed.");
        }

        public static CampaignSaveData Import(string[] recordKeys,HeroProfile[] profiles,BestRun[] records,
            string key=Key,string[] heroKeys=null,string walletKey=VillageLedger.Key)
        {
            if(Read(key)!=null) throw new InvalidOperationException("Already imported.");
            void Check(string name,object target)
            {
                if(!PlayerPrefs.HasKey(name)) return;
                var raw=PlayerPrefs.GetString(name).Trim();
                if(!raw.StartsWith("{") || !raw.EndsWith("}")) throw new ArgumentException(name);
                JsonUtility.FromJsonOverwrite(raw,target);
            }
            Check(walletKey,new VillageLedger());
            var data=new CampaignSaveData{wallet=VillageLedger.Read(walletKey)};
            for(int i=0;i<4;i++)
            {
                var heroKey=heroKeys==null?HeroProfile.Key(i):heroKeys[i];
                var before=new HeroProfile(i);
                Check(heroKey,before);
                Check(recordKeys[i],new BestRun());
                var p=HeroProfile.Read(heroKey);
                // Custom keys (e.g. isolated migration tests) have no encoded hero id.
                profiles[i]=new HeroProfile(i);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(p),profiles[i]);
                if(!before.ValidInventory() || profiles[i].ItemCount!=before.ItemCount)
                    throw new InvalidOperationException("Invalid legacy inventory.");
                records[i]=BestRun.Read(recordKeys[i]);
            }
            data.progress.IdentifyOldGear(profiles);
            data.Pack(profiles,records);
            Array.Copy(data.classic,data.archive,4);
            var backup=Encode(data);
            if(Decode(backup)==null) throw new InvalidOperationException("Invalid migration.");
            PlayerPrefs.SetString(key+".backup",backup);
            PlayerPrefs.Save();
            if(PlayerPrefs.GetString(key+".backup")!=backup) throw new InvalidOperationException("Backup failed.");
            Write(data,key);
            return data;
        }
    }
}

using UnityEngine;

namespace Astra
{
    [System.Serializable]
    public sealed class BestRun
    {
        public int waves, kills, core;
        public bool won;
        public bool BetterThan(BestRun old)
        {
            if(old==null) return true;
            if(won!=old.won) return won;
            if(waves!=old.waves) return waves>old.waves;
            if(kills!=old.kills) return kills>old.kills;
            return core>old.core;
        }

        public static BestRun Read(string key)
        {
            if(!PlayerPrefs.HasKey(key)) return null;
            try {return JsonUtility.FromJson<BestRun>(PlayerPrefs.GetString(key));}
            catch(System.ArgumentException){return null;}
        }

        public void Write(string key)
        {
            PlayerPrefs.SetString(key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }

    public partial class Session
    {
        readonly string[] recordKeys={"Astra.Best.Knight.v1","Astra.Best.Mage.v1","Astra.Best.Barbarian.v1","Astra.Best.Ranger.v1"};
        readonly BestRun[] records=new BestRun[HeroNames.Length];
        bool newBest,runRecorded;
        int previousLevel;

        Spoil prize;
        LootAward awardedItem;
        bool classicStored;
        int awardedXP;
        void FinishRun()
        {
            if(runRecorded || !match.Finished) return;
            runRecorded=true;
            resultsSince=Time.unscaledTime;
            previousLevel=profile.Level;
            CheckpointLoot();
            if(testRun || saveError) return;
            if(match.Endless)
            {
                if(account.endless.Finish(runId,match,retired)) SaveAccount();
                return;
            }
            if(stage!=null)
            {
                if(match.phase!=Phase.Victory) return;
                var drop=RollLoot(LootSource.Level)[0];
                receipt=account.progress.Win(runId,stage,profile,wallet,match.core.Value/rules.coreHP,
                    match.built,drop.Gear);
                awardedItem=Vault.items.Find(a=>a.id=="victory/"+receipt.run);
                if(awardedItem!=null) awardedItem.roll=drop.roll;
                Vault.SealVictory(receipt,stage,book,lootRandom);
                awardedXP=receipt.experience;
                prize=receipt.Item;
                SaveAccount();
                return;
            }
            if(match.phase==Phase.Victory)
            {
                int oldXP=profile.experience;
                profile.Win(VillageLedger.Experience(map,match.core.Value/rules.coreHP,match.built));
                wallet.gold=(int)System.Math.Min(int.MaxValue,(long)wallet.gold+VillageLedger.Reward(map));
                awardedXP=profile.experience-oldXP;
                prize=Vault.NextGear(Spoil.Roll(owner),owner,lootRandom);
                var classicItem=new LootAward{level="classic-"+map,run=System.Guid.NewGuid().ToString("N"),source=LootSource.Classic};
                classicItem.SetGear(prize);
                classicItem.roll=lootRandom.Next(3);
                awardedItem=classicItem;
                Vault.Collect(classicItem,profile);
                classicStored=classicItem.stored;
            }
            var run=new BestRun{won=match.phase==Phase.Victory, waves=match.phase==Phase.Victory?match.plans.Length:match.wave,
                kills=match.kills, core=Mathf.CeilToInt(match.core.Value)};
            newBest=run.BetterThan(records[owner]);
            if(newBest) records[owner]=run;
            if(newBest || run.won) SaveAccount();
        }

        string BestLabel(int i)
        {
            var run=records[i];
            if(run==null) return "";
            return run.won?$"Победа   •   Ядро {run.core} HP":$"Отбито волн — {run.waves}   •   Врагов — {run.kills}";
        }
    }
}

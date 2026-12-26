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
        int awardedXP;
        void FinishRun()
        {
            if(runRecorded || !match.Finished) return;
            runRecorded=true;
            previousLevel=profile.Level;
            if(testRun) return;
            if(match.phase==Phase.Victory)
            {
                int oldXP=profile.experience;
                profile.Win(VillageLedger.Experience(map,match.core.Value/rules.coreHP,match.built));
                wallet.gold=(int)System.Math.Min(int.MaxValue,(long)wallet.gold+VillageLedger.Reward(map));
                if(!isolated) wallet.Save();
                awardedXP=profile.experience-oldXP;
                prize=Spoil.Roll(owner);
                profiles[prize.hero].Gain(prize);
                if(!isolated)
                {
                    profile.Save(HeroProfile.Key(owner));
                    if(prize.hero!=owner) profiles[prize.hero].Save(HeroProfile.Key(prize.hero));
                }
            }
            var run=new BestRun{won=match.phase==Phase.Victory, waves=match.phase==Phase.Victory?match.plans.Length:match.wave,
                kills=match.kills, core=Mathf.CeilToInt(match.core.Value)};
            newBest=run.BetterThan(records[owner]);
            if(!newBest) return;
            records[owner]=run;
            if(!isolated) run.Write(recordKeys[owner]);
        }

        string BestLabel(int i)
        {
            var run=records[i];
            if(run==null) return "";
            return run.won?$"Победа   •   Ядро {run.core} HP":$"Отбито волн — {run.waves}   •   Врагов — {run.kills}";
        }
    }
}

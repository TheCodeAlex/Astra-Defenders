using System;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public sealed class LevelDefinition
    {
        public string id, title, difficulty;
        public int[] waves; // 1-based templates from the classic rules.
        public int startingGold,seed,baseGold,firstGold,baseXP;
        public float preparation,interval,healthScale,damageScale;
        public bool boss;
        public int chapter,order;
        public int blockedPads;
        public float bossPhase=.5f,specialCooldown=8,bossVitality=1;
        public float soulScale=1.115f;

        public int Experience(float health,int built)=>
            baseXP+Mathf.RoundToInt(baseXP*(.6f*Mathf.Clamp01(health)+.025f*Mathf.Clamp(built,0,12)));
        public int Reward(bool first)=>baseGold+(first?firstGold:0);

        public Rules CreateRules(Rules source)
        {
            var rules=UnityEngine.Object.Instantiate(source);
            var templates=rules.waves;
            rules.seed=seed;
            rules.gold=startingGold;
            rules.preparation=preparation;
            rules.interval=interval;
            rules.healthScale=healthScale;
            rules.damageScale=damageScale;
            rules.growth.xpScale=soulScale;
            rules.stompInterval=specialCooldown;
            rules.campaign.Apply(rules,chapter,order);
            rules.waves=new WaveDefinition[waves.Length];
            for(int i=0;i<waves.Length;i++)
            {
                var wave=templates[waves[i]-1];
                if(chapter>0 && i>=2)
                {
                    // Pass favours archers, the caldera favours armoured and elite enemies.
                    if(chapter==1) wave.specialPercent.z+=6;
                    else {wave.specialPercent.y+=5;if(i>=5) wave.specialPercent.w+=2;}
                }
                if(!boss || i!=waves.Length-1) wave.bossMultiplier=0;
                else wave.bossMultiplier*=bossVitality;
                rules.waves[i]=wave;
            }
            return rules;
        }
    }

    [CreateAssetMenu(menuName="Astra/Campaign chapter")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        public string chapterId;
        public Battlefield arena;
        public LevelDefinition[] levels;
        public int IndexOf(string id)=>Array.FindIndex(levels,level=>level.id==id);
        public int Frontier(CampaignProgress progress)
        {
            int i=0;
            while(i+1<levels.Length && progress.Cleared(levels[i].id)) i++;
            return i;
        }
    }
}

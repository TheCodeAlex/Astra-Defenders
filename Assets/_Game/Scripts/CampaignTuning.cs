using UnityEngine;

namespace Astra
{
    // Campaign rules are applied to a per-level clone. Classic and endless share the untouched base.
    [System.Serializable]
    public sealed class CampaignTuning
    {
        public float knightGuard=.65f, barbarianGrace=.32f, barbarianLeech=5;
        [Range(0,1)] public float barbarianHeavyGuard=.78f;
        public float splinter=.36f, rangerVsArmor=1.12f;
        public float MeleeTaken(int hero,Breed attacker)=>hero switch
        {
            0=>knightGuard,
            2 when attacker==Breed.Elite || attacker==Breed.Boss=>barbarianHeavyGuard,
            _=>1
        };
        public float fireOpening=1.07f, iceDamage=1.08f, lightningFalloff=.7f;
        public float earlyRunnerSpeed=.96f, eliteDamage=.91f, lateBossHealth=1.08f;
        public void Apply(Rules rules,int chapter,int order)
        {
            for(int i=0;i<rules.fire.Length;i++)
            {
                if(i<2) rules.fire[i].damage=Mathf.RoundToInt(rules.fire[i].damage*fireOpening);
                rules.ice[i].damage=Mathf.RoundToInt(rules.ice[i].damage*iceDamage);
            }
            rules.falloff=lightningFalloff;
            if(order<=3) rules.enemies[(int)Breed.Runner].speed*=earlyRunnerSpeed;
            rules.enemies[(int)Breed.Elite].damage*=eliteDamage;
            if(chapter>0) rules.enemies[(int)Breed.Boss].health*=lateBossHealth;
        }
    }

    public sealed class BattleTotals
    {
        public readonly float[] towers=new float[3];
        public readonly int[] reactions=new int[3];
        public float squad,reactionDamage;
        public int deaths;
        public float Total=>squad+towers[0]+towers[1]+towers[2]+reactionDamage;
    }
}
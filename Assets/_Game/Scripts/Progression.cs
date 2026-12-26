using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    // Keep the original roll with the damage through travel time, armor and secondary hits.
    public readonly struct DamageRoll
    {
        public readonly float amount;
        public readonly bool critical;
        public DamageRoll(float amount,bool critical=false)
        {
            this.amount=amount;
            this.critical=critical;
        }
        public static DamageRoll operator *(DamageRoll hit,float factor)=>new(hit.amount*factor,hit.critical);
    }

    public enum Category { Health, Attack, Modifier, Utility }

    public enum Talent
    {
        Vitality, Regeneration, Healer, Healing, StoneSkin,
        Power, Haste, Precision, Crushing, Reach,
        Magnet, Gold, Souls, Steps, Engineer,
        Volley, Blast, Orbit, Fire, Ice, Spark, Meteor
    }

    [System.Serializable]
    public sealed class Growth
    {
        public int firstLevel=20;
        public float xpScale=1.18f;
        [Range(0,1)] public float orbChance=.05f;
        public float orbHeal=10;
        public float vitality=25, regeneration=.5f, healer=.05f, healing=.25f, stoneSkin=.05f;
        public float power=.15f, haste=.10f, precision=.05f, crushing=.25f, reach=.15f;
        public float magnet=.25f, steps=.05f, engineer=.10f;
        public int goldPercent=10, soulPercent=10;

        public float Gain(Talent t) => t switch
        {
            Talent.Vitality=>vitality, Talent.Regeneration=>regeneration,
            Talent.Healer=>healer, Talent.Healing=>healing, Talent.StoneSkin=>stoneSkin,
            Talent.Power=>power, Talent.Haste=>haste, Talent.Precision=>precision,
            Talent.Crushing=>crushing, Talent.Reach=>reach, Talent.Magnet=>magnet,
            Talent.Gold=>goldPercent/100f, Talent.Souls=>soulPercent/100f,
            Talent.Steps=>steps, Talent.Engineer=>engineer,
            _=>throw new System.ArgumentOutOfRangeException(nameof(t))
        };
    }

    public sealed class Progression
    {
        public const int LevelCap=25, RankCap=4;
        readonly Growth growth;
        public Progression(Growth config=null) => growth=config??new Growth();
        public int Level {get; private set;}=1;
        public int Cost=>Mathf.CeilToInt(growth.firstLevel*Mathf.Pow(growth.xpScale,Level-1));
        public readonly int[] ranks=new int[(int)Talent.Meteor+1];
        public const int Slots=4;
        public int Rank(Talent t)=>ranks[(int)t];
        public static Category Group(Talent t)=>t switch
        {
            Talent.Vitality or Talent.Regeneration or Talent.Healer or Talent.Healing=>Category.Health,
            Talent.Power or Talent.Haste or Talent.Precision or Talent.Crushing or Talent.Reach=>Category.Attack,
            Talent.Volley or Talent.Blast or Talent.Orbit or Talent.Fire or Talent.Ice or Talent.Spark or Talent.Meteor=>Category.Modifier,
            _=>Category.Utility
        };
        public int[] options {get; private set;}
        public bool Choosing=>options!=null;
        public bool Capped=>Level>=LevelCap;
        public float Bonus(Talent t)=>growth.Gain(t)*ranks[(int)t];
        public float OrbChance=>Mathf.Clamp01(growth.orbChance+Bonus(Talent.Healer));
        public float OrbHeal=>growth.orbHeal*(1+Bonus(Talent.Healing));
        public float Range(float distance)=>distance*(1+Bonus(Talent.Reach));
        public float Attack(Rules r,float roll)=>RollAttack(r,roll).amount;
        public DamageRoll RollAttack(Rules r,float roll)
        {
            bool crit=roll<r.crit+Bonus(Talent.Precision);
            return new DamageRoll(r.strike*(1+Bonus(Talent.Power))*(crit?r.multiplier+Bonus(Talent.Crushing):1),crit);
        }

        // The two carries are independent hundredths, reset on each new session.
        int goldCarry, soulCarry;
        static int Award(int amount,int percent,ref int carry)
        {
            int scaled=amount*(100+percent)+carry;
            carry=scaled%100;
            return scaled/100;
        }

        public void Collect(Match m,int gold,int souls)
        {
            if(m.Finished) return;
            int coins=Award(gold,growth.goldPercent*ranks[(int)Talent.Gold],ref goldCarry);
            int essence=Award(souls,growth.soulPercent*ranks[(int)Talent.Souls],ref soulCarry);
            m.gold+=coins; m.earned+=coins; m.souls+=essence;
            if(!Capped) m.xp+=essence;
        }

        public void Check(Match m)
        {
            if(Choosing || m.Finished || Capped || m.xp<Cost) return;
            m.xp-=Cost;
            Level++;
            if(Capped) m.xp=0;
            var pool=new List<int>();
            for(int i=0;i<ranks.Length;i++) if(ranks[i]<RankCap) pool.Add(i);
            options=new int[Slots];
            // Reserve a slot for each nonempty category before filling any gaps.
            for(int c=0;c<Slots;c++)
            {
                var eligible=pool.FindAll(i=>(int)Group((Talent)i)==c);
                options[c]=-1;
                if(eligible.Count==0) continue;
                options[c]=eligible[Random.Range(0,eligible.Count)];
                pool.Remove(options[c]);
            }
            for(int c=0;c<Slots;c++)
            {
                if(options[c]>=0) continue;
                int index=Random.Range(0,pool.Count);
                options[c]=pool[index];
                pool.RemoveAt(index);
            }
        }

        public int Choose(int index,Match m)
        {
            if(!Choosing || m.Finished || index<0 || index>=options.Length) return -1;
            var id=options[index];
            options=null;
            ranks[id]++;
            Check(m);
            return id;
        }
    }
}

using System;
using UnityEngine;

namespace Astra
{
    // One record per hero. Slots 0..11 match HeroProfile.Toggle, 12 is the signature ability.
    [Serializable]
    public sealed class Studies
    {
        public const int Ultimate=12, Limit=3;
        [SerializeField] int[] ranks=new int[Ultimate+1];
        public int Rank(int skill)=>ranks[skill];
        public static int Unlock(int skill)=>skill==Ultimate?3:HeroProfile.Required(skill);
        public static int Required(int skill,int target)=>Mathf.Min(HeroProfile.LevelCap,
            Mathf.Max(Unlock(skill)+target,skill==Ultimate?target*3+1:target*3-1));
        public bool Valid(int level)
        {
            if(ranks==null || ranks.Length!=Ultimate+1) return false;
            for(int i=0;i<ranks.Length;i++)
                if((uint)ranks[i]>Limit || ranks[i]>0 && level<Required(i,ranks[i])) return false;
            return true;
        }

        public bool Train(int skill,int previous,HeroProfile hero,StudyBook book,VillageLedger wallet,LootVault vault)
        {
            if(hero.study!=this || !book || (uint)skill>Ultimate || (uint)previous>=Limit ||
                ranks[skill]!=previous || hero.Level<Required(skill,previous+1) ||
                (skill!=Ultimate && !hero.Has(skill))) return false;
            var cost=book.Cost(skill,previous);
            if(!cost.CanPay(hero.hero,wallet,vault)) return false;
            // Each resource kind is distinct. Check all balances with the same owner before payment.
            vault.Spend(cost.plant,cost.herbs,hero.hero);
            vault.Spend(cost.rare,cost.gems,hero.hero);
            wallet.gold-=cost.gold;
            ranks[skill]++;
            return true;
        }
    }

    [Serializable]
    public struct Tuition
    {
        public int gold,herbs,gems;
        public LootKind rare;
        [NonSerialized] public LootKind plant;
        public bool CanPay(int owner,VillageLedger wallet,LootVault vault)=>
            gold>0 && herbs>0 && gems>0 && (rare==LootKind.Crystal || rare==LootKind.Relic) &&
            (plant==LootKind.Herb || plant==LootKind.Flower || plant>=LootKind.FireBloom && plant<=LootKind.BloodLotus) &&
            wallet.gold>=gold && vault.Count(plant,owner)>=herbs && vault.Count(rare,owner)>=gems;
    }

    [CreateAssetMenu(menuName="Astra/Academy")]
    public sealed class StudyBook:ScriptableObject
    {
        public Tuition[] passive,signature;
        public LootKind[] plants;
        public Tuition Cost(int skill,int current)
        {
            var prices=skill==Studies.Ultimate?signature:passive;
            if((uint)skill>Studies.Ultimate || (uint)current>=Studies.Limit ||
                prices?.Length!=Studies.Limit || plants?.Length!=Studies.Ultimate+1) return default;
            var cost=prices[current];
            cost.plant=plants[skill];
            return cost;
        }
    }

    // Display and combat use the same values. Rank zero preserves the original effect.
    public readonly struct SkillBonus
    {
        public readonly int damage,tempo,hp,guard,speed,haste;
        public SkillBonus(int id,int rank)
        {
            damage=id switch {0=>12+2*rank,6=>18+3*rank,7=>10+rank,_=>0};
            tempo=id switch {1=>15+2*rank,7=>10+rank,11=>6+rank,_=>0};
            hp=id switch {2=>20+5*rank,8=>35+7*rank,9=>15+4*rank,_=>0};
            guard=id switch {3=>14+2*rank,9=>10+rank,_=>0};
            speed=id switch {4=>8+2*rank,10=>12+2*rank,_=>0};
            haste=id switch {5=>20+3*rank,11=>25+2*rank,_=>0};
        }
        public string Description
        {
            get
            {
                string a=damage>0?$"+{damage}% урона":hp>0?$"+{hp} здоровья":
                    speed>0?$"+{speed}% бега":haste>0?$"−{haste}% отката ПКМ":"";
                string b=tempo>0?$"+{tempo}% к темпу атак":guard>0?$"−{guard}% урона врага":"";
                return a!="" && b!=""?a+"\n"+b:a+b;
            }
        }
    }

    public readonly struct Signature
    {
        public readonly int rank,heal,hits,angle;
        public readonly float power,radius,duration,delay;
        public bool Mastered=>rank==Studies.Limit;
        public Signature(HeroProfile p,int level)
        {
            int id=p.hero;
            rank=level;
            power=(id switch {0=>3.5f,1=>5.5f,2=>1.45f,_=>6f})*(1+.1f*level);
            radius=id switch {0=>5.5f+.5f*level,3=>24+2*level,_=>6+.5f*level};
            duration=id==0?5+.5f*level:id==1?3+.5f*level:0;
            heal=id==0?30+5*level:id==2?8+level:0;
            hits=id==2 && level==Studies.Limit?4:3;
            angle=80+10*level;
            delay=(id switch {0=>18,1=>22,2=>19,_=>16})*p.Recovery*(1-.05f*level);
        }
        public float ShieldFactor=>Mastered?.25f:.35f;
        public float Slow(bool boss)=>(Mastered?.65f:.50f)*(boss?.5f:1);
        public float ArrowPower(float degrees)=>power*(Mastered && degrees<=15?1.25f:1);
    }
}

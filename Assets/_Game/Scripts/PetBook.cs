using System;
using UnityEngine;

namespace Astra
{
    // One account-wide collection. A missing collection in a legacy save grants the original trio.
    [Serializable]
    public sealed class PetCollection
    {
        public const int Limit=4,Count=(int)Favorite.Hare;
        [SerializeField] int[] levels={0,1,1,1,0,0};
        public int Level(Favorite pet)=>(uint)pet<=Count?levels[(int)pet]:0;
        public int Owned
        {
            get
            {
                int n=0;
                foreach(int value in levels) if(value>0) n++;
                return n;
            }
        }
        public bool Valid(Favorite active)
        {
            if(levels?.Length!=Count+1 || levels[0]!=0 || (uint)active>Count) return false;
            for(int i=1;i<=Count;i++)
                if((uint)levels[i]>Limit || i<=3 && levels[i]==0) return false;
            return active==Favorite.None || Level(active)>0;
        }
        public bool Raise(Favorite pet,int expected,PetBook prices,VillageLedger wallet,LootVault vault)
        {
            if(wallet.pets!=this || !prices || (uint)expected>=Limit || pet==Favorite.None ||
                (uint)pet>Count || Level(pet)!=expected || (uint)wallet.lastHero>=4) return false;
            var price=prices.Price(pet,expected);
            int owner=wallet.lastHero;
            if(!price.CanPay(owner,wallet,vault)) return false;
            vault.Spend(price.plant,price.herbs,owner);
            vault.Spend(price.rare,price.gems,owner);
            wallet.gold-=price.gold;
            levels[(int)pet]++;
            return true;
        }

        public static int Power(Favorite pet,int level)
        {
            int rank=Mathf.Clamp(level,1,Limit)-1;
            return pet switch
            {
                Favorite.Kit or Favorite.Owl=>10+rank*2,
                Favorite.Bear=>25+rank*10,
                Favorite.Fox=>8+rank*4,
                Favorite.Hare=>5+rank*3,
                _=>0
            };
        }
        public static string Benefit(Favorite pet,int level)
        {
            int n=Power(pet,level);
            return pet switch
            {
                Favorite.Kit=>$"Движение и атаки +{n}%",
                Favorite.Owl=>$"Урон героя +{n}%",
                Favorite.Bear=>$"Макс. здоровье +{n}",
                Favorite.Fox=>$"Перезарядка ПКМ −{n}%",
                Favorite.Hare=>$"Входящий урон −{n}%",
                _=>"Бонус отключён"
            };
        }
    }

    [CreateAssetMenu(menuName="Astra/Elissa")]
    public sealed class PetBook:ScriptableObject
    {
        [Serializable] public struct Care
        {
            public Favorite pet;
            public LootKind plant;
            public int[] gold;
        }
        public Care[] care;
        public Tuition Price(Favorite pet,int current)
        {
            if(care==null || (uint)current>=PetCollection.Limit) return default;
            foreach(var entry in care)
                if(entry.pet==pet && entry.gold?.Length==PetCollection.Limit)
                    return new Tuition{gold=entry.gold[current],plant=entry.plant,herbs=current==0?2:current,
                        rare=current==3?LootKind.Relic:LootKind.Crystal,gems=current==2?2:1};
            return default;
        }
    }
}
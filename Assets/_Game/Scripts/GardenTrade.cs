using System;
using UnityEngine;

namespace Astra
{
    public enum GardenDeal { Seeds, Sell, Swap }

    public sealed partial class LootVault
    {
        // Predict the exact stack used by Spend, including a cell freed in the same exchange.
        internal bool CanStoreCrop(LootKind incoming,int quantity,LootKind outgoing,int cost,int owner)
        {
            if(!catalog || !definitions || quantity<=0 || quantity>definitions.Get(incoming).stack) return false;
            if(Used(true)<StorageLimit) return true;
            for(int i=items.Count-1;i>=0;i--)
            {
                var a=items[i];
                if(a.pending) continue;
                if(a.stored && a.kind==incoming)
                {
                    quantity-=a.StackSize(definitions)-a.quantity;
                    if(quantity<=0) return true;
                }
                if(cost>0 && a.kind==outgoing && (a.stored || a.hero==owner))
                {
                    if(a.stored && a.quantity<=cost) return true;
                    cost=Math.Max(0,cost-a.quantity);
                }
            }
            return false;
        }
    }

    public readonly struct GardenTrade
    {
        public readonly GardenDeal deal;
        public readonly int units,source,target;
        public GardenTrade(GardenDeal deal,int units,int source=0,int target=0)
        {
            this.deal=deal;this.units=units;this.source=source;this.target=target;
        }

        // Null means the quoted trade is available. The shop and the garden share this check.
        public string Check(GardenBook book,VillageLedger wallet,LootVault vault,HeroProfile hero)
        {
            if(!book || units<1 || units>10 || (uint)deal>2 || (uint)source>=book.crops.Length ||
                (uint)target>=book.crops.Length || !vault.catalog || !vault.definitions) return "Недоступно";
            var input=book.crops[source].resource;
            int give=deal==GardenDeal.Seeds?0:deal==GardenDeal.Swap?2*units:units;
            if(deal==GardenDeal.Swap && book.crops[target].resource==input) return "Выберите другую культуру";
            if(deal==GardenDeal.Seeds && (book.seedPrice<=0 || (long)book.seedPrice*units>wallet.gold))
                return "Не хватает золота";
            if(give>vault.Count(input,hero.hero)) return "Не хватает урожая";
            if(deal==GardenDeal.Sell)
            {
                long total=(long)book.SellPrice(source,vault.definitions)*units;
                return total<=0 || total>int.MaxValue-wallet.gold?"Казна заполнена":null;
            }
            var output=deal==GardenDeal.Seeds?LootKind.Seed:book.crops[target].resource;
            return vault.CanStoreCrop(output,units,input,give,hero.hero)?null:"На складе нет места";
        }

        public bool Accept(GardenBook book,VillageLedger wallet,LootVault vault,HeroProfile hero)
        {
            if(Check(book,wallet,vault,hero)!=null) return false;
            if(deal!=GardenDeal.Seeds &&
                !vault.Spend(book.crops[source].resource,units*(deal==GardenDeal.Swap?2:1),hero.hero)) return false;
            if(deal==GardenDeal.Sell)
            {
                wallet.gold+=book.SellPrice(source,vault.definitions)*units;
                return true;
            }
            var kind=deal==GardenDeal.Seeds?LootKind.Seed:book.crops[target].resource;
            var award=new LootAward{kind=kind,quantity=units,source=LootSource.Garden,level="market",
                run=Guid.NewGuid().ToString("N")};
            if(!vault.Collect(award,hero)) throw new InvalidOperationException("Invalid produce award");
            if(deal==GardenDeal.Seeds) wallet.gold-=book.seedPrice*units;
            return true;
        }
    }

    [Serializable]
    public struct GardenUpgrade
    {
        public int gold,wood,stone;
        public bool CanPay(VillageLedger wallet,LootVault vault)=>gold>0 && wood>0 && stone>0 &&
            wallet.gold>=gold && vault.Count(LootKind.Wood,wallet.lastHero)>=wood &&
            vault.Count(LootKind.Stone,wallet.lastHero)>=stone;
    }
}
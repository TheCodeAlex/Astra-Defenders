using System;
using System.Collections.Generic;

namespace Astra
{
    // One instance list backs the bag, warehouse and unclaimed rewards.
    // The old nine counters remain a compatibility view for combat and v2 saves.
    public sealed partial class LootVault
    {
        public bool catalog;
        public int expansions;
        public const int BaseStorage=72,Page=24;
        public int StorageLimit=>BaseStorage+expansions*Page;
        public int ExpansionCost=>80+40*expansions;
        [NonSerialized] internal LootBook definitions;
        public int Used(bool storage,int hero=0)
        {
            int n=0;
            foreach(var a in items) if(storage?a.stored && !a.pending:a.InBag(hero)) n++;
            return n;
        }
        public int Waiting=>items.FindAll(x=>x.pending).Count;

        public bool Expand(VillageLedger wallet)
        {
            if(expansions>=1000 || wallet.gold<ExpansionCost) return false;
            wallet.gold-=ExpansionCost;
            expansions++;
            return true;
        }

        int Empty(bool storage,int hero)
        {
            var slots=new HashSet<int>();
            foreach(var a in items)
                if(!a.pending && (storage?a.stored:a.InBag(hero))) slots.Add(a.cell);
            int i=0;
            while(slots.Contains(i)) i++;
            return i<(storage?StorageLimit:CampaignProgress.Capacity)?i:-1;
        }

        internal void PlaceAward(LootAward award,HeroProfile hero)
        {
            award.worn=false;
            award.pending=false;
            // Village materials are shared until a player explicitly withdraws a stack.
            award.stored=!award.IsGear || award.hero!=hero.hero || Used(false,hero.hero)>=CampaignProgress.Capacity;
            if(!award.IsGear)
            {
                int left=award.quantity;
                foreach(var stack in items)
                {
                    if(stack.kind!=award.kind || !stack.stored || stack.pending) continue;
                    int n=Math.Min(left,stack.StackSize(definitions)-stack.quantity);
                    stack.quantity+=n;
                    left-=n;
                    if(left==0)
                    {
                        consumed.Add(award.id);
                        return;
                    }
                }
                award.quantity=left;
            }
            award.cell=Empty(award.stored,award.hero);
            if(award.cell<0) award.pending=true;
            if(!award.stored) hero.Gain(award.Gear);
            items.Add(award);
        }

        // Simulate all contents before opening the seal. A failed claim changes nothing.
        bool Fits(RewardChest chest,HeroProfile hero)
        {
            int bag=CampaignProgress.Capacity-Used(false,hero.hero);
            int room=StorageLimit-Used(true);
            var left=new int[definitions.definitions.Length];
            foreach(var a in items)
                if(a.stored && !a.pending && !a.IsGear) left[(int)a.kind]+=a.StackSize(definitions)-a.quantity;
            foreach(var a in chest.contents)
            {
                if(a.IsGear)
                {
                    if(a.hero==hero.hero && bag>0) bag--;
                    else room--;
                }
                else
                {
                    int k=(int)a.kind;
                    left[k]-=a.quantity;
                    while(left[k]<0){room--;left[k]+=a.StackSize(definitions);}
                }
                if(room<0) return false;
            }
            return true;
        }

        public bool CanWear(LootAward a,HeroProfile hero)=>a!=null && a.IsGear && a.InBag(hero.hero) && items.Contains(a);
        public bool Toggle(LootAward a,HeroProfile hero)
        {
            if(!CanWear(a,hero)) return false;
            var old=hero.equippedItems[a.slot];
            if(old!=null)
            {
                if(!hero.Wear(old.Gear)) return false;
                old.worn=false;
                hero.equippedItems[a.slot]=null;
            }
            if(old==a) return true;
            if(!hero.Wear(a.Gear)) return false;
            hero.equippedItems[a.slot]=a;
            a.worn=true;
            return true;
        }

        public bool ImproveCharm(LootAward a,HeroProfile hero,VillageLedger wallet)
        {
            if(!CanWear(a,hero) || a.slot!=2 || a.upgrade>=3 || wallet.gold<a.ForgeCost) return false;
            wallet.gold-=a.ForgeCost;
            a.upgrade++;
            return true;
        }

        void Forget(LootAward a)
        {
            items.Remove(a);
            consumed.Add(a.id);
        }

        public bool Sell(LootAward a,HeroProfile hero,VillageLedger wallet,int count)
        {
            if(a==null || !items.Contains(a) || a.pending || a.worn || count<=0 || count>a.quantity ||
               !a.stored && a.hero!=hero.hero) return false;
            long value=(long)a.Price(definitions)*count;
            if(value<0 || value>int.MaxValue-wallet.gold) return false;
            if(a.IsGear && !a.stored && !hero.RemoveSpare(a.Gear)) return false;
            wallet.gold+=(int)value;
            if(count==a.quantity) Forget(a);
            else a.quantity-=count;
            return true;
        }

        public bool Transfer(LootAward a,HeroProfile hero,bool toStorage)
        {
            if(a==null || a.worn || !items.Contains(a) || (!a.pending && a.stored==toStorage) ||
                (!a.stored && a.hero!=hero.hero) || (!toStorage && a.IsGear && a.hero!=hero.hero)) return false;
            int dest=Empty(toStorage,hero.hero);
            if(!a.IsGear)
            {
                int remaining=a.quantity;
                foreach(var stack in items)
                    if(stack!=a && !stack.pending && stack.kind==a.kind && (toStorage?stack.stored:stack.InBag(hero.hero)))
                        remaining-=stack.StackSize(definitions)-stack.quantity;
                if(remaining>0 && dest<0) return false;
                foreach(var stack in items)
                {
                    if(stack==a || stack.pending || stack.kind!=a.kind || !(toStorage?stack.stored:stack.InBag(hero.hero))) continue;
                    int n=Math.Min(a.quantity,stack.StackSize(definitions)-stack.quantity);
                    stack.quantity+=n;
                    a.quantity-=n;
                    if(a.quantity==0) break;
                }
                if(a.quantity==0){Forget(a);return true;}
                a.hero=hero.hero;
            }
            else
            {
                if(dest<0) return false;
                if(!a.stored && !hero.RemoveSpare(a.Gear)) return false;
                if(!toStorage && !hero.Gain(a.Gear)) return false;
            }
            a.cell=dest;
            a.pending=false;
            a.stored=toStorage;
            return true;
        }

        public LootAward Split(LootAward a,int count)
        {
            if(a==null || a.IsGear || a.pending || !items.Contains(a) || count<=0 || count>=a.quantity) return null;
            int dest=Empty(a.stored,a.hero);
            if(dest<0) return null;
            var copy=new LootAward{kind=a.kind,hero=a.hero,stored=a.stored,quantity=count,source=a.source,
                level=a.level,run=a.run,cell=dest};
            a.quantity-=count;
            items.Add(copy);
            ids?.Add(copy.id);
            return copy;
        }

        public bool Place(LootAward a,int cell)
        {
            if(a==null || a.pending || !items.Contains(a) || cell<0 || cell>=(a.stored?StorageLimit:CampaignProgress.Capacity)) return false;
            var other=items.Find(x=>!x.pending && x.cell==cell && (a.stored?x.stored:x.InBag(a.hero)));
            if(other==a) return false;
            if(other!=null && !a.IsGear && other.kind==a.kind)
            {
                int moved=Math.Min(a.quantity,other.StackSize(definitions)-other.quantity);
                if(moved<=0) return false;
                other.quantity+=moved;
                a.quantity-=moved;
                if(a.quantity==0) Forget(a);
                return true;
            }
            if(other!=null) other.cell=a.cell;
            a.cell=cell;
            return true;
        }

        public bool Bind(HeroProfile[] roster,LootBook book)
        {
            definitions=book;
            if(!catalog || expansions<0 || expansions>1000 || !Valid()) return false;
            var cells=new HashSet<(int,int)>();
            var counts=new int[4,9];
            foreach(var p in roster) Array.Clear(p.equippedItems,0,3);
            foreach(var a in items)
            {
                if(a.quantity>a.StackSize(book) || (uint)a.hero>=4) return false;
                if(a.pending){if(!a.stored) return false; continue;}
                if(a.cell<0 || a.cell>=(a.stored?StorageLimit:CampaignProgress.Capacity) ||
                    !cells.Add((a.stored?4:a.hero,a.cell))) return false;
                if(!a.IsGear || a.stored) continue;
                counts[a.hero,a.Gear.Index]++;
                if(!a.worn) continue;
                var p=roster[a.hero];
                if(p.equippedItems[a.slot]!=null || p.Worn(a.slot)!=a.rarity) return false;
                p.equippedItems[a.slot]=a;
            }
            for(int i=0;i<4;i++)
            {
                for(int s=0;s<3;s++) if(roster[i].Worn(s)>=0 && roster[i].equippedItems[s]==null) return false;
                for(int j=0;j<9;j++) if(counts[i,j]!=roster[i].Copies(new Spoil(i,j/3,j%3))) return false;
            }
            return true;
        }
    }
}

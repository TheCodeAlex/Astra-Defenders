using System;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public sealed class SmithStep
    {
        public int ore,plants,trophies;
        public LootKind weaponPlant,armorPlant,trophy;
        public LootKind Plant(int slot)=>slot==0?weaponPlant:armorPlant;
        public bool Valid(int slot)
        {
            var p=Plant(slot);
            bool herb=p==LootKind.Herb || p==LootKind.Flower ||
                p>=LootKind.FireBloom && p<=LootKind.BloodLotus;
            return herb && ore>0 && plants>0 && trophies>=0 &&
                (trophies==0 || trophy>=LootKind.Chitin && trophy<=LootKind.EmberHeart);
        }

        public bool Affordable(LootVault vault,LootAward item)=>Valid(item.slot) &&
            vault.Count(LootKind.Ore,item.hero)>=ore &&
            vault.Count(Plant(item.slot),item.hero)>=plants &&
            (trophies==0 || vault.Count(trophy,item.hero)>=trophies);
    }

    [CreateAssetMenu(menuName="Astra/Smith recipes")]
    public sealed class SmithBook:ScriptableObject
    {
        public const int Limit=5;
        public SmithStep[] steps;
        public SmithStep Next(LootAward a)
        {
            if(a==null || !a.IsGear || a.slot is not (0 or 1) || (uint)a.upgrade>=Limit ||
                steps==null || steps.Length!=Limit) return null;
            return steps[a.upgrade];
        }
    }

    public sealed partial class LootVault
    {
        // The confirmation is for this exact instance and displayed rank, never a look-alike.
        public bool Temper(LootAward item,HeroProfile hero,SmithBook smith,int expectedRank)
        {
            if(!catalog || !smith || !CanWear(item,hero) || !item.Valid || item.upgrade!=expectedRank) return false;
            var step=smith.Next(item);
            if(step==null || !step.Affordable(this,item)) return false;
            // Each validated ingredient belongs to a different kind. Check the entire bill
            // before consuming any stack, using the same owner filter for both operations.
            Spend(LootKind.Ore,step.ore,hero.hero);
            Spend(step.Plant(item.slot),step.plants,hero.hero);
            if(step.trophies>0) Spend(step.trophy,step.trophies,hero.hero);
            item.upgrade++;
            return true;
        }
    }
}

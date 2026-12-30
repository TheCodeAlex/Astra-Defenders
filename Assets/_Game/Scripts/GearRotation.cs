using System;
using System.Collections.Generic;
using UnityEngine;
using Random=System.Random;

namespace Astra
{
    public sealed partial class LootVault
    {
        // Each pair gives one piece to the player and one to a different hero.
        // Bits 0..3 hold remaining guests, high bits store the second recipient + 1.
        [SerializeField] int[] gearPairs=new int[4];

        public Spoil NextGear(Spoil roll,int owner,Random rng)
        {
            if(gearPairs==null || gearPairs.Length!=4) gearPairs=new int[4];
            int state=gearPairs[owner],pending=state>>4;
            int guests=15 & ~(1<<owner);
            int mask=state & guests;
            if(pending>=1 && pending<=4)
            {
                gearPairs[owner]=mask;
                return new Spoil(pending-1,roll.slot,roll.rarity);
            }
            if(mask==0) mask=guests;
            int other=-1,count=0;
            for(int i=0;i<4;i++)
                if((mask & (1<<i))!=0 && rng.Next(++count)==0) other=i;
            bool ownFirst=rng.Next(2)==0;
            gearPairs[owner]=(mask & ~(1<<other)) | (((ownFirst?other:owner)+1)<<4);
            return new Spoil(ownFirst?owner:other,roll.slot,roll.rarity);
        }

        // Resolve once when generating a reward, before sealing or collecting it.
        public List<LootAward> Distribute(List<LootAward> awards,int owner,Random rng)
        {
            if(awards!=null) foreach(var award in awards)
                if(award.IsGear && award.source!=LootSource.Chapter)
                    award.SetGear(NextGear(award.Gear,owner,rng));
            return awards;
        }
    }
}
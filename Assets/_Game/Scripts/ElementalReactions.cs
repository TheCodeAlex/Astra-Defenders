using System;
using UnityEngine;

namespace Astra
{
    [Flags] public enum ElementType { None=0, Fire=1, Ice=2, Lightning=4 }
    public enum ElementSource { Hero, Tower, Companion, Ultimate, Meteor }
    public enum Reaction { None, ThermalShock, Overload, Fracture }

    public readonly struct StatusEffectDefinition
    {
        public readonly float duration, power;
        public StatusEffectDefinition(float seconds,float strength)
        {
            duration=seconds;
            power=strength;
        }
    }

    public struct StatusEffectInstance
    {
        public ElementSource source;
        public float remaining,power;
        public bool Active=>remaining>0;
        public void Set(ElementSource origin,StatusEffectDefinition effect,float resistance=0)
        {
            source=origin;
            power=effect.power*(1-resistance);
            remaining=effect.duration;
        }
        public void Tick(float dt)
        {
            if(!Active) return;
            remaining-=dt;
            if(remaining<=0) this=default;
        }
    }

    public readonly struct ElementalReactionDefinition
    {
        public readonly Reaction kind;
        public readonly ElementType pair;
        public readonly float power;
        public ElementalReactionDefinition(Reaction reaction,ElementType elements,float strength)
        {
            kind=reaction;pair=elements;power=strength;
        }
    }

    public static class ElementalReactionResolver
    {
        public const float Radius=3, Duration=3, Cooldown=1.5f, BossResistance=.5f;
        public static readonly ElementalReactionDefinition Shock=new(Reaction.ThermalShock,ElementType.Fire|ElementType.Ice,.35f);
        public static readonly ElementalReactionDefinition Blast=new(Reaction.Overload,ElementType.Fire|ElementType.Lightning,.25f);
        public static readonly ElementalReactionDefinition Break=new(Reaction.Fracture,ElementType.Ice|ElementType.Lightning,.20f);
        static readonly ElementalReactionDefinition[] Pairs={Shock,Blast,Break};

        // A hit can complete one pair. Rotate ties so a three-element build uses all three.
        public static ElementalReactionDefinition Resolve(ElementType active,ElementType incoming,Reaction last)
        {
            for(int i=0;i<Pairs.Length;i++)
            {
                var rule=Pairs[((int)last+i)%Pairs.Length];
                if((active&rule.pair)==rule.pair && (incoming&rule.pair)!=0) return rule;
            }
            return default;
        }
    }

    public sealed class StatusEffectController
    {
        public StatusEffectInstance Burning,Chilled,Frozen,Electrified,Fracture;
        // A fire tower or meteor primes a reaction without changing the hero's burn ticks.
        public StatusEffectInstance Heat;
        public Reaction Last {get;private set;}
        public float Cooldown {get;private set;}
        public bool Boss {get;private set;}
        public float MagicDuration=>arcaneSlow.remaining;
        public float Slow=>Mathf.Max(Chilled.power,arcaneSlow.power);
        public float ArmorReduction=>Fracture.power;
        public ElementType Active=>(Burning.Active || Heat.Active?ElementType.Fire:0) |
            (Chilled.Active || Frozen.Active?ElementType.Ice:0) | (Electrified.Active?ElementType.Lightning:0);

        // Independent, bounded slow slots allow a weaker long slow to resume after a stronger one.
        // Hero, companion and one slot per distinct ice tower tier.
        readonly StatusEffectInstance[] chills=new StatusEffectInstance[7];
        StatusEffectInstance arcaneSlow;
        float freezeLock,burnClock;
        int iceHits;
        bool elite;

        public void Reset(Breed breed)
        {
            this.Boss=breed==Breed.Boss;
            elite=breed==Breed.Elite;
            Burning=Heat=Chilled=Frozen=Electrified=Fracture=arcaneSlow=default;
            Array.Clear(chills,0,chills.Length);
            iceHits=0;
            Cooldown=freezeLock=burnClock=0;
            Last=Reaction.None;
        }

        public void SlowByMagic(float seconds,float power)=>
            arcaneSlow.Set(ElementSource.Ultimate,new(seconds,power),Boss?.5f:0);

        void RefreshChill()
        {
            Chilled=default;
            foreach(var slow in chills)
                if(slow.Active && slow.power>=Chilled.power) Chilled=slow;
            if(!Chilled.Active) iceHits=0;
        }

        public ElementalReactionDefinition Apply(ElementType incoming,ElementSource source,float hit,
            float seconds=0,float slow=0,float burn=0,float burnDuration=3)
        {
            if((incoming&ElementType.Fire)!=0)
            {
                if(burn>0)
                {
                    if(!Burning.Active) burnClock=1;
                    Burning.Set(source,new(burnDuration,Mathf.Max(burn,Burning.power)));
                }
                else Heat.Set(source,new(3,hit));
            }
            if((incoming&ElementType.Ice)!=0)
            {
                int slot=source==ElementSource.Companion?1:0;
                float power=slow*(Boss?.5f:1);
                if(source==ElementSource.Tower)
                {
                    slot=2;
                    for(int i=2;i<chills.Length;i++)
                    {
                        if(chills[i].Active && Mathf.Approximately(chills[i].power,power)) {slot=i;break;}
                        if(chills[i].remaining<chills[slot].remaining) slot=i;
                    }
                }
                chills[slot].Set(source,new(seconds,power));
                RefreshChill();
                if(!Boss && freezeLock<=0 && Chilled.Active && ++iceHits>=3)
                {
                    Frozen.Set(source,new(elite?.35f:.65f,1));
                    freezeLock=4;
                    iceHits=0;
                }
            }
            if((incoming&ElementType.Lightning)!=0) Electrified.Set(source,new(3,hit));
            if(Cooldown>0) return default;
            var rule=ElementalReactionResolver.Resolve(Active,incoming,Last);
            if(rule.kind==Reaction.None) return default;
            Cooldown=ElementalReactionResolver.Cooldown;
            Last=rule.kind;
            if(Last==Reaction.Fracture)
                Fracture.Set(source,new(ElementalReactionResolver.Duration,rule.power),Boss?ElementalReactionResolver.BossResistance:0);
            return rule;
        }

        public float Tick(float dt)
        {
            if(dt<=0) return 0;
            Cooldown=Mathf.Max(0,Cooldown-dt);
            freezeLock=Mathf.Max(0,freezeLock-dt);
            Heat.Tick(dt);
            Electrified.Tick(dt);
            Frozen.Tick(dt);
            Fracture.Tick(dt);
            arcaneSlow.Tick(dt);
            if(Chilled.Active)
            {
                for(int i=0;i<chills.Length;i++) chills[i].Tick(dt);
                RefreshChill();
            }
            if(!Burning.Active) return 0;
            burnClock-=Mathf.Min(dt,Burning.remaining);
            float damage=0;
            while(burnClock<=.0001f)
            {
                burnClock+=1;
                damage+=Burning.power;
            }
            Burning.Tick(dt);
            return damage;
        }
    }
}
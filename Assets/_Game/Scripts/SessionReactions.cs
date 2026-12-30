using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        void Infuse(Foe f,ElementType elementsHit,ElementSource source,float hit,
            float seconds=0,float slow=0,float burn=0)
        {
            if(match.Finished || elementsHit==ElementType.None) return;
            var state=f.status;
            bool frozen=state.Frozen.Active;
            var reaction=state.Apply(elementsHit,source,hit,seconds,slow,burn,mods.burnSeconds);
            if(!frozen && state.Frozen.Active && f.hp.Alive) FreezeCrown(f);
            if(reaction.kind==Reaction.None) return;
            match.totals.reactions[(int)reaction.kind-1]++;

            // Secondary damage never enters HeroImpact, tower targeting or status application.
            float power=hit*reaction.power;
            float Resist(Foe target)=>target.Boss?1-ElementalReactionResolver.BossResistance:1;
            if(reaction.kind==Reaction.ThermalShock)
                ReactionHit(f,power*Resist(f));
            else if(reaction.kind==Reaction.Overload)
            {
                const float radius=ElementalReactionResolver.Radius;
                foreach(var other in foes)
                    if(other.hp.Alive && (other.Pos-f.Pos).sqrMagnitude<=radius*radius)
                        ReactionHit(other,power*Resist(other));
            }
            ShowReaction(f,reaction.kind);
        }

        void TickStatuses(Foe f,float dt)
        {
            f.orbitLock-=dt;
            if(!f.hp.Alive) return;
            bool frozen=f.status.Frozen.Active;
            float damage=f.status.Tick(dt);
            if(frozen && !f.status.Frozen.Active)
            {
                f.anim.speed=1;
                Sparks(f.Pos,1,7,2.1f);
            }
            if(damage>0)
            {
                Hurt(f,damage);
                Embers(f.Pos);
            }
        }
    }
}
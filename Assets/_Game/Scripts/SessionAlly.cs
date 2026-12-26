using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static bool bringAlly;
        Transform ally,allyWeapon;
        Animator allyRig;
        float allyDelay,allyPose;
        bool following;
        const float AllyRange=14,AllyPeriod=1.3f,AllyHit=19;

        void SpawnAlly()
        {
            ally=Villager(3,hero.position-hero.right*1.6f,hero.rotation);
            ally.name="Ива";
            if(owner!=3) forge.Dress(ally,3,profiles[3],false);
            // The same equipped crossbow can appear twice when a ranger hires Iva.
            allyWeapon=owner==3?System.Array.Find(ally.GetComponentsInChildren<Transform>(true),
                t=>t.name==forge.Crossbow.name && t.parent.name=="handslot.r"):forge.Crossbow;
            ally.localScale*=.83f;
            allyRig=ally.GetComponentInChildren<Animator>();
            Symbol(ally,ally.position+up*.06f,.89f,5,4);
            var mark=Symbol(ally,ally.position+up*2.22f,.33f,5,4);
            mark.rotation=Quaternion.identity;
            halos.Add((mark,.33f));
        }

        void TickAlly(float dt)
        {
            if(!hp.Alive || match.Finished) return;
            allyDelay-=dt;
            allyPose-=dt;
            Vector3 p=ally.position;
            Vector3 dest=hero.position-hero.right*1.68f-hero.forward*.72f;
            if(dest.sqrMagnitude<8) dest=dest.normalized*2.85f;
            if((dest-p).sqrMagnitude>225) ally.position=p=dest;
            if(allyDelay<=0 && match.phase==Phase.Fighting)
            {
                Foe target=null;
                float best=AllyRange*AllyRange;
                foreach(var f in foes)
                {
                    float d=(f.Pos-p).sqrMagnitude;
                    if(!f.hp.Alive || d>best) continue;
                    target=f;best=d;
                }
                if(target!=null)
                {
                    if(best>.001f) ally.rotation=Quaternion.LookRotation(target.Pos-p);
                    allyRig.SetBool("Move",false);
                    allyRig.CrossFadeInFixedTime("Shoot",.06f,0,0);
                    allyDelay=AllyPeriod;allyPose=.39f;following=false;
                    Trail(new[]{p+up*1.1f+ally.forward*.55f,target.Pos+up},5,.16f,.46f);
                    Sparks(target.Pos+up,1,5,2);
                    Hurt(target,AllyHit);
                    return;
                }
            }
            if(allyPose>0) return;
            bool moving=(p-dest).sqrMagnitude>(following?.06f:1.2f);
            if(moving)
            {
                ally.rotation=Quaternion.LookRotation(dest-p);
                ally.position=MoveTowards(p,dest,8.5f*dt);
            }
            if(following!=moving || (allyPose<=0 && allyPose+dt>0))
            {
                following=moving;
                allyRig.SetBool("Move",moving);
                allyRig.CrossFadeInFixedTime(moving?"Run":"Idle",.1f,0,0);
            }
        }
    }
}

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
        Foe allyTarget;
        int allySerial;
        const float AllyPoseTime=.39f,AllyRelease=.15f;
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

        bool ValidAllyTarget()=>match.phase==Phase.Fighting && hp.Alive &&
            allyTarget.serial==allySerial && allyTarget.hp.Alive &&
            (allyTarget.Pos-ally.position).sqrMagnitude<=AllyRange*AllyRange;

        // LateUpdate runs after the animator has moved the grip to its shooting pose.
        void PoseAllyBow()
        {
            float elapsed=AllyPoseTime-allyPose;
            bool firing=allyTarget!=null && elapsed>=AllyRelease;
            // Keep the rail level through the release frame. Recoil follows the shot.
            float aim=firing?.115f:elapsed<AllyRelease?Mathf.Min(.115f,elapsed):elapsed;
            AlignBow(ally,allyWeapon,aim);
            if(!firing) return;
            var target=allyTarget;
            bool valid=ValidAllyTarget();
            allyTarget=null;
            if(!valid) return;
            Vector3 muzzle=allyWeapon.TransformPoint(new Vector3(0,.095f,1.055f));
            Vector3 hit=target.Pos+up;
            Trail(new[]{muzzle,hit},5,.13f,.46f);
            Sparks(muzzle,1,4,1.35f);
            Sparks(hit,1,5,2);
            Hurt(target,AllyHit);
        }

        void TickAlly(float dt)
        {
            if(!hp.Alive || match.Finished)
            {
                allyTarget=null;
                return;
            }
            allyDelay-=dt;
            allyPose-=dt;
            Vector3 p=ally.position;
            Vector3 dest=hero.position-hero.right*1.68f-hero.forward*.72f;
            if(dest.sqrMagnitude<8) dest=dest.normalized*2.85f;
            if((dest-p).sqrMagnitude>225) ally.position=p=dest;
            if(allyTarget!=null)
            {
                if(!ValidAllyTarget()) allyTarget=null;
                else
                {
                    Vector3 direction=allyTarget.Pos-p;
                    if(direction.sqrMagnitude>.001f) ally.rotation=Quaternion.LookRotation(direction);
                    return;
                }
            }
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
                    allyDelay=AllyPeriod;allyPose=AllyPoseTime;following=false;
                    allyTarget=target;
                    allySerial=target.serial;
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

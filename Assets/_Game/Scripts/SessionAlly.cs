using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static bool bringAlly;
        Transform ally,allyWeapon,allyGlow;
        Animator allyRig;
        float allyDelay,allyPose;
        bool following,alternateCut;
        Foe allyTarget;
        int allySerial,allyRank;
        Recruit allyMember;
        RecruitTier allyStats;
        bool Frontline=>allyMember.role==CompanyRole.Vanguard;
        float PoseLength=>Frontline?.52f:allyMember.role==CompanyRole.Frost?.56f:.39f;
        float ReleaseTime=>Frontline?.19f:allyMember.role==CompanyRole.Frost?.22f:.15f;

        void SpawnAlly()
        {
            allyMember=recruits.ById(wallet.contractId)??recruits.ById(0);
            allyRank=wallet.RecruitRank(allyMember.id);
            allyStats=allyMember.tiers[allyRank];
            ally=Villager(allyMember.Rig,Formation(),hero.rotation);
            ally.name=allyMember.title;
            allyWeapon=forge.OutfitRecruit(ally,allyMember,allyRank,false);
            ally.localScale*=Frontline?.91f:.83f;
            allyRig=ally.GetComponentInChildren<Animator>();
            int tint=allyMember.Tint;
            Symbol(ally,ally.position+up*.06f,.89f,tint,4);
            var mark=Symbol(ally,ally.position+up*(Frontline?2.45f:2.22f),.33f,tint,4);
            mark.rotation=Quaternion.identity;
            halos.Add((mark,.33f));
            allyGlow=Symbol(ally,ally.position,.2f,tint,1);
            allyGlow.gameObject.SetActive(false);
        }

        Vector3 Formation()
        {
            var dest=hero.position-hero.right*(Frontline?1.35f:1.68f)+hero.forward*(Frontline?1.65f:-.72f);
            return dest.sqrMagnitude<8?(dest==zero?back:dest.normalized)*2.85f:dest;
        }

        bool ValidAllyTarget()=>match.phase==Phase.Fighting && hp.Alive &&
            allyTarget.serial==allySerial && allyTarget.hp.Alive &&
            (allyTarget.Pos-ally.position).sqrMagnitude<=allyStats.range*allyStats.range;

        // Sample weapon sockets in LateUpdate, once the rig has reached the impact pose.
        void ReleaseAllyAttack()
        {
            float elapsed=PoseLength-allyPose;
            bool firing=allyTarget!=null && elapsed>=ReleaseTime;
            bool bow=allyMember.role==CompanyRole.Crossbow;
            if(bow)
            {
                float aim=firing?.115f:elapsed<ReleaseTime?Mathf.Min(.115f,elapsed):elapsed;
                AlignBow(ally,allyWeapon,aim);
            }
            Vector3 muzzle=allyWeapon.TransformPoint(bow?new Vector3(0,.095f,1.055f):up*(Frontline?1.02f:1.28f));
            allyGlow.gameObject.SetActive(allyTarget!=null);
            if(allyTarget!=null)
            {
                allyGlow.SetPositionAndRotation(muzzle,view.transform.rotation);
                allyGlow.localScale=one*Mathf.Lerp(.08f,bow?.27f:.49f,elapsed/ReleaseTime);
            }
            if(!firing) return;
            var target=allyTarget;
            bool valid=ValidAllyTarget();
            allyTarget=null;
            if(!valid) return;
            var center=target.Pos;
            var hit=center+up;
            Sparks(muzzle,Frontline?0:1,4,1.35f);
            if(bow)
            {
                Trail(new[]{muzzle,hit},5,.13f,.46f);
                Sparks(hit,1,5,2);
                Hurt(target,allyStats.damage);
            }
            else if(Frontline)
            {
                var arc=new Vector3[19];
                for(int i=0;i<arc.Length;i++)
                {
                    float t=i/18f;
                    arc[i]=ally.position+up*(alternateCut?1.6f-t:.85f)+
                        Quaternion.Euler(0,150*t-75,0)*ally.forward*allyStats.range;
                }
                Trail(arc,4,.23f,1.35f);
                for(int i=0;i<arc.Length;i++) arc[i]=Lerp(ally.position+up,arc[i],.8f);
                Trail(arc,0,.15f,.52f);
                foreach(var f in foes)
                {
                    var offset=f.Pos-ally.position;
                    if(!f.hp.Alive || offset.sqrMagnitude>allyStats.range*allyStats.range ||
                        (offset.sqrMagnitude>.001f && Dot(offset.normalized,ally.forward)<.258819f)) continue;
                    Sparks(f.Pos+up,0,4,2);
                    Hurt(f,allyStats.damage);
                }
            }
            else
            {
                Trail(new[]{muzzle,hit},1,.2f,.74f);
                Shock(center,allyStats.radius,elements[1]);
                for(int i=0;i<6;i++)
                {
                    var side=Quaternion.Euler(0,60*i,0)*forward*allyStats.radius;
                    Trail(new[]{center+side*.74f+up*.14f,center+side*.57f+up*1.35f},1,.27f,.64f);
                }
                foreach(var f in foes)
                    if(f.hp.Alive && (f.Pos-center).sqrMagnitude<=allyStats.radius*allyStats.radius)
                    {
                        Hurt(f,allyStats.damage);
                        Infuse(f,ElementType.Ice,ElementSource.Companion,allyStats.damage,2,allyStats.slow);
                    }
            }
        }

        void TickAlly(float dt)
        {
            if(!hp.Alive || match.Finished)
            {
                allyTarget=null;
                allyGlow.gameObject.SetActive(false);
                if(following || allyPose>0)
                {
                    allyPose=0;following=false;
                    allyRig.SetBool("Move",false);
                    allyRig.CrossFadeInFixedTime("Idle",.1f,0,0);
                }
                return;
            }
            allyDelay-=dt;
            allyPose-=dt;
            Vector3 p=ally.position;
            var dest=Formation();
            if((dest-p).sqrMagnitude>225){ally.position=p=dest;allyTarget=null;}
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
            if(allyPose>0) return;
            // Keep the guard near the hero while letting him meet a nearby threat.
            if(Frontline && match.phase==Phase.Fighting)
            {
                float distance=6.5f*6.5f;
                Foe intercept=null;
                foreach(var f in foes)
                {
                    var d=(f.Pos-p).sqrMagnitude;
                    if(!f.hp.Alive || d>distance || (f.Pos-hero.position).sqrMagnitude>49) continue;
                    distance=d;intercept=f;
                }
                if(intercept!=null)
                {
                    var offset=intercept.Pos-p;
                    dest=p+offset.normalized*Mathf.Max(0,offset.magnitude-allyStats.range*.7f);
                    if(dest.sqrMagnitude<8) dest=dest==zero?p:dest.normalized*2.85f;
                    if(distance>.001f) ally.rotation=Quaternion.LookRotation(offset);
                }
            }
            if(allyDelay<=0 && match.phase==Phase.Fighting)
            {
                Foe target=null;
                float best=allyStats.range*allyStats.range;
                foreach(var f in foes)
                {
                    float d=(f.Pos-p).sqrMagnitude;
                    if(!f.hp.Alive || d>best || (Frontline && (f.Pos-hero.position).sqrMagnitude>49)) continue;
                    target=f;best=d;
                }
                if(target!=null)
                {
                    if(best>.001f) ally.rotation=Quaternion.LookRotation(target.Pos-p);
                    allyRig.SetBool("Move",false);
                    string motion=Frontline?(alternateCut?"Attack":"Diagonal"):
                        allyMember.role==CompanyRole.Frost?"Cast":"Shoot";
                    alternateCut=!alternateCut;
                    allyRig.CrossFadeInFixedTime(motion,.06f,0,0);
                    allyDelay=allyStats.period;allyPose=PoseLength;following=false;
                    allyTarget=target;
                    allySerial=target.serial;
                    return;
                }
            }
            bool moving=(p-dest).sqrMagnitude>(following?.06f:1.2f);
            if(moving)
            {
                ally.rotation=Quaternion.LookRotation(dest-p);
                var step=MoveTowards(p,dest,8.5f*dt);
                if(step.sqrMagnitude<7.29f)
                {
                    var normal=p.normalized;
                    var tangent=Cross(up,normal);
                    step=(p+(Dot(tangent,dest-p)<0?-tangent:tangent)*8.5f*dt).normalized*2.74f;
                }
                ally.position=step;
            }
            if(following!=moving || allyPose+dt>0)
            {
                following=moving;
                allyRig.SetBool("Move",moving);
                allyRig.CrossFadeInFixedTime(moving?"Run":"Idle",.1f,0,0);
            }
        }
    }
}

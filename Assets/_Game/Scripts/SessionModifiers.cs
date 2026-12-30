using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    [System.Serializable]
    public sealed class ModifierSettings
    {
        public float extraPower=.5f,extraStep=.15f;
        public float splashRadius=2.5f,splashPower=.25f;
        public float orbitRadius=3.35f,orbitPower=.5f,orbitSpeed=145,orbitInterval=.45f;
        public float burnPower=.2f;
        public int burnSeconds=3;
        public float icePower=.1f,iceSlow=.1f,iceDuration=2.5f;
        public float lightningPower=.35f,lightningRange=4;
        public float rainCooldown=9,rainRadius=3,rainPower=1.5f,rainRange=24;
        public float Extra(int rank)=>extraPower+(rank-1)*extraStep;
    }

    public partial class Session
    {
        ModifierSettings mods=>rules.modifiers;
        int Rank(Talent t)=>talents.Rank(t);
        float echoDelay,rainTimer,orbitAngle;
        readonly List<Transform> satellitesHero=new();
        readonly List<TrailRenderer> satelliteTrails=new();
        readonly List<Foe> adjacent=new(4);
        readonly List<Foe> marked=new(6);
        sealed class Meteor
        {
            public Vector3 point;
            public Transform body;
            public LineRenderer marker;
            public float remaining;
        }
        readonly List<Meteor> falling=new();

        int ElementColor()
        {
            if(Rank(Talent.Fire)>0) return 0;
            if(Rank(Talent.Ice)>0) return 1;
            return Rank(Talent.Spark)>0?2:1;
        }

        // Secondary hits go directly through ApplyHit. They cannot trigger another chain or blast.
        void HeroImpact(Foe f,DamageRoll damage)
        {
            if(!f.hp.Alive || match.Finished) return;
            Vector3 center=f.Pos;
            int fire=Rank(Talent.Fire),ice=Rank(Talent.Ice),spark=Rank(Talent.Spark),blast=Rank(Talent.Blast);
            ApplyHit(f,damage*(1+ice*mods.icePower));
            var incoming=(fire>0?ElementType.Fire:0)|(ice>0?ElementType.Ice:0)|(spark>0?ElementType.Lightning:0);
            Infuse(f,incoming,ElementSource.Hero,damage.amount,mods.iceDuration,ice*mods.iceSlow,
                damage.amount*mods.burnPower*fire);
            if(fire>0 && f.hp.Alive) Embers(center);
            if(ice>0) Frost(center);
            if(spark>0)
            {
                adjacent.Clear();
                for(int i=0;i<spark;i++)
                {
                    var next=Nearest(center,mods.lightningRange,f,adjacent);
                    if(next==null) break;
                    adjacent.Add(next);
                    Beam(center+up,next.Pos+up,2);
                    var arc=damage*mods.lightningPower;
                    ApplyHit(next,arc);
                    Infuse(next,ElementType.Lightning,ElementSource.Hero,arc.amount);
                }
            }
            if(blast>0) Burst(center,mods.splashRadius,damage*mods.splashPower*blast,f,ElementColor());
        }

        Foe Nearest(Vector3 point,float range,Foe except,List<Foe> skip)
        {
            float best=range*range;
            Foe result=null;
            foreach(var candidate in foes)
            {
                if(candidate==except || !candidate.hp.Alive || skip.Contains(candidate)) continue;
                float d=(candidate.Pos-point).sqrMagnitude;
                if(d>best) continue;
                best=d;
                result=candidate;
            }
            return result;
        }

        void Burst(Vector3 point,float radius,DamageRoll damage,Foe except,int color,
            ElementType element=ElementType.None,ElementSource source=ElementSource.Ultimate)
        {
            Shock(point,radius,elements[color]);
            foreach(var other in foes)
                if(other!=except && other.hp.Alive && (other.Pos-point).sqrMagnitude<=radius*radius)
                {
                    ApplyHit(other,damage);
                    Infuse(other,element,source,damage.amount);
                }
        }

        void Embers(Vector3 point)
        {
            Sparks(point,0,6,1.9f);
            for(int i=0;i<3;i++)
            {
                var off=Quaternion.Euler(0,120*i+Time.time*80,0)*forward*.36f;
                Trail(new[]{point+off+up*.35f,point+off*1.25f+up*.85f,point+off+up*1.48f},0);
            }
        }



        Transform MagicOrb(Vector3 start,Quaternion rot,int kind,float size)
        {
            var orb=Instantiate(coin,start,rot);
            orb.transform.localScale=one*size;
            ShapeElement(orb.transform,kind);
            var wake=orb.AddComponent<TrailRenderer>();
            wake.sharedMaterial=RuneMaterial(kind,0);
            wake.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            wake.time=.14f;
            wake.startWidth=size*.89f;
            wake.endWidth=0;
            wake.minVertexDistance=.05f;
            return orb.transform;
        }

        void Orbit(float dt)
        {
            int count=Rank(Talent.Orbit);
            if(count==0) return;
            while(satellitesHero.Count<count)
            {
                var item=MagicOrb(hero.position+up,Quaternion.identity,2,.48f);
                if(!RangedHero) grove.SpectralBlade(item);
                var trail=item.GetComponent<TrailRenderer>();
                trail.time=.095f;
                satelliteTrails.Add(trail);
                satellitesHero.Add(item);
            }
            float radius=RangedHero?mods.orbitRadius:2.55f;
            float previous=orbitAngle;
            orbitAngle+=dt*mods.orbitSpeed;
            var sight=(hero.position+up*1.2f-view.transform.position).normalized;
            float density=Mathf.Lerp(1,.8f,Mathf.InverseLerp(1,4,count));
            for(int i=0;i<count;i++)
            {
                var item=satellitesHero[i];
                float phase=360f*i/count;
                var rotation=Quaternion.Euler(0,orbitAngle+phase,0);
                var from=hero.position+Quaternion.Euler(0,previous+phase,0)*forward*radius;
                var to=hero.position+rotation*forward*radius;
                item.SetPositionAndRotation(to+up,rotation*Quaternion.Euler(0,90,45));
                // Shrink the effect as it crosses the hero in screen space.
                // Damage still follows the swept world-space segment below.
                float gap=Cross(item.position-view.transform.position,sight).magnitude;
                float clear=Mathf.SmoothStep(.44f,1,Mathf.InverseLerp(.51f,1.74f,gap));
                float size=density*clear;
                item.localScale=one*((RangedHero?.48f:1)*size);
                satelliteTrails[i].startWidth=(RangedHero?.235f:.13f)*size;
                if(match.phase!=Phase.Fighting) continue;
                var segment=to-from;
                foreach(var f in foes)
                {
                    if(!f.hp.Alive || f.orbitLock>0) continue;
                    float t=Mathf.Clamp01(Dot(f.Pos-from,segment)/Mathf.Max(.0001f,segment.sqrMagnitude));
                    if((f.Pos-from-t*segment).sqrMagnitude>1) continue;
                    f.orbitLock=mods.orbitInterval;
                    HeroImpact(f,HeroDamage()*mods.orbitPower);
                }
            }
        }

        void Rain(float dt)
        {
            int rank=Rank(Talent.Meteor);
            if(rank==0) return;
            rainTimer=Mathf.Max(0,rainTimer-dt);
            if(match.phase!=Phase.Fighting) return;
            if(rainTimer<=0)
            {
                marked.Clear();
                for(int i=0;i<rank+1;i++)
                {
                    var target=Nearest(hero.position,mods.rainRange,null,marked);
                    if(target==null && marked.Count==0) break;
                    if(target!=null) marked.Add(target);
                    else target=marked[i%marked.Count];
                    float delay=.5f+i*.17f;
                    Vector3 point=MoveTowards(target.Pos,zero,Mathf.Min(1.3f,target.stats.speed*delay));
                    var orb=MagicOrb(point+up*14,Quaternion.Euler(90,0,0),0,1.12f);
                    Glow(orb,1.8f,0);
                    var targetRing=Ring(point,mods.rainRadius,elements[0],.08f);
                    Symbol(targetRing.transform,point+up*.22f,mods.rainRadius,4,3);
                    falling.Add(new Meteor{point=point,body=orb,remaining=delay,marker=targetRing});
                }
                if(marked.Count>0) rainTimer=mods.rainCooldown;
            }
            for(int i=falling.Count-1;i>=0;i--)
            {
                var rock=falling[i];
                rock.remaining-=dt;
                rock.body.position=rock.point+up*(.4f+14*Mathf.Clamp01(rock.remaining/.5f));
                if(rock.remaining>0) continue;
                Burst(rock.point,mods.rainRadius,HeroDamage()*mods.rainPower,null,0,ElementType.Fire,ElementSource.Meteor);
                sound.Play(Cue.Fire,Distance(hero.position,rock.point));
                Embers(rock.point);
                Destroy(rock.body.gameObject);
                Destroy(rock.marker.gameObject);
                falling.RemoveAt(i);
            }
        }

        void ResetActiveSkills()
        {
            echoDelay=0;
            foreach(var rock in falling)
            {
                Destroy(rock.body.gameObject);
                Destroy(rock.marker.gameObject);
            }
            falling.Clear();
            if(match.Finished || !hp.Alive)
                foreach(var orb in satellitesHero) orb.gameObject.SetActive(false);
        }

        void TickModifiers(float dt)
        {
            if(!hp.Alive)
            {
                ResetActiveSkills();
                return;
            }
            foreach(var orb in satellitesHero)
                if(!orb.gameObject.activeSelf) orb.gameObject.SetActive(true);
            if(echoDelay>0 && (echoDelay-=dt)<=0) Slash(mods.Extra(Rank(Talent.Volley)));
            Orbit(dt);
            Rain(dt);
        }
    }
}

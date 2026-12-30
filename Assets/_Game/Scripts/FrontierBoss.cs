using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] GuardianPieces={"Body","Mask","Left","Right","Orbit","West","East"};

        Transform[] MountGuardian(Transform root,bool ice)
        {
            var parts=new Transform[GuardianPieces.Length];
            var scale=root.lossyScale;
            for(int i=0;i<parts.Length;i++)
            {
                string key=(ice?"Rime":"Cinder")+GuardianPieces[i];
                var node=forge.Mount(root,key,zero,Quaternion.identity).transform;
                node.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
                parts[i]=node;
            }
            return parts;
        }

        float chilledUntil;
        readonly LineRenderer[] omens=new LineRenderer[5];
        int omenCount;
        const float OmenRadius=2.3f;

        void AnimateGuardian(Foe f)
        {
            if(f.parts==null) return;
            bool ice=map==Battlefield.Pass;
            bool furious=f.hp.Value<=f.max*stage.bossPhase;
            float t=Time.time*(furious?1.55f:1);
            float hover=ice?.17f*Mathf.Sin(3*t):.07f*Mathf.Sin(t*5);
            float charge=Mathf.Clamp01(f.windup/rules.warningTime);
            float strike=Mathf.Clamp01(f.strikeIn/f.StrikeDelay);
            void Pose(int index,Vector3 position,Quaternion rotation)
            {
                f.parts[index].position=f.Pos+f.body.rotation*position;
                f.parts[index].localRotation=rotation;
            }
            Pose(0,up*hover,Quaternion.Euler(0,Mathf.Sin(t*2)*5,0));
            Pose(1,up*(3.46f+hover),Quaternion.Euler(8-22*charge,10*Mathf.Sin(t*2),0));
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                float flare=(ice?6:3)*Mathf.Sin(t*(ice?2:5))+charge*16+(furious?7:0);
                Pose(i+5,new Vector3(1.17f*s,3.03f+hover,-.83f),Quaternion.Euler(-7*charge,s*flare,-s*flare));
                float arc=ice?s*Mathf.Sin(3*t)*.4f:s*.25f*Mathf.Cos(5*t);
                float punch=i==1 && f.motion=="Hit"?Mathf.Sin((1-strike)*Mathf.PI):0;
                Pose(i+2,new Vector3(s*(2.03f+charge*.69f),2.05f+arc+hover+charge*2.25f,1+1.5f*punch),
                    Quaternion.Euler(-60*punch,0,s*(7+charge*42)));
            }
            Pose(4,up*(1.4f+hover+.5f*Mathf.Sin(t*2)),Quaternion.Euler(ice?16:-9,t*(ice?55:-85),0));
        }

        void WarnGuardian(Foe f)
        {
            if(f.parts==null || !hp.Alive) return;
            bool ice=map==Battlefield.Pass,phase=f.hp.Value<=f.max*stage.bossPhase;
            omenCount=phase?5:3;
            Vector3 line=(hero.position-f.Pos).normalized;
            line.y=0;
            if(line.sqrMagnitude<.01f) line=forward;
            var side=Cross(up,line.normalized);
            for(int i=0;i<omenCount;i++)
            {
                // A perpendicular ice wall leaves forward/back escape routes. Magma surrounds the last position.
                var offset=ice?side*((i%2==0?1:-1)*((i+1)/2)*4.3f):
                    i==0?zero:Quaternion.Euler(0,(i-1)*360f/(omenCount-1),0)*forward*5.7f;
                var point=hero.position+offset;
                point.y=0;
                var ring=omens[i];
                if(!ring)
                {
                    ring=omens[i]=Ring(point,OmenRadius,danger,.18f);
                    ring.transform.SetParent(transform,true);
                }
                ring.transform.position=point+up*.28f;
                ring.gameObject.SetActive(true);
            }
        }

        void ClearOmens()
        {
            for(int i=0;i<omenCount;i++) omens[i].gameObject.SetActive(false);
            omenCount=0;
        }

        void ResolveOmens()
        {
            bool hit=false;
            for(int i=0;i<omenCount;i++)
            {
                var point=omens[i].transform.position-up*.28f;
                Shock(point,OmenRadius,elements[map==Battlefield.Pass?1:0]);
                if(map==Battlefield.Pass) Frost(point);
                if(Distance(point,hero.position)<=OmenRadius) hit=true;
            }
            if(hit && hp.Alive && immune<=0 && !heroImmortal)
            {
                HitHero(MapDamage(map==Battlefield.Pass?16:27));
                if(map==Battlefield.Pass) chilledUntil=Time.time+2.5f;
            }
            ClearOmens();
        }
    }
}

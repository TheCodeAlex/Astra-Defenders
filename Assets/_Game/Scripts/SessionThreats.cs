using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        const float SwingRadius=1.6f;
        const float ArrowSpeed=13;
        const int WarningLimit=8; // Also the array length in StrikeField.shader.
        static float ReachOf(Foe f)=>f.Boss?2.45f:1.9f;
        static bool InSwing(Foe f,Vector3 position)=>
            (position-f.strikePoint).sqrMagnitude<SwingRadius*SwingRadius &&
            (position-f.Pos).sqrMagnitude<ReachOf(f)*ReachOf(f);

        readonly Vector4[] circles=new Vector4[WarningLimit], attackers=new Vector4[WarningLimit];
        readonly float[] priority=new float[WarningLimit];
        int warningCount;
        Transform strikeField;
        Material strikeInk;
        static readonly int CircleId=Shader.PropertyToID("_Circles"),
            AttackerId=Shader.PropertyToID("_Attackers"), CountId=Shader.PropertyToID("_StrikeCount");
        Vector3 attackFrom;
        float attackETA;
        bool arrowIncoming;

        void PrepareStrikes()
        {
            strikeInk=new Material(Resources.Load<Shader>("StrikeField"));
            strikeField=Symbol(transform,zero,1,3,2);
            strikeField.name="Enemy wind-ups";
            strikeField.GetComponent<Renderer>().sharedMaterial=strikeInk;
            strikeField.gameObject.SetActive(false);
        }

        void AimCue(Vector3 source,float eta,bool arrow)
        {
            if(eta>=attackETA) return;
            attackFrom=source;
            attackETA=eta;
            arrowIncoming=arrow;
        }

        // Draw all wind-ups in one pass so overlapping attacks don't obscure the arena.
        // Keep threats that can still hit first, then order by time to impact.
        void AddStrike(Foe f)
        {
            Vector3 p=f.strikePoint, from=f.Pos;
            float radius=f.Ranged?ArcherImpactRadius:SwingRadius;
            float eta=f.strikeIn;
            if(f.Ranged) eta+=Distance(from+up*1.6f,p+up)/ArrowSpeed;
            bool dangerNow=f.Ranged?Distance(hero.position,p)<=radius:InSwing(f,hero.position);
            if(dangerNow) AimCue(from,eta,f.Ranged);
            float score=dangerNow?eta:eta+10;
            int k=warningCount;
            while(k>0 && priority[k-1]>score)
            {
                if(k<WarningLimit)
                {
                    priority[k]=priority[k-1];
                    circles[k]=circles[k-1];
                    attackers[k]=attackers[k-1];
                }
                k--;
            }
            if(k==WarningLimit) return;
            warningCount=Mathf.Min(WarningLimit,warningCount+1);
            priority[k]=score;
            circles[k]=new Vector4(p.x,p.z,radius,Mathf.Clamp01(1-f.strikeIn/f.StrikeDelay));
            attackers[k]=new Vector4(from.x,from.z,f.Ranged?0:ReachOf(f),dangerNow?1:0);
        }

        void UpdateStrikes()
        {
            warningCount=0;
            attackETA=float.PositiveInfinity;
            if(hp.Alive && !match.Finished)
            {
                foreach(var f in foes)
                    if(f.hp.Alive && f.aimHero && f.strikeIn>0) AddStrike(f);
                foreach(var shot in shots)
                    if(shot.heroTarget && Distance(hero.position,shot.last-up)<=ArcherImpactRadius)
                        AimCue(shot.origin,Distance(shot.body.position,shot.last)/ArrowSpeed,true);
            }
            if(strikeField.gameObject.activeSelf!=(warningCount>0)) strikeField.gameObject.SetActive(warningCount>0);
            if(warningCount==0) return;
            Vector2 min=new(float.MaxValue,float.MaxValue),max=-min;
            for(int i=0;i<warningCount;i++)
            {
                Vector4 c=circles[i];
                Vector2 center=new(c.x,c.y), size=Vector2.one*(c.z+.09f);
                min=Vector2.Min(min,center-size);
                max=Vector2.Max(max,center+size);
            }
            Vector2 pivot=(min+max)*.5f,half=(max-min)*.5f;
            strikeField.position=new Vector3(pivot.x,.215f,pivot.y);
            strikeField.localScale=new Vector3(half.x,half.y,1);
            strikeInk.SetVectorArray(CircleId,circles);
            strikeInk.SetVectorArray(AttackerId,attackers);
            strikeInk.SetInt(CountId,warningCount);
        }

        void DirectionCue(float x,float y)
        {
            if(float.IsPositiveInfinity(attackETA) || Free || !hp.Alive) return;
            var offset=Quaternion.Euler(0,-yaw,0)*(attackFrom-hero.position);
            if(offset.x*offset.x+offset.z*offset.z<.001f) return;
            float angle=Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg;
            float urgency=1-Mathf.Clamp01(attackETA/.42f);
            float distance=94-13*urgency;
            var saved=GUI.matrix;
            RotateUI(x,y,angle);
            float tip=y-distance;
            for(int side=-1;side<=1;side+=2)
            {
                var parent=GUI.matrix;
                RotateUI(x,tip,side*32);
                float origin=side<0?x-18:x;
                Panel(origin-2,tip-4,22,10,Ink);
                Panel(origin,tip-2,18,6,Coral);
                Panel(origin,tip-2,18,2,Color.Lerp(Gold,Color.white,urgency));
                GUI.matrix=parent;
            }
            if(arrowIncoming)
            {
                Panel(x-4,tip+3,8,15,Ink);
                Panel(x-2,tip+4,4,12,Gold);
            }
            GUI.matrix=saved;
        }
    }
}

using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        readonly ParticleSystem[] particles=new ParticleSystem[4];
        int coreStage=-1;
        float coreAlarm, nextSpark;
        static readonly Color[] gemColors={new(.08f,.75f,1),new(1,.70f,.08f),new(1,.29f,.02f),new(1,.04f,.04f)};

        // Emit bursts in world space with a shared particle budget per element.
        void Sparks(Vector3 center,int kind,int count,float speed)
        {
            count=Mathf.CeilToInt(count*ParticleDensity);
            var ps=particles[kind];
            if(!ps)
            {
                var obj=new GameObject("Shards "+kind);
                obj.transform.SetParent(transform,false);
                ps=particles[kind]=obj.AddComponent<ParticleSystem>();
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.maxParticles=kind==1?256:96;
                main.startSize3D=true;
                main.gravityModifier=.65f;
                main.startRotation3D=true;
                var shape=ps.shape; shape.enabled=false;
                var emission=ps.emission; emission.enabled=false;
                var shrink=ps.sizeOverLifetime;shrink.enabled=true;
                shrink.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                var renderer=obj.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode=ParticleSystemRenderMode.Mesh;
                renderer.mesh=kind==1?iceCrystal:coreGem.GetComponent<MeshFilter>().sharedMesh;
                renderer.sharedMaterial=kind==3?danger:kind==1?elementSkin[1]:elements[kind];
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                ps.Play();
            }
            float angle=Time.time*154;
            for(int i=0;i<count;i++)
            {
                var dir=Quaternion.Euler(0,angle+i*137.5f,0)*forward;
                var shot=new ParticleSystem.EmitParams{
                    position=center+up*.22f+dir*.25f,
                    velocity=(dir*(.55f+i%4*.19f)+up*(.57f+i%5*.25f))*speed,
                    startLifetime=.36f+i%4*.09f,
                    startSize3D=kind==1?new Vector3(.13f,.12f,.33f):new Vector3(.085f,.16f,.085f),
                    rotation3D=new Vector3(12,angle+i*137.5f,27)
                };
                ps.Emit(shot,1);
            }
        }

        Material prismSkin,baseSkin;
        readonly Transform[] satellitesCore=new Transform[4];
        readonly float[] struckAt={-10,-10,-10,-10};
        static readonly int HeartHit=Shader.PropertyToID("_Hit"),AttackSides=Shader.PropertyToID("_Strikes");

        void SetupBeacon()
        {
            prismSkin=new Material(Resources.Load<Shader>("Beacon"));
            coreGem.GetComponent<Renderer>().sharedMaterial=prismSkin;
            baseSkin=new Material(fieldSkins[0]);
            baseSkin.SetFloat("_Kind",5);
            var seal=Symbol(transform,up*.157f,5.86f,1,4);
            seal.name="Bastion health";
            seal.GetComponent<Renderer>().sharedMaterial=baseSkin;
            for(int i=0;i<4;i++)
            {
                var satellite=new GameObject("Crown shard "+i,typeof(MeshFilter),typeof(MeshRenderer));
                var tr=satellitesCore[i]=satellite.transform;
                tr.SetParent(transform,false);
                tr.localScale=new Vector3(.35f,.48f,.35f);
                satellite.GetComponent<MeshFilter>().sharedMesh=coreGem.GetComponent<MeshFilter>().sharedMesh;
                var r=satellite.GetComponent<MeshRenderer>();
                r.sharedMaterial=prismSkin;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void StrikeKeep(float damage,Vector3 from)
        {
            if(coreImmortal || damage<=0 || !match.core.Alive) return;
            HitCore(damage);
            int side=(Mathf.RoundToInt(Mathf.Atan2(from.x,from.z)*Mathf.Rad2Deg/90)+4)%4;
            struckAt[side]=Time.time;
        }

        float StrikeGlow(int side)=>Mathf.Clamp01(1-(Time.time-struckAt[side])/.85f);

        void BeaconLight()
        {
            var strikes=new Vector4(StrikeGlow(0),StrikeGlow(1),StrikeGlow(2),StrikeGlow(3));
            float hit=Mathf.Max(Mathf.Max(strikes.x,strikes.y),Mathf.Max(strikes.z,strikes.w));
            AnimateMeridian(hit);
            prismSkin.SetFloat(HeartHit,Mathf.Pow(hit,5)*.8f);
            baseSkin.SetVector(AttackSides,strikes);
            damageOverlay.enabled=coreStage>0 || hit>0;
            if(damageOverlay.enabled)
            {
                fractureSkin.SetVector(AttackSides,strikes);
                fractureSkin.SetFloat("_Stage",coreStage);
            }
            baseSkin.SetFloat(MarkLife,match.core.Value/rules.coreHP);
            for(int i=0;i<4-coreStage;i++)
            {
                float angle=360f*i/(4-coreStage)+Time.time*31;
                var orbit=Quaternion.Euler(0,angle,0);
                satellitesCore[i].position=coreGem.position+orbit*forward*1.86f+up*(.29f*Mathf.Sin(angle*Mathf.Deg2Rad*2));
                satellitesCore[i].rotation=orbit*Quaternion.Euler(21,Time.time*75,0);
            }
        }

        void AnimateCore()
        {
            int stage=match.CoreStage;
            if(coreStage!=stage)
            {
                bool worse=stage>coreStage;
                coreStage=stage;
                prismSkin.SetFloat("_Stage",stage);
                prismSkin.SetColor("_Tint",gemColors[stage]);
                baseSkin.SetColor("_Tint",gemColors[stage]);
                for(int i=0;i<4;i++) satellitesCore[i].gameObject.SetActive(i<4-stage);
                if(!worse) coreAlarm=0;
                if(halos.Count>0 && halos[0].quad)
                    halos[0].quad.GetComponent<Renderer>().sharedMaterial=RuneMaterial(stage==0?1:stage==1?4:stage==2?0:3,1);
                if(stage>0 && worse)
                {
                    coreAlarm=Time.time+3;
                    CameraImpulse(.46f*(1-Mathf.InverseLerp(6,23,hero.position.magnitude)));
                    sound.Play(Cue.Alarm);
                    Shock(zero,5.5f,danger);
                    Sparks(coreGem.position,3,28,4);
                }
            }
            float t=Time.time*(2+stage*1.25f);
            coreGem.position=up*(6.35f+.16f*Mathf.Sin(t));
            BeaconLight();
            if(Time.time>=nextSpark)
            {
                Sparks(coreGem.position-down*.12f,stage==0?1:stage==1?2:3,4,1.35f);
                nextSpark=Time.time+.35f;
            }
        }
    }
}

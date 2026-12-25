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
            var ps=particles[kind];
            if(!ps)
            {
                var obj=new GameObject("Shards "+kind);
                obj.transform.SetParent(transform,false);
                ps=particles[kind]=obj.AddComponent<ParticleSystem>();
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.maxParticles=96;
                main.gravityModifier=.65f;
                main.startRotation3D=true;
                var shape=ps.shape; shape.enabled=false;
                var emission=ps.emission; emission.enabled=false;
                var shrink=ps.sizeOverLifetime;shrink.enabled=true;
                shrink.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                var renderer=obj.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode=ParticleSystemRenderMode.Mesh;
                renderer.mesh=kind==1?iceCrystal:coreGem.GetComponent<MeshFilter>().sharedMesh;
                renderer.sharedMaterial=kind==3?danger:elements[kind];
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

        void AnimateCore()
        {
            int stage=match.CoreStage;
            if(coreStage!=stage)
            {
                coreStage=stage;
                Tint(coreGem,gemColors[stage]);
                if(halos.Count>0 && halos[0].quad)
                    halos[0].quad.GetComponent<Renderer>().sharedMaterial=RuneMaterial(stage==0?1:stage==1?4:stage==2?0:3,1);
                if(stage>0)
                {
                    coreAlarm=Time.time+3;
                    sound.Play(Cue.Alarm);
                    Shock(zero,5.5f,danger);
                    Sparks(coreGem.position,3,28,4);
                }
            }
            float t=Time.time*(2+stage*1.25f);
            coreGem.position=up*(6.35f+.16f*Mathf.Sin(t));
            if(Time.time>=nextSpark)
            {
                Sparks(coreGem.position-down*.12f,stage==0?1:stage==1?2:3,4,1.35f);
                nextSpark=Time.time+.35f;
            }
        }
    }
}

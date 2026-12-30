using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        void CrownBolt(Transform bolt,bool crossbow)
        {
            // The vanilla crossbow replaces the magic projectile's entire mesh.
            // Keep the shaft and fletching, build real facets around the arrowhead.
            var tail=bolt.GetComponent<TrailRenderer>();
            tail.sharedMaterial=RuneMaterial(1,0);
            tail.startWidth=crossbow?.18f:.29f;
            tail.time=.105f;
            void Prism(Vector3 pos,Quaternion rotation,Vector3 scale)
            {
                var obj=new GameObject("Hoarfrost",typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(bolt,false);
                obj.transform.SetLocalPositionAndRotation(pos,rotation);
                obj.transform.localScale=scale;
                obj.GetComponent<MeshFilter>().sharedMesh=iceCrystal;
                var r=obj.GetComponent<MeshRenderer>();
                r.sharedMaterial=elementSkin[1];
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if(crossbow) Prism(forward*.4f,Quaternion.identity,new Vector3(.43f,.43f,.49f));
            for(int j=0;j<4;j++)
            {
                var roll=Quaternion.AngleAxis(90*j+23,forward);
                Prism(roll*up*(crossbow?.12f:.37f)+forward*(crossbow?.24f:-.13f),
                    roll*Quaternion.Euler(24,0,0),new Vector3(.21f,.23f,.47f)*(crossbow?.71f:1.28f));
            }
        }

        ParticleSystem CrystalEmitter()
        {
            if(!particles[1]) Sparks(zero,1,0,0);
            return particles[1];
        }

        void IceWake(Bolt b,Vector3 tip)
        {
            if(ParticleDensity<=0) return;
            Vector3 from=b.body.position;
            float length=Distance(from,tip);
            if(length<.0001f) return;
            float spacing=.18f/ParticleDensity;
            var ps=CrystalEmitter();
            while(b.crystalDistance<length)
            {
                float phase=17*(b.traveled-length+b.crystalDistance);
                var dir=b.body.right*Mathf.Cos(phase)+b.body.up*Mathf.Sin(phase);
                var point=Lerp(from,tip,b.crystalDistance/length);
                ps.Emit(new ParticleSystem.EmitParams{
                    position=point+dir*.14f,velocity=dir*.91f-b.body.forward*.62f+up*.77f,
                    startLifetime=.24f,startSize3D=new Vector3(.085f,.085f,.23f),
                    rotation3D=Quaternion.LookRotation(b.body.forward+dir*.52f).eulerAngles
                },1);
                b.crystalDistance+=spacing;
            }
            b.crystalDistance-=length;
        }

        void IceBurst(Vector3 p)
        {
            var ps=CrystalEmitter();
            int n=activeQuality>0?8:4;
            for(int i=0;i<n;i++)
            {
                var ray=Quaternion.Euler(0,360f*i/n+13,0)*forward;
                var incline=ray*.42f+up;
                ps.Emit(new ParticleSystem.EmitParams{
                    position=p+ray*.48f+up*.21f,velocity=incline*(1.9f+.39f*(i%3)),
                    startLifetime=.55f,startSize3D=new Vector3(.27f,.32f,.92f),
                    rotation3D=Quaternion.LookRotation(incline).eulerAngles
                },1);
            }
        }
    }
}
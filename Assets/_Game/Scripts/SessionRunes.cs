using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        readonly Dictionary<int,Material> runes=new();
        readonly Color[] tints={new(1,.38f,.06f),new(.12f,.88f,1),new(.72f,.33f,1),
            new(1,.035f,.09f),new(1,.74f,.22f),new(.2f,1,.78f)};
        Mesh glyph;
        Shader fxShader;
        Transform playerMark;
        Transform charge;
        Renderer chargeRenderer;
        readonly List<(Transform quad,float size)> halos=new();
        Transform[] sigils;
        readonly Renderer[] portals=new Renderer[4];
        int shownWave=-1;

        void GateLights()
        {
            if(shownWave==match.wave) return;
            shownWave=match.wave;
            for(int i=0;i<4;i++)
            {
                if(!portals[i])
                {
                    var q=Symbol(transform,routes[i]*46.6f+up*2.35f,3.2f,4,5);
                    q.rotation=Quaternion.LookRotation(routes[i]);
                    portals[i]=q.GetComponent<Renderer>();
                }
                portals[i].enabled=(match.Plan.mask & (1<<i))!=0;
                portals[i].sharedMaterial=RuneMaterial(match.Plan.bossLane==i?3:4,5);
            }
        }
        Material RuneMaterial(int kind,int shape)
        {
            int id=shape*10+kind;
            if(runes.TryGetValue(id,out var mat)) return mat;
            mat=new Material(fxShader);
            mat.SetFloat("_Kind",shape);
            mat.SetColor("_Tint",tints[kind]);
            runes.Add(id,mat);
            return mat;
        }

        Transform Symbol(Transform parent,Vector3 position,float radius,int kind,int shape)
        {
            var obj=new GameObject("Astra Rune",typeof(MeshFilter),typeof(MeshRenderer));
            var tr=obj.transform;
            tr.SetParent(parent,false);
            tr.position=position;
            tr.localScale=one*radius;
            tr.rotation=Quaternion.Euler(90,0,0);
            obj.GetComponent<MeshFilter>().sharedMesh=glyph;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=RuneMaterial(kind,shape);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return tr;
        }

        void Glow(Transform source,float radius,int kind)
        {
            var q=Symbol(source,source.position,radius,kind,1);
            q.localScale=one*(radius/source.lossyScale.x);
            halos.Add((q,radius/source.lossyScale.x));
        }

        void SetupRunes()
        {
            fxShader=Resources.Load<Shader>("AstraGlow");
            glyph=new Mesh{name="Rune canvas"};
            glyph.vertices=new[]{left+down,right+down,right+up,left+up};
            glyph.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            glyph.triangles=new[]{0,1,2,2,3,0};
            glyph.RecalculateBounds();
            Pollen();
            if(menu)
            {
                sigils=new Transform[2];
                for(int i=0;i<2;i++)
                {
                    var p=champions[i].transform.position;
                    int tint=i==0?4:1;
                    sigils[i]=Symbol(transform,p+up*.82f+forward*.47f,1.22f,tint,4);
                    var light=Symbol(transform,p+up*.88f+forward*.5f,1.72f,tint,1);
                    light.rotation=Quaternion.identity;
                    Symbol(transform,p+up*.012f,1.09f,tint,4);
                }
            }
            else
            {
                InitElements();
                PrepareHealing();
                PrepareStrikes();
                SetupApproaches();
                playerMark=Symbol(transform,hero.position,.87f,5,4);
                if(choice==1)
                {
                    charge=Symbol(transform,hero.position,1.1f,1,4);
                    chargeRenderer=charge.GetComponent<Renderer>();
                    charge.gameObject.SetActive(false);
                }
                Glow(coreGem,3.8f,1);
                GateLights();
            }
        }

        void Pollen(Vector3 offset=default)
        {
            var root=new GameObject("Sunlit pollen");
            root.transform.SetParent(transform,false);
            bool snow=Terrain==Battlefield.Pass;
            root.transform.position=offset+up*(snow?8:.2f);
            var ps=root.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.maxParticles=menu?36:snow?1050:380;
            main.startLifetime=new ParticleSystem.MinMaxCurve(4,8);
            main.startSize=new ParticleSystem.MinMaxCurve(.045f,.135f);
            main.startSpeed=0;
            main.prewarm=true;
            var shape=ps.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=menu?new Vector3(12,1,8):new Vector3(76,1,76);
            var emission=ps.emission;
            emission.rateOverTime=(menu?5:snow?165:58)*ParticleDensity;
            weather.Add(ps);
            var drift=ps.velocityOverLifetime;
            drift.enabled=true;
            drift.x=snow?.62f:.23f;drift.y=snow?-1.35f:.34f;drift.z=.12f;
            if(!menu && Terrain!=Battlefield.Forest)
            {
                var noise=ps.noise;
                noise.enabled=true;
                noise.strength=snow?.48f:.28f;
                noise.frequency=snow?.18f:.34f;
                noise.scrollSpeed=.38f;
                noise.quality=ParticleSystemNoiseQuality.Low;
                if(!snow)
                {
                    root.name="Caldera ash";
                    main.startColor=new ParticleSystem.MinMaxGradient(new Color(.1f,.07f,.09f),new Color(1,.48f,.07f));
                    main.startSize=new ParticleSystem.MinMaxCurve(.079f,.19f);
                    drift.y=.78f;
                }
            }
            var size=ps.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,0),new Keyframe(.24f,1),new Keyframe(.72f,.76f),new Keyframe(1,0)));
            var renderer=root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=!menu && Terrain==Battlefield.Caldera?RuneMaterial(0,15):RuneMaterial(snow?1:4,1);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        void AnimateRunes()
        {
            if(menu)
            {
                for(int i=0;i<2;i++)
                    sigils[i].rotation=Quaternion.Euler(0,0,(i==0?1:-1)*Time.time*7);
                return;
            }
            GateLights();
            if(Terrain==Battlefield.Caldera && activeQuality>0) grove.PulseLava(Time.time);
            UpdateApproaches();
            UpdateStrikes();
            if(charge)
            {
                bool visible=hp.Alive && !match.Finished && (windingUp || Time.time<lastCut+.31f);
                charge.gameObject.SetActive(visible);
                if(visible)
                {
                    float t=Mathf.Clamp01((Time.time-lastCut)/.31f);
                    charge.position=hero.position+hero.forward*1.35f+up*1.18f;
                    charge.rotation=hero.rotation*Quaternion.Euler(0,0,t*125);
                    charge.localScale=one*(.14f+Mathf.Sin(t*Mathf.PI)*.72f);
                    chargeRenderer.sharedMaterial=RuneMaterial(ElementColor(),4);
                }
            }
            playerMark.position=hero.position+up*.20f;
            playerMark.gameObject.SetActive(hp.Alive && !match.Finished && (cameraRange>11 || planning));
            for(int i=halos.Count-1;i>=0;i--)
            {
                var h=halos[i];
                if(!h.quad){halos.RemoveAt(i);continue;}
                h.quad.rotation=view.transform.rotation;
                h.quad.localScale=one*h.size*(1+.07f*Mathf.Sin(Time.time*4+i));
            }
        }
        void DisposeRunes()
        {
            ReleaseElements();
            if(strikeInk) Destroy(strikeInk);
            if(approachMesh) Destroy(approachMesh);
            foreach(var skin in fieldSkins) if(skin) Destroy(skin);
            if(glyph) Destroy(glyph);
            foreach(var m in runes.Values) Destroy(m);
        }
    }
}

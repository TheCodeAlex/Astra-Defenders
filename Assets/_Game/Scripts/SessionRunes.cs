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
        readonly List<(Transform quad,float size)> halos=new();
        Transform[] sigils;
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
            if(menu)
            {
                RenderSettings.fogStartDistance=5;
                RenderSettings.fogEndDistance=31;
                RenderSettings.fogColor=new Color(.085f,.18f,.27f);
                view.backgroundColor=RenderSettings.fogColor;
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
                playerMark=Symbol(transform,hero.position,.87f,5,4);
                Glow(coreGem,3.8f,1);
            }
        }

        void AnimateRunes()
        {
            if(menu)
            {
                for(int i=0;i<2;i++)
                    sigils[i].rotation=Quaternion.Euler(0,0,(i==0?1:-1)*Time.time*7);
                return;
            }
            playerMark.position=hero.position+up*.20f;
            playerMark.gameObject.SetActive(hp.Alive && !match.Finished && (cameraRange>11 || selected!=null));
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
            if(glyph) Destroy(glyph);
            foreach(var m in runes.Values) Destroy(m);
        }
    }
}

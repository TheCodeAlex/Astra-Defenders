using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        sealed class FindArt
        {
            public Transform root,pivot;
            public MeshRenderer contour,ring,column,core;
            public MeshRenderer item;
            public LootAward award;
        }

        readonly Stack<FindArt> freeFinds=new();
        readonly Material[,] findLights=new Material[4,4];
        Mesh groundHalo,skyColumn;
        readonly Material[] resourcesSkin=new Material[2];

        void Surface(MeshRenderer r,string key)
        {
            int k=key=="CacheWood"?0:key=="CacheOre"?1:-1;
            if(k<0) return;
            if(!resourcesSkin[k])
            {
                var mat=resourcesSkin[k]=new Material(Resources.Load<Shader>("RawGoods"));
                mat.SetTexture("_BaseMap",r.sharedMaterial.GetTexture("_BaseMap"));
                mat.SetFloat("_Type",k);
            }
            r.sharedMaterial=resourcesSkin[k];
        }

        static Mesh LightBand(bool vertical)
        {
            const int n=32;
            var p=new Vector3[(n+1)*2];
            var uv=new Vector2[p.Length];
            var triangles=new int[n*6];
            for(int i=0;i<=n;i++)
            {
                var d=Quaternion.Euler(0,360f*i/n,0)*forward;
                int a=2*i;
                p[a]=d*(vertical?.23f:.26f);
                p[a+1]=vertical?up*13+d*.075f:d*.95f;
                uv[a]=new Vector2(i/(float)n,0);
                uv[a+1]=new Vector2(i/(float)n,1);
                if(i==n) break;
                int j=6*i;
                triangles[j]=a;triangles[j+1]=a+1;triangles[j+2]=a+2;
                triangles[j+3]=a+2;triangles[j+4]=a+1;triangles[j+5]=a+3;
            }
            var mesh=new Mesh{name=vertical?"Beacon":"Loot circle",vertices=p,uv=uv,triangles=triangles};
            mesh.RecalculateBounds();
            return mesh;
        }

        Material FindLight(int grade,int mode)
        {
            if(!findLights[grade,mode])
            {
                var mat=findLights[grade,mode]=new Material(Resources.Load<Shader>("FindLight"));
                mat.SetFloat("_Mode",mode);
                var hue=grade switch {
                    0=>new Color(.57f,.62f,.69f),
                    1=>new Color(.033f,1.42f,.14f),
                    2=>new Color(.68f,.052f,1.67f),
                    _=>new Color(1.95f,.8f,.035f)
                };
                mat.SetColor("_Tint",hue);
            }
            return findLights[grade,mode];
        }

        FindArt NewFind()
        {
            if(!groundHalo) groundHalo=LightBand(false);
            if(!skyColumn) skyColumn=LightBand(true);
            var art=new FindArt{root=new GameObject("Field reward").transform};
            art.pivot=new GameObject("Spin").transform;
            art.pivot.SetParent(art.root,false);
            MeshRenderer Layer(Transform parent,string label,Mesh mesh)
            {
                var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(parent,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=go.GetComponent<MeshRenderer>();
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
                return r;
            }
            art.ring=Layer(art.root,"Rarity",groundHalo);
            art.column=Layer(art.root,"Shaft",skyColumn);
            art.core=Layer(art.root,"Ray",skyColumn);
            art.core.transform.localScale=new Vector3(.21f,1,.21f);
            art.contour=Layer(art.pivot,"Silhouette",null);
            art.item=forge.Mount(art.pivot,"CacheWood",zero,Quaternion.identity);
            art.item.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return art;
        }

        void ShowFind(Purse pile,LootAward award)
        {
            var a=freeFinds.Count>0?freeFinds.Pop():NewFind();
            a.award=award;
            pile.finds.Add(a);
            a.root.SetParent(pile.item,false);
            a.root.gameObject.SetActive(true);
            int grade=award.Grade(book);
            a.ring.sharedMaterial=FindLight(grade,0);
            a.column.enabled=a.core.enabled=grade>=2;
            if(grade>=2)
            {
                a.column.sharedMaterial=FindLight(grade,1);
                a.core.sharedMaterial=FindLight(grade,2);
            }
            forge.DisplayAward(a.item,award);
            Surface(a.item,award.Key);
            var bounds=a.item.localBounds;
            float size=1.05f/Mathf.Max(.1f,Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z)));
            var q=award.IsGear && award.slot==0?Quaternion.Euler(5,0,31):Quaternion.identity;
            a.item.transform.localScale=one*size;
            a.item.transform.SetLocalPositionAndRotation(-(q*bounds.center)*size,q);
            a.contour.sharedMaterial=FindLight(grade,3);
            a.contour.GetComponent<MeshFilter>().sharedMesh=a.item.GetComponent<MeshFilter>().sharedMesh;
            a.contour.transform.localScale=one*(size*1.088f);
            a.contour.transform.SetLocalPositionAndRotation(a.item.transform.localPosition*1.088f,q);
        }

        void HideFinds(Purse pile,List<LootAward> awards)
        {
            for(int i=pile.finds.Count-1;i>=0;i--)
            {
                var a=pile.finds[i];
                if(!awards.Contains(a.award)) continue;
                a.root.gameObject.SetActive(false);
                a.award=null;
                a.root.SetParent(transform,false);
                freeFinds.Push(a);
                pile.finds.RemoveAt(i);
            }
        }

        void SpinFinds(Purse pile,float time,float phase)
        {
            int count=pile.finds.Count;
            for(int j=0;j<count;j++)
            {
                var a=pile.finds[j];
                var offset=count==1?(pile.coins>0 || pile.wisps>0?view.transform.right*.78f:zero):
                    Quaternion.Euler(0,j*360f/count,0)*forward*Mathf.Max(.9f,.22f*count);
                a.root.localPosition=offset+down*.45f;
                a.pivot.localPosition=up*(.83f+.1f*Mathf.Sin(phase+j));
                a.pivot.localRotation=Quaternion.Euler(12,180+time*43+j*53,0);
            }
        }

        void ReleaseFinds()
        {
            foreach(var m in findLights) if(m) Destroy(m);
            foreach(var m in resourcesSkin) if(m) Destroy(m);
            if(groundHalo) Destroy(groundHalo);
            if(skyColumn) Destroy(skyColumn);
        }
    }
}
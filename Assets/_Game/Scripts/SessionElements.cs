using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        readonly Material[] elementSkin=new Material[4];
        Mesh roundCore,iceCrystal;

        void InitElements()
        {
            var shader=Resources.Load<Shader>("Element");
            for(int i=0;i<4;i++)
            {
                elementSkin[i]=new Material(shader);
                elementSkin[i].SetFloat("_School",i);
            }
            roundCore=coin.GetComponent<MeshFilter>().sharedMesh;
            iceCrystal=new Mesh{name="Split frost prism"};
            var points=new Vector3[36];
            var indices=new int[points.Length];
            for(int i=0;i<6;i++)
            {
                int n=i*6;
                var a=Quaternion.Euler(0,0,i*60)*right*.49f;
                var b=Quaternion.Euler(0,0,i*60+60)*right*.49f;
                points[n]=a;points[n+1]=b;points[n+2]=forward*.97f;
                points[n+3]=b;points[n+4]=a;points[n+5]=back*.8f;
            }
            for(int i=0;i<indices.Length;i++) indices[i]=i;
            iceCrystal.vertices=points;
            iceCrystal.triangles=indices;
            iceCrystal.RecalculateNormals();
            iceCrystal.RecalculateBounds();
        }

        void ShapeElement(Transform orb,int kind)
        {
            orb.GetComponent<MeshFilter>().sharedMesh=kind==1?iceCrystal:roundCore;
            orb.GetComponent<Renderer>().sharedMaterial=elementSkin[kind];
            var veil=orb.Find("Plume");
            if(!veil)
            {
                veil=Symbol(orb,orb.position,3,kind,6+kind);
                veil.name="Plume";
                veil.localRotation=Quaternion.identity;
            }
            veil.GetComponent<Renderer>().sharedMaterial=RuneMaterial(kind,6+kind);
        }

        void ReleaseElements()
        {
            if(wardSkin) Destroy(wardSkin);
            foreach(var m in elementSkin) if(m) Destroy(m);
            if(iceCrystal) Destroy(iceCrystal);
        }
    }
}

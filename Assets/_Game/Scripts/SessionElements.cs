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
            // Offset the two hexagons to split the middle band into cut facets.
            var points=new Vector3[72];
            var indices=new int[points.Length];
            Vector3 Crown(int i)=>Quaternion.Euler(0,0,i*60)*right*.46f+forward*.22f;
            Vector3 Base(int i)=>Quaternion.Euler(0,0,i*60+30)*right*.38f+back*.31f;
            for(int i=0;i<6;i++)
            {
                int n=i*12;
                var a=Crown(i);var b=Crown(i+1);
                var c=Base(i);var d=Base(i+1);
                points[n]=a;points[n+1]=b;points[n+2]=forward*1.04f;
                points[n+3]=b;points[n+4]=a;points[n+5]=c;
                points[n+6]=b;points[n+7]=c;points[n+8]=d;
                points[n+9]=d;points[n+10]=c;points[n+11]=back*.8f;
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

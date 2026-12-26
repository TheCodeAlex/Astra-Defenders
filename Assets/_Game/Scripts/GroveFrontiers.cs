using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    sealed partial class Grove
    {
        public readonly System.Collections.Generic.List<(Vector3 center,float radius,float height)> scenery=new();

        void TintLandscape(string[] colors)
        {
            bool ice=map==Battlefield.Pass;
            string[] stone=ice?
                new[]{"273959","39577D","6087AC","7497BF","A8CAE6"}:
                new[]{"27243C","383049","58405A","6A4D5C","896060"};
            string[] road=ice?
                new[]{"93B6D7","85ADD2","96BFDE","A5C9E9"}:
                new[]{"95554B","9B6255","814748","A65648"};
            stone.CopyTo(colors,13);road.CopyTo(colors,24);
            colors[22]=ice?"304BC1":"A51B28";
            colors[28]=ice?"F3FDFF":"FFBB43";
            for(int i=2;i<=4;i++) colors[i]=ice?"DBF4FF":"543448";
        }

        void Frontier(Session session)
        {
            bool ice=map==Battlefield.Pass;
            var seal=Resources.Load<GameObject>(ice?"RimeSeal":"EmberSeal");
            foreach(int s in new[]{-1,1})
            {
                var crest=Instantiate(seal,transform);
                crest.transform.SetPositionAndRotation(basis*new Vector3(s*4,s<0?4.94f:3.5f,43.56f),basis);
                var mesh=crest.GetComponentInChildren<MeshRenderer>();
                mesh.sharedMaterial=session.elements[ice?1:0];
                crest.transform.localScale*=1.83f/mesh.bounds.size.y;
            }
            for(int j=0;j<5;j++)
            {
                var p=Warp(new Vector3(0,.055f,8+j*7));
                Block(p,.68f,.018f,.68f,13,45);
                Block(p+up*.02f,.39f,.015f,.39f,ice?21:32,45);
            }
            // Silhouettes stay out of the four tower corridors.
            for(int j=0;j<14;j++)
            {
                var p=new Vector3(15+9*(j%4)+Range(-1,1),0,15+8*(j/4)+Range(-1,1));
                float h=j%4==0?1.7f:Range(2,6);
                if(h>1.8f) scenery.Add((basis*p,2.65f,h+.15f));
                Round(p,2.65f,2.26f,.19f,ice?28:13,10);
                if(!ice) Round(p+up*.19f,2.1f,1.97f,.04f,31,10);
                for(int n=0;n<7;n++)
                {
                    var q=p+Rad(n*51)*(ice?Range(.12f,1.67f):2);
                    float height=h*Range(.24f,1);
                    float r=Range(.4f,.82f);
                    if(ice)
                    {
                        Round(q,r,r*.75f,height*.69f,n%2==0?21:17,5,n*7);
                        Round(q+up*height*.69f,r*.75f,0,height*.31f,28,5,n*7);
                    }
                    else
                    {
                        Round(q,r,r,height*.75f,13,6);
                        Round(q+up*height*.75f,r,r,.09f,32,6);
                        Round(q+up*(height*.75f+.09f),r,r*.83f,height*.25f,14,6);
                    }
                }
            }
            for(int i=0;i<230;i++)
            {
                float z=Range(7,44);
                var p=Warp(new Vector3(Range(4,21),0,z));
                if(p.x<4 || Mathf.Abs(p.z+ArenaLayout.Bend(map,p.x))<4) continue;
                if(Mathf.Min(Distance(p,ArenaLayout.Pad(map,forward,0)),Distance(p,ArenaLayout.Pad(map,forward,2)))<2.4f) continue;
                float r=Range(.08f,.52f);
                Round(p,r,r*.38f,r*Range(.36f,.83f),ice?28:Pick(13,3),5,i*17);
            }
        }
    }
}

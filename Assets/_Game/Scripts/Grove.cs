using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Vector3;

namespace Astra
{
    // One point-sampled palette, flat face normals and a small set of static meshes.
    // These are decoration only. The original colliders and NavMesh stay in place.
    sealed partial class Grove : MonoBehaviour
    {
        readonly System.Random rng=new(163);
        readonly List<Vector3> v=new();
        readonly List<Vector2> uv=new();
        readonly List<int> idx=new();
        readonly List<Mesh> owned=new();
        Texture2D palette;
        Material paint,canopy;
        void MarkLeaves(int start)
        {
            for(int i=start;i<v.Count;i++)
                uv[i]=new Vector2(uv[i].x,-Mathf.Clamp01(v[i].y*.102f));
        }
        Quaternion basis=Quaternion.identity;
        Battlefield map;
        bool paving;
        Vector3 Warp(Vector3 p)=>p+right*ArenaLayout.Bend(map,p.z);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        int Pick(int first,int count)=>first+rng.Next(count);
        static Vector3 Rad(float degrees)=>Quaternion.Euler(0,degrees,0)*forward;

        void Face(Vector3 a,Vector3 b,Vector3 c,int k)
        {
            if(paving){a=Warp(a);b=Warp(b);c=Warp(c);}
            int n=v.Count;
            v.Add(basis*a); v.Add(basis*b); v.Add(basis*c);
            Vector2 point=new((k+.5f)/64f,.5f);
            uv.Add(point); uv.Add(point); uv.Add(point);
            idx.Add(n);idx.Add(n+1);idx.Add(n+2);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int k)
        {
            Face(a,b,c,k); Face(a,c,d,k);
        }

        // A tapered polygon, bottom centre at p. The last ring can also be a point.
        void Round(Vector3 p,float r,float top,float h,int k,int sides=7,float spin=0)
        {
            for(int i=0;i<sides;i++)
            {
                var a=Rad(spin+360f*i/sides);
                var b=Rad(spin+360f*(i+1)/sides);
                var q=p+up*h;
                Face(p+a*r,p+b*r,q+b*top,k);
                if(top==0) continue;
                Face(p+a*r,q+b*top,q+a*top,k);
                Face(q,q+a*top,q+b*top,k);
            }
        }

        void Block(Vector3 p,float w,float h,float depth,int color,float spin=0)
        {
            float x=w*.5f,z=depth*.5f;
            float cut=Mathf.Min(x,z)*.23f;
            var turn=Quaternion.Euler(0,spin,0);
            Vector3 Corner(int i)
            {
                float dx=i<4?1:-1,dz=(i==0||i>5||i==1)?1:-1;
                return turn*new Vector3(dx*(x-((i+1)%4<2?cut:0)),0,dz*(z-((i+1)%4>=2?cut:0)));
            }
            var q=p+up*h;
            for(int i=0;i<8;i++)
            {
                Vector3 a=Corner(i),b=Corner((i+1)%8);
                Quad(p+a,p+b,q+b*.97f,q+a*.97f,color);
                Face(q,q+a*.97f,q+b*.97f,color);
            }
        }

        Mesh crystal;
        void CutCrystal(Transform gem)
        {
            basis=Quaternion.identity;
            for(int j=0;j<6;j++)
            {
                var a=Rad(j*60)*.59f;
                var b=Rad((j+1)*60)*.59f;
                Face(a+down*.17f,b+down*.17f,up*.86f,21);
                Face(b+down*.17f,a+down*.17f,down*.85f,21);
            }
            // ParticleSystemRenderer also uses this small mesh to draw flying shards.
            crystal=Bake("Star crystal",keepReadable:true);
            gem.GetComponent<MeshFilter>().sharedMesh=crystal;
            gem.localScale=new(1.95f,1.88f,1.95f);
            gem.rotation=Quaternion.identity;
        }

        Mesh Bake(string title,bool keepReadable=false)
        {
            var mesh=new Mesh{name=title,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(!keepReadable);
            owned.Add(mesh);
            v.Clear(); uv.Clear(); idx.Clear();
            return mesh;
        }

        MeshRenderer Batch(string title,Material surface=null)
        {
            var mesh=Bake(title);
            var obj=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(transform,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=surface?surface:paint;
            if(surface && (surface==wind || surface==canopy))
            {
                if(surface==wind) renderer.shadowCastingMode=ShadowCastingMode.Off;
                var bounds=mesh.bounds;
                bounds.Expand(new Vector3(.42f,.04f,.25f));
                renderer.localBounds=bounds;
            }
            return renderer;
        }

        public void Braziers(Vector3 centre,Vector3 offset)
        {
            basis=Quaternion.identity;
            for(int side=-1;side<=1;side+=2)
            {
                var p=centre+new Vector3(offset.x*side,0,offset.z);
                Round(p,.63f,.55f,.15f,14,8);
                Round(p+up*.15f,.51f,.42f,.13f,16,8);
                Round(p+up*.28f,.38f,.26f,.45f,13,8);
                Round(p+up*.32f,.39f,.39f,.06f,19,8);
                Round(p+up*.68f,.32f,.32f,.09f,20,8);
                Round(p+up*.77f,.31f,.55f,.31f,13,12);
                Round(p+up*1.04f,.57f,.57f,.08f,19,12);
                Round(p+up*1.12f,.47f,.4f,.06f,30,12);
                for(int i=0;i<8;i++)
                {
                    var d=Rad(i*45);
                    Round(p+d*.51f+up*1.07f,.066f,0,.26f,20,4);
                    Round(p+d*.31f+up*1.16f,.12f,.065f,.12f, i%2==0?31:12,5);
                }
            }
            Batch("Village braziers");
        }

        void OnDestroy()
        {
            foreach(var m in owned) Destroy(m);
            if(ground) Destroy(ground);
            if(wind) Destroy(wind);
            if(outcrop) Destroy(outcrop);
            if(haze) Destroy(haze);
            if(paint) Destroy(paint);
            if(canopy) Destroy(canopy);
            if(palette) Destroy(palette);
        }

        void Fir(Vector3 p,float h)
        {
            if(map==Battlefield.Caldera)
            {
                float radius=h*.135f;
                Round(p,radius,radius*.76f,h*.65f,13,6);
                Round(p+up*h*.65f,radius*.76f,radius*.74f,h*.018f,31,6);
                Round(p+up*h*.668f,radius*.74f,radius*.49f,h*.23f,14,6);
                return;
            }
            Round(p,h*.06f,h*.025f,h*.64f,12,5);
            int firstLeaf=v.Count;
            int k=Pick(5,3);
            float turn=Range(0,60);
            for(int j=0;j<4;j++)
            {
                float r=h*(.26f-.038f*j);
                Round(p+up*h*(.17f+j*.166f),r,0,h*.40f,k+j,8,turn+j*24);
                if(map==Battlefield.Pass)
                    Round(p+up*h*(.245f+j*.166f),r*.87f,0,h*.34f,28,8,turn+j*24);
            }
            MarkLeaves(firstLeaf);
        }

        void Gate()
        {
            foreach(int sign in new[]{-1,1})
            {
                Vector3 p=new(sign*4,0,45);
                Block(p,2.4f,.55f,2.5f,14);
                for(int j=0;j<(sign<0?8:6);j++)
                    Block(p+up*(.55f+j*.72f),2.02f,.71f,2.04f,Pick(15,3),Range(-3,3));
                float h=sign<0?6.31f:4.87f;
                Block(p+up*h,2.4f,.33f,2.4f,14);
                Block(p+up*(h+.33f),2.12f,.18f,2.12f,19);
                Block(p+up*(h+.51f),1.88f,.5f,1.88f,16);
                for(int j=0;j<3;j++)
                    Block(p+up*(h+.99f+j*.54f)+left*sign*j*.37f,1.25f-j*.19f,.53f,1.68f,Pick(15,3),sign*4);
                // Split crimson standards set into the gate pillars.
                var flag=p+back*1.08f+up*(h-.2f);
                Block(flag,1.52f,.105f,.15f,19);
                var hem=flag-up*2.15f;
                Quad(flag+left*.54f,flag+right*.54f,hem+right*.54f,hem+left*.54f,22);
                Face(hem+left*.54f,hem+right*.54f,hem+down*.62f,22);
                var med=flag-up*1.12f+back*.03f;
                Quad(med+left*.34f,med+up*.58f,med+right*.34f,med+down*.58f,20);
                for(int j=0;j<8;j++)
                {
                    var q=p+right*sign*(1.9f+j*1.72f)+forward*Range(.4f,1.1f);
                    int high=Mathf.Max(1,6-j+rng.Next(-1,2));
                    for(int i=0;i<high;i++) Block(q+up*i*.67f,1.78f,.66f,1.45f,Pick(14,4),Range(-5,5));
                    Block(q+up*high*.67f,1.75f,.15f,1.48f,Pick(2,3));
                }
            }
        }

        void Lane()
        {
            paving=map!=Battlefield.Forest;
            // Staggered paving blocks and worn stone curbs.
            for(int j=0;j<46;j++)
            {
                float z=4.5f+j;
                for(int i=0;i<5;i++)
                {
                    float x=-2.7f+i*1.35f+(j%2)*.675f;
                    if(x>2.72f) continue;
                    float width=1.30f;
                    if(Mathf.Abs(x)>2.6f){x*=.875f;width=.635f;}
                    Block(new(x,.005f,z),width,Range(.022f,.04f),.95f,Pick(24,4),Range(-1,1));
                }
                foreach(int sign in new[]{-1,1})
                {
                    if(rng.Next(9)==0) continue;
                    Block(new(sign*2.88f,0,z),.34f,Range(.055f,.14f),.96f,Pick(15,3),Range(-5,5));
                }
            }
            paving=false;
            for(int n=0;n<3;n++)
            {
                var p=ArenaLayout.Pad(map,forward,n);
                Round(p,1.98f,1.89f,.14f,14,12);
                Round(p+up*.14f,1.79f,1.75f,.05f,19,12);
                Round(p+up*.19f,1.68f,1.64f,.04f,15,12);
                Round(p+up*.23f,1.15f,1.12f,.01f,13,12);
                for(int i=0;i<12;i++)
                {
                    int angle=i*30;
                    Block(p+Rad(angle)*1.47f+up*.23f,.23f,.025f,.23f,i%3==0?21:20,angle+45);
                    if(i%3==0) Block(p+Rad(angle)*.64f+up*.24f,.15f,.02f,.62f,20,angle);
                }
                Block(p+up*.24f,.54f,.03f,.54f,21,45);
            }
        }

        Material wind;
        readonly List<(Vector3 root,Vector3 width,Vector3 tip,int color,int flower)> stems=new();

        void Meadow()
        {
            // Low ground cover keeps sightlines open across the centre.
            int clusters=QualitySettings.GetQualityLevel() switch {0=>105,1=>180,2=>270,_=>360};
            for(int i=0;i<clusters;i++)
            {
                var p=new Vector3(Range(3.35f,49),.012f,Range(3.35f,49));
                if(Mathf.Abs(p.x-5)<2.1f && (Mathf.Abs(p.z-10)<2.1f||Mathf.Abs(p.z-34)<2.1f) ||
                   Mathf.Abs(p.z-5)<2.1f && Mathf.Abs(p.x-22)<2.1f) continue;
                float size=Range(.38f,1.1f);
                if(i%4==0) Round(p+down*Range(.001f,.01f),size,0,.006f,Pick(0,2),7,i*17);
                for(int j=0;j<7;j++)
                {
                    Vector3 a=p+Rad(j*137)*Range(0,size);
                    Vector3 x=Rad(Range(0,360))*.075f;
                    var tip=a+up*Range(.13f,.48f)*size+Cross(up,x)*1.6f;
                    int col=Pick(2,3);
                    stems.Add((a,x,tip,col,i%5==1 && j<4?(p.x%3>1?20:28):0));
                }
                if(i%10==0)
                {
                    var q=p;
                    for(int j=0;j<3;j++)
                    {
                        float r=Range(.25f,.72f);
                        Round(q,r,r*.62f,r*.76f,Pick(13,4),6,i*52);
                        q+=Rad(i*51)*r;
                    }
                }
            }
        }

        // Separate batches keep the wind off stones, road edges and tower pads.
        // UV.y is height above the root. Every petal moves with the stem tip.
        void WindField(int sector)
        {
            if(!wind)
            {
                wind=new Material(Resources.Load<Shader>("Meadow"));
                wind.SetTexture("_BaseMap",palette);
            }
            foreach(var (a,x,tip,color,flower) in stems)
            {
                if(InPond(basis*a)) continue;
                int start=v.Count;
                Vector3 mid=Lerp(a,tip,.6f)+Cross(up,x)*.24f;
                var w=x*.55f;
                Quad(a-x,a+x,mid+w,mid-w,color);
                Face(mid-w,mid+w,tip,color);
                for(int n=start;n<v.Count;n++)
                    uv[n]=new Vector2(uv[n].x,Mathf.Max(0,v[n].y-a.y));
                if(flower==0) continue;
                start=v.Count;
                Round(tip-up*.046f,.028f,.105f,.068f,flower,5);
                Round(tip+up*.022f,.048f,.028f,.032f,32,5);
                for(int n=start;n<v.Count;n++) uv[n]=new Vector2(uv[n].x,tip.y-a.y);
            }
            stems.Clear();
            Batch("Wind meadow "+sector,wind);
        }

        void Keep()
        {
            Round(zero,5.75f,5.74f,.065f,14,32);
            Round(up*.065f,5.55f,5.54f,.018f,19,32);
            Round(up*.083f,5.45f,5.44f,.012f,15,32);
            Round(up*.095f,4.14f,4.13f,.014f,13,32);
            for(int j=0;j<24;j++)
            {
                float angle=j*15;
                Block(Rad(angle)*4.83f+up*.095f,1.17f,.022f,1.1f,Pick(15,3),angle);
                Block(Rad(angle)*3.78f+up*.11f,.19f,.01f,.19f,21,angle+45);
            }
            Batch("Keep base");
            Round(zero,2.52f,2.28f,.61f,13,12);
            Round(up*.61f,2.28f,2.26f,.13f,19,12);
            Round(up*.74f,1.99f,1.89f,3.06f,14,12);
            Round(up*3.8f,1.92f,2.36f,.42f,16,12);
            Round(up*4.22f,2.36f,2.32f,.15f,19,12);
            for(int i=0;i<12;i++)
            {
                float angle=30*i;
                var a=Rad(angle);
                Block(a*1.94f+up*.72f,.72f,3.1f,.42f,Pick(15,3),angle);
                Block(a*2.16f+up*1.74f,.32f,1.28f,.06f,21,angle);
                Block(a*2.02f+up*4.37f,.8f,.58f,.65f,15,angle);
                Block(a*2.02f+up*4.95f,.91f,.1f,.76f,19,angle);
            }
        }

        public void Create(Session session)
        {
            map=session.Terrain;
            string[] colors={
                "427856","589453","6C9D46","799F43","A8BC54",  // meadow
                "123C3E","174841","1B5B4C","237052","388354","559657","85AC60",
                "674639","334458","45546B","65748A","79889B","96A0A9","CCBA94",
                "C7893E","FFCE60","5EE6EE","BA364E","875D60",
                "B9A087","C3AC8F","C4A486","AF9783","FAF1D2","7AA5A5",
                "A34C32","E67D32","FBB942","FFDF77",
                "89364C","BA3C49","DE5B48","FF9970",
                "266452","398454","75A43E","ACCD54",
                "19536A","267D76","33A18B","79D8AE"
            };
            if(map!=Battlefield.Forest) TintLandscape(colors);
            palette=new Texture2D(64,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<colors.Length;i++)
            {
                ColorUtility.TryParseHtmlString("#"+colors[i],out Color c);
                palette.SetPixel(i,0,c);
            }
            palette.Apply(false,true);
            paint=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            paint.SetTexture("_BaseMap",palette);
            paint.SetFloat("_Smoothness",.02f);
            canopy=new Material(Resources.Load<Shader>("Canopy"));
            canopy.SetTexture("_BaseMap",palette);
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                switch(root.name)
                {
                    case "Forest": case "Grove": root.SetActive(false); break;
                    case "Gate": case "Cap": case "Beacon": case "Rune": case "Socket":
                    case "Keep": case "Crown": case "Bastion": case "Road":
                        root.GetComponent<Renderer>().enabled=false; break;
                    case "Clearing":
                        ground=new Material(Resources.Load<Shader>("Glade"));
                        ground.SetFloat("_Biome",(int)map);
                        root.GetComponent<Renderer>().sharedMaterial=ground;
                        break;
                }
            }
            if(session.menu)
            {
                for(int i=-5;i<=5;i++)
                {
                    var p=new Vector3(i*1.95f,0,6.8f);
                    Block(p,1.93f,.81f,1.3f,14);
                    Block(p+up*.81f,1.93f,.13f,1.39f,19);
                    Block(p+up*.94f,.99f,.5f,1.2f,15);
                }
                Round(zero,4.12f,4.12f,.012f,19,32);
                Round(up*.012f,4.03f,4.03f,.012f,14,32);
                Batch("Terrace");
            }
            if(!session.menu)
            {
                foreach(var pad in session.pads) pad.GetComponent<Renderer>().enabled=false;
                CutCrystal(session.coreGem);
                Keep();
                Batch("Core masonry");
                for(int i=0;i<4;i++){basis=Quaternion.Euler(0,90*i,0); Lane();}
                Batch("Kingsway");
                for(int i=0;i<4;i++)
                {
                    basis=Quaternion.Euler(0,90*i,0);
                    Gate();
                    if(map==Battlefield.Forest){Meadow();Orchard(i);}
                    else Frontier(session,i);
                    Batch("Wildflowers and ruins "+i,map==Battlefield.Forest?canopy:null);
                    if(map==Battlefield.Forest) WindField(i);
                }
            }
            for(int i=0;i<4;i++)
            {
                basis=Quaternion.Euler(0,90*i,0);
                float edge=session.menu?10:50;
                for(int j=0;j<(session.menu?23:85);j++)
                {
                    float x=Range(-edge-4,edge+4);
                    float z=edge+Range(1,13);
                    float height=Range(6,15)+(z-edge)*.52f;
                    Fir(new Vector3(x,-.35f,z),height);
                }
                if(!session.menu)
                {
                    for(int j=0;j<18;j++)
                    {
                        var p=new Vector3(Range(-50,50),-5,Range(60,77));
                        Round(p,Range(8,19),Range(1,4),Range(20,40),Pick(13,4),7,j*36);
                    }
                }
                Batch("Timberline "+i,map==Battlefield.Caldera?null:canopy);
            }
        }
        Material ground;
    }
}

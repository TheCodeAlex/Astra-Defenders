using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        readonly Renderer[] approach=new Renderer[4];
        readonly Material[] fieldSkins=new Material[5];
        Mesh approachMesh;
        readonly int[] incoming=new int[4], onRoad=new int[4];
        readonly int[,] remainingByBreed=new int[4,6];
        static readonly string[] breedLabels={"Споры","Бегуны","Бронированные","Стрелки","Элита","Босс"};

        // The same mesh, rotated at each gate. Its spine uses the exact road function used by enemies.
        void SetupApproaches()
        {
            var shader=Resources.Load<Shader>("FieldMarks");
            for(int i=0;i<fieldSkins.Length;i++)
            {
                fieldSkins[i]=new Material(shader);
                fieldSkins[i].SetFloat("_Kind",i);
            }
            const int strips=80;
            var vertices=new Vector3[(strips+1)*2];
            var uv=new Vector2[vertices.Length];
            var faces=new int[strips*6];
            for(int i=0;i<=strips;i++)
            {
                float z=5+i*.5f;
                int v=2*i;
                var center=ArenaLayout.Road(map,forward,z)+up*.19f;
                vertices[v]=center-right*1.52f;
                vertices[v+1]=center+right*1.52f;
                uv[v]=new Vector2(0,z);
                uv[v+1]=new Vector2(1,z);
                if(i==strips) break;
                int index=i*6;
                faces[index]=v;faces[index+1]=v+2;faces[index+2]=v+1;
                faces[index+3]=v+1;faces[index+4]=v+2;faces[index+5]=v+3;
            }
            approachMesh=new Mesh{name="Gate approach",vertices=vertices,uv=uv,triangles=faces};
            approachMesh.RecalculateBounds();
            for(int i=0;i<4;i++)
            {
                var obj=new GameObject("Approach "+i,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(transform,false);
                obj.transform.SetPositionAndRotation(zero,Quaternion.LookRotation(routes[i]));
                obj.GetComponent<MeshFilter>().sharedMesh=approachMesh;
                var r=approach[i]=obj.GetComponent<MeshRenderer>();
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
                r.enabled=false;
            }
        }

        void UpdateApproaches()
        {
            bool waiting=match.phase==Phase.Waiting;
            bool show=waiting || (planning && !match.Finished);
            if(show)
            {
                System.Array.Clear(incoming,0,4);
                System.Array.Clear(onRoad,0,4);
                System.Array.Clear(remainingByBreed,0,remainingByBreed.Length);
                var plan=match.Plan;
                int first=waiting?0:plan.queue.Length-match.pending;
                for(int index=first;index<plan.queue.Length;index++)
                {
                    int lane=plan.Lane(index);
                    incoming[lane]++;
                    remainingByBreed[lane,(int)plan.queue[index]]++;
                }
                foreach(var f in foes)
                {
                    if(!f.hp.Alive) continue;
                    onRoad[f.lane]++;
                    remainingByBreed[f.lane,(int)f.breed]++;
                }
            }
            for(int i=0;i<4;i++)
            {
                bool active=show && incoming[i]+onRoad[i]>0;
                if(approach[i].enabled!=active) approach[i].enabled=active;
                if(!active) continue;
                var skin=fieldSkins[remainingByBreed[i,(int)Breed.Boss]>0?1:0];
                if(approach[i].sharedMaterial!=skin) approach[i].sharedMaterial=skin;
            }
        }

        static Vector2 GatePin(int lane)
            =>lane switch {0=>new(MapX,36),1=>new(1189,MapY),2=>new(MapX,684),_=>new(480,MapY)};

        int DrawGates()
        {
            int hover=probeGate;
            for(int i=0;i<4;i++)
            {
                var p=GatePin(i);
                int number=incoming[i]+onRoad[i];
                bool boss=remainingByBreed[i,(int)Breed.Boss]>0;
                Color c=boss?Coral:number>0?Gold:Muted;
                var rect=new Rect(p.x-64,p.y-18,128,36);
                if(number>0 && rect.Contains(Event.current.mousePosition)) hover=i;
                Frame(rect.x,rect.y,128,36,number>0?c:Ocean);
                if(number==0)
                {
                    Text(p.x-64,p.y-13,128,directions[i],14,Muted,true);
                    continue;
                }
                Text(rect.x,p.y-14,84,directions[i],15,Paper,true);
                Panel(p.x+19,p.y-13,39,26,c);
                Text(p.x+19,p.y-14,39,number.ToString(),15,Ink,true);
                if(boss)
                {
                    float y=i==0?p.y+20:p.y-42;
                    Panel(p.x-35,y,70,21,Ink);
                    Text(p.x-35,y-2,70,"БОСС",13,Coral,true);
                }
            }
            return hover;
        }

        void GateDetails(int lane)
        {
            int rowCount=0;
            for(int k=0;k<6;k++) if(remainingByBreed[lane,k]>0) rowCount++;
            int h=103+25*rowCount;
            // Keep the twelve build buttons free, even on the curved maps.
            float x=lane<2?1008:438;
            float y=lane<2?46:670-h;
            Frame(x,y,232,h,Gold);
            Text(x,y+3,232,directions[lane],16,Gold,true);
            Text(x,y+30,232,$"На поле  {onRoad[lane]}     В пути  {incoming[lane]}",13,Paper,true);
            Panel(x+14,y+57,204,1,Brass);
            GateTip(lane,x,y+h-37);
            y+=60;
            for(int k=0;k<6;k++)
            {
                int n=remainingByBreed[lane,k];
                if(n==0) continue;
                var c=k==(int)Breed.Boss?Coral:Muted;
                Text(x+16,y,164,breedLabels[k],14,c);
                Text(x+176,y,45,n.ToString(),14,Paper,true);
                y+=25;
            }
        }

        void Disk(Vector2 point,float radius,Color tint)
        {
            GUI.DrawTexture(new Rect(point.x-radius,point.y-radius,2*radius,2*radius),
                Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tint,0,radius);
        }

        void PlotPin(Plot p,Vector2 v,bool hover)
        {
            bool built=p.level>0;
            if(built) MarkPurchase(p,v);
            bool focus=p==selected || hover;
            var hue=built?school[p.kind]:Muted;
            float radius=built?21:17;
            if(focus) Disk(v,radius+4,Gold);
            Disk(v,radius+2,Ink);
            Disk(v,radius,hue);
            Disk(v,radius-1.6f,focus?Ocean:Ink);
            if(!built)
            {
                Panel(v.x-7,v.y-1.5f,14,3,focus?Gold:Paper);
                Panel(v.x-1.5f,v.y-7,3,14,focus?Gold:Paper);
                return;
            }
            Emblem(11+p.kind,v.x-1,v.y-1,26);
            Vector2 rank=v+new Vector2(16,12);
            Disk(rank,12,Ink);
            Disk(rank,10,p.level==5?Gold:Paper);
            Text(rank.x-11,rank.y-13,22,p.level.ToString(),14,Ink,true);
        }
    }
}

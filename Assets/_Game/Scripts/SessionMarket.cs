using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        const int Places=16; // Reservation keys use a distinct range per schedule.
        static readonly string[] FolkNames={"Томас","Марта","Роланд","Лея","Олаф","Сабина","Майя","Финн","Руна","Оскар","Нора","Лев"};
        static readonly string[] Jobs={"Фермер","Пекарь","Стражник","Садовница","Лесоруб","Торговка","Травница","Курьер","Цветочница","Плотник","Булочница","Сборщик"};
        static readonly string[] Doing={"Ожидает","В пути","Работает","Отдыхает","Дома","Обедает","Беседует"};
        static readonly Vector2[] Houses={new(-13.3f,6.6f),new(-.9f,10.3f),new(-15.45f,-3.3f),
            new(15.45f,-3.3f),new(13.3f,6.6f),new(.9f,10.3f),new(-8,16),new(8,16),new(15,16),new(-15,16),new(-16,-17),new(16,-17)};
        static readonly Vector2[] JobsAt={new(-15.5f,-.5f),new(1.3f,8.35f),new(-2,-10.65f),
            new(15.5f,.5f),new(6.7f,-9.6f),new(-5.3f,-5.4f),new(-19,-11),new(19,1),new(19,-11),new(-19,1),new(9,12),new(-9,12)};
        static readonly Vector2[] Rounds={new(-8,1.3f),new(-2,6.7f),new(5.5f,5.5f),
            new(7.8f,-2.5f),new(7.7f,-.7f),new(4.3f,-5),new(-14,-14),new(13,7),new(13,-14),new(-15,5),new(17,11),new(-17,11)};
        static readonly Vector2[] Tables={new(-2.2f,9.3f),new(2.2f,9.3f),new(-1,7.2f),new(1,7.2f),
            new(-4.65f,6.7f),new(4.65f,6.7f),new(-3,15),new(3,15),new(-11,-9),new(11,-9),new(12,10),new(-12,10)};
        static readonly Vector2[] Benches={new(-6,-8.6f),new(6,-8.6f),new(-6.2f,2),new(6.2f,2),
            new(-4.9f,8.2f),new(4.9f,8.2f),new(15,2),new(-15,2),new(-10,-13),new(10,-13),new(7,15),new(-7,15)};
        static readonly Vector2[] Meet={new(-4.2f,-2.55f),new(-5.7f,-2.55f),new(2.9f,-5.5f),
            new(1.4f,-5.5f),new(5.8f,-2.2f),new(4.25f,-2.2f),new(10,4),new(11.6f,4),new(-10,4),new(-11.6f,4),new(2,-14),new(3.6f,-14)};
        static readonly Vector2[][] Schedules={Houses,JobsAt,Rounds,Tables,Benches,Meet};
        Vector2 Residence(int id)
        {
            int current=0;
            foreach(var lot in Lots)
                if(lot.kind==YardKind.Home && current++==id) return lot.Door;
            return Houses[id];
        }
        sealed class Citizen
        {
            public int id,point=-1,corner;
            public DailyAction action,goal;
            public Transform root,coat,head,arm,other,leg,foot,tool,meal,spark;
            public Vector3[] path;
            public float retry,phase,elapsed,pace;
        }
        Citizen[] people;
        readonly HashSet<int> occupied=new();
        NavMeshPath townPath;
        NavMeshData townMesh;
        NavMeshDataInstance townFloor;
        static Vector3 InTown(Vector2 p)=>Centre+new Vector3(p.x,0,p.y);
        // Single footprint for the mesh, NavMesh and player movement.
        static readonly (string model,Vector2 centre,Vector2 size)[] Stalls={
            ("FolkLoaves",new(9,11.02f),new(1.58f,.78f)),
            ("FolkFruit",new(-9,11.02f),new(1.58f,.78f)),
            ("FolkFlowerBox",new(-20,-11),new(.87f,1.9f)),
            ("FolkFlowerBox",new(20,-11),new(.87f,1.9f)),
            ("FolkStump",new(-19,.06f),new(.72f,.72f)),
            ("FolkFruit",new(-5.3f,-6.32f),new(1.58f,.78f)),
            ("FolkLoaves",new(1.3f,7.36f),new(1.58f,.78f)),
            ("FolkStump",new(7.08f,-10.43f),new(.72f,.72f)),
            ("FolkFlowerBox",new(16.47f,.52f),new(.87f,1.9f)),
            ("FolkFlowerBox",new(-16.47f,-.5f),new(.87f,1.9f))
        };

        static Vector3 AvoidStalls(Vector3 v)
        {
            foreach(var (_,centre,size) in Stalls)
            {
                var gap=new Vector2(v.x,v.z)-centre;
                float x=size.x*.5f+.38f-Mathf.Abs(gap.x);
                float z=size.y*.5f+.38f-Mathf.Abs(gap.y);
                if(x<=0 || z<=0) continue;
                if(x<z) v.x+=x*Mathf.Sign(gap.x);
                else v.z+=z*Mathf.Sign(gap.y);
            }
            return v;
        }

        void StartMarket()
        {
            townPath=new NavMeshPath();
            foreach(var (model,p,_) in Stalls) forge.Mount(transform,model,InTown(p),Quaternion.identity);
            townMesh=BakeYard(account.village.lots);
            if(!townMesh) return;
            townFloor=NavMesh.AddNavMeshData(townMesh);
            SpawnResidents();
        }

        NavMeshData BakeYard(List<Lot> lots)
        {
            var boxes=new List<NavMeshBuildSource>();
            void Box(Vector3 pos,Vector3 size,int area,float angle=0)=>boxes.Add(new NavMeshBuildSource{
                shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(Centre+pos,Quaternion.Euler(0,angle,0),one),
                size=size,area=area});
            const float edge=VillageLayout.HalfWidth;
            Box(down*.18f+back*.25f,new Vector3(2*edge+1.3f,.36f,37.5f),0);
            void Block(Vector3 pos,float width,float depth,float angle=0)=>Box(pos+up*1.6f,new Vector3(width,3.2f,depth),1,angle);
            Block(zero,5.3f,3.6f);
            Block(zero,3.6f,5.3f);
            for(int i=1;i<Stops.Length;i++) Block(Stops[i],1.3f,1.3f);
            Block(AnvilPoint,1.2f,1.1f);
            foreach(var (_,p,size) in Stalls) Block(InTown(p)-Centre,size.x,size.y);
            foreach(var lot in lots)
            {
                if(lot.Original || lot.kind==YardKind.Paving) continue;
                var b=lot.Bounds(blueprints);
                Block(InTown(b.center)-Centre,b.width,b.height);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Block(new Vector3(s*Brazier.x,0,Brazier.z),1.16f,1.16f);
                Block(new Vector3((edge-1.6f)*s,0,15.8f),15,4.4f,42*s);
                Block(new Vector3((edge-.8f)*s,0,-17.6f),9,2.4f,-45*s);
                foreach(var post in Posts) Block(new Vector3(post.x*s,0,post.y),.52f,.52f);
            }
            var settings=NavMesh.GetSettingsByID(0);
            settings.overrideVoxelSize=true;
            settings.voxelSize=.1f;
            return NavMeshBuilder.BuildNavMeshData(settings,boxes,new Bounds(Centre,new Vector3(2*edge+7,10,42)),zero,Quaternion.identity);
        }

        void SpawnResidents()
        {
            people=new Citizen[FolkNames.Length];
            for(int i=0;i<people.Length;i++)
            {
                var c=people[i]=CreateCitizen(i);
                c.root.position=InTown(Residence(i));
                if(NavMesh.SamplePosition(c.root.position,out var start,1.5f,1)) c.root.position=start.position;
                PlanTrip(c,VillageCycle.Plan(i,account.villageHour));
                // On arrival in town find residents already going about their day.
                if(c.point>=0)
                {
                    c.root.position=c.path[^1];
                    Arrive(c);
                    c.elapsed=2;
                }
            }
        }

        bool Route(Citizen c,Vector2 p,int key)
        {
            if(occupied.Contains(key) || !NavMesh.SamplePosition(InTown(p),out var dest,.96f,1) ||
               !NavMesh.CalculatePath(c.root.position,dest.position,1,townPath) || townPath.status!=NavMeshPathStatus.PathComplete)
                return false;
            c.path=townPath.corners;
            if(c.path.Length==0) c.path=new[]{dest.position};
            c.point=key;
            occupied.Add(key);
            c.corner=0;
            c.action=DailyAction.Walking;
            c.root.gameObject.SetActive(true);
            return true;
        }

        void PlanTrip(Citizen c,DailyAction next)
        {
            int old=c.point;
            occupied.Remove(old);
            c.point=-1;
            c.goal=next;
            int id=c.id;
            if(next==DailyAction.Sleeping)
            {
                if(Route(c,Residence(id),id) || Route(c,Houses[id],id)) return;
            }
            else if(next==DailyAction.Working)
            {
                bool outbound=old==Places+id;
                if(Route(c,outbound?Rounds[id]:JobsAt[id],(outbound?2:1)*Places+id) ||
                   Route(c,outbound?JobsAt[id]:Rounds[id],(outbound?1:2)*Places+id)) return;
            }
            else
            {
                var points=next==DailyAction.Eating?Tables:next==DailyAction.Resting?Benches:Meet;
                int group=(next==DailyAction.Eating?3:next==DailyAction.Resting?4:5)*Places;
                for(int j=0;j<points.Length;j++)
                {
                    int slot=(id+j)%points.Length;
                    if(Route(c,points[slot],group+slot)) return;
                }
            }
            c.action=DailyAction.Idle;
            c.retry=1.6f+.17f*id;
        }

        static void Arrive(Citizen c)
        {
            c.action=c.goal;
            c.elapsed=0;
            if(c.action==DailyAction.Sleeping) c.root.gameObject.SetActive(false);
        }

        void MoveMarket(float dt)
        {
            if(people==null) return;
            foreach(var c in people)
            {
                c.elapsed+=dt;
                var goal=VillageCycle.Plan(c.id,account.villageHour);
                if(c.goal!=goal || c.action==DailyAction.Idle && (c.retry-=dt)<=0 ||
                   c.action==DailyAction.Working && c.elapsed>(c.id==2?6:15+2*c.id))
                    PlanTrip(c,goal);
                if(c.action==DailyAction.Walking)
                {
                    float budget=dt*(1.55f+.055f*c.id);
                    while(c.corner<c.path.Length && budget>0)
                    {
                        Vector3 target=c.path[c.corner],delta=target-c.root.position;
                        if(delta.sqrMagnitude>.0001f)
                            c.root.rotation=Quaternion.RotateTowards(c.root.rotation,Quaternion.LookRotation(-delta),480*dt);
                        c.root.position=MoveTowards(c.root.position,target,budget);
                        float step=Mathf.Min(budget,delta.magnitude);
                        c.pace+=step*6.2f;
                        budget-=step;
                        if((target-c.root.position).sqrMagnitude>.0001f) break;
                        c.corner++;
                    }
                    if(c.corner>=c.path.Length) Arrive(c);
                }
                else if(c.action!=DailyAction.Sleeping)
                {
                    Vector3 look=c.action==DailyAction.Talking?InTown(Meet[(c.point-5*Places)^1])-c.root.position:
                        c.action==DailyAction.Working && (c.id==0 || c.id==3)?(c.id==0?left:right):back;
                    c.root.rotation=Quaternion.RotateTowards(c.root.rotation,Quaternion.LookRotation(-look),270*dt);
                }
            }
        }
    }
}

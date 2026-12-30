using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        BuildingCatalog blueprints;
        List<Lot> Lots=>account.village.lots;
        readonly List<MeshRenderer> lotArt=new();
        readonly List<(Transform halo,Light lamp)> yardLamps=new();

        MeshRenderer LotArt(Lot lot)
        {
            var p=lot.Original?Centre+back*22.55f:InTown(lot.Centre);
            var art=forge.Mount(transform,lot.Original?"HavenDepot":lot.kind==YardKind.Garden?"FloraBed":"Yard"+lot.kind,p,lot.Rotation);
            if(lot.kind is YardKind.Home or YardKind.Workshop or YardKind.Store or YardKind.Lamp or YardKind.Fountain)
                art.sharedMaterial=windowGlass;
            return art;
        }

        void DrawLots()
        {
            foreach(var art in lotArt)
            {
                scenery.Remove(art);
                art.gameObject.SetActive(false);
                Destroy(art.gameObject);
            }
            lotArt.Clear();
            gardenBed=null;
            yardLamps.Clear();
            foreach(var lot in Lots)
            {
                var art=LotArt(lot);
                lotArt.Add(art);
                if(lot.kind==YardKind.Garden) AttachGarden(art.transform);
                if(lot.kind is YardKind.Home or YardKind.Store or YardKind.Workshop or YardKind.Tree) scenery.Add(art);
                if(lot.kind!=YardKind.Lamp && lot.kind!=YardKind.Fountain) continue;
                bool lamp=lot.kind==YardKind.Lamp;
                var halo=Symbol(art.transform,art.transform.position+up*(lamp?2.16f:1.28f),.5f,lamp?4:5,13);
                var light=halo.gameObject.AddComponent<Light>();
                light.type=LightType.Point;
                light.shadows=LightShadows.None;
                light.color=lamp?new Color(1,.52f,.16f):Mint;
                light.range=lamp?4.6f:2.9f;
                yardLamps.Add((halo,light));
            }
        }

        void YardLights()
        {
            foreach(var (halo,light) in yardLamps)
            {
                float glow=dusk*(1+.08f*Mathf.Sin(Time.time*3+halo.position.x));
                halo.gameObject.SetActive(glow>.02f);
                halo.rotation=view.transform.rotation;
                halo.localScale=one*(glow*.91f);
                light.enabled=activeQuality>0;
                light.intensity=4*glow;
            }
        }

        Vector3 AvoidLots(Vector3 v)
        {
            if(!blueprints) return v;
            foreach(var a in Lots)
            {
                if(a.Original || a.kind==YardKind.Paving) continue;
                var b=a.Bounds(blueprints);
                Vector2 d=new Vector2(v.x,v.z)-b.center;
                float dx=b.width*.5f+.34f-Mathf.Abs(d.x),dz=b.height*.5f+.34f-Mathf.Abs(d.y);
                if(dx<=0 || dz<=0) continue;
                if(dx<dz) v.x+=Mathf.Sign(d.x)*dx;
                else v.z+=Mathf.Sign(d.y)*dz;
            }
            return v;
        }

        static float DistanceToLot(Rect b,Vector2 p)
        {
            var d=p-b.center;
            float x=Mathf.Max(0,Mathf.Abs(d.x)-b.width*.5f);
            float z=Mathf.Max(0,Mathf.Abs(d.y)-b.height*.5f);
            return x*x+z*z;
        }

        string CheckLot(Lot lot,int slot)
        {
            if(slot==0 && lot.Original) return null;
            var plan=blueprints.Find(lot.kind);
            var b=lot.Bounds(blueprints);
            bool paving=plan.zone==YardZone.Lane;
            bool house=plan.zone==YardZone.Building || plan.zone==YardZone.Depot;
            if(!VillageLayout.Inside(b))
                return "Вне границ деревни";
            if(DistanceToLot(b,Vector2.zero)<11.56f) return "Зона портала";
            if(!paving && b.xMin<1.28f && b.xMax> -1.28f) return "Главная дорога";
            if(house && Mathf.Abs(b.center.x)<4) return "Дом у края площади";
            if(!paving && Mathf.Abs(Mathf.Abs(b.center.y+.52f)-Mathf.Min(Mathf.Abs(b.center.x),8)*.57f)<.78f+b.height*.38f)
                return "Проход к жителям";
            for(int i=1;i<Stops.Length;i++)
                if(DistanceToLot(b,new Vector2(Stops[i].x,Stops[i].z))<2.1f) return "Услуги жителей";
            foreach(var row in Schedules) foreach(var point in row)
                if(DistanceToLot(b,point)<.49f) return "Место жителя";
            foreach(var (_,p,size) in Stalls)
                if(b.Overlaps(new Rect(p-size*.5f,size))) return "Занято прилавком";
            for(int side=-1;side<=1;side+=2)
            {
                if(DistanceToLot(b,new Vector2(side*Brazier.x,Brazier.z))<.66f) return "Здесь жаровня";
                foreach(var post in Posts)
                    if(DistanceToLot(b,new Vector2(post.x*side,post.y))<.18f) return "Здесь фонарь";
            }
            if(DistanceToLot(b,new Vector2(AnvilPoint.x,AnvilPoint.z))<.58f) return "У наковальни";
            if(!paving)
            {
                var player=traveller.position-Centre;
                if(DistanceToLot(b,new Vector2(player.x,player.z))<.36f) return "Здесь герой";
                if(people!=null) foreach(var c in people)
                {
                    var p=c.root.position-Centre;
                    if(DistanceToLot(b,new Vector2(p.x,p.z))<.36f) return "Здесь житель";
                }
            }
            if(house && !VillageLayout.Entrance(lot.Door))
                return "Разверните вход";
            if(house)
            {
                foreach(var p in Stops)
                    if((lot.Door-new Vector2(p.x,p.z)).sqrMagnitude<7.6f) return "Вход рядом с услугой";
            }
            int same=0;
            for(int i=0;i<Lots.Count;i++)
            {
                if(i==slot) continue;
                var other=Lots[i];
                if(other.kind==lot.kind) same++;
                if(other.Original) continue;
                var box=other.Bounds(blueprints);
                if(b.Overlaps(box)) return "Место занято";
                if(other.kind>=YardKind.Garden && DistanceToLot(b,other.Door)<.55f ||
                   house && DistanceToLot(box,lot.Door)<.55f) return "Занят вход";
            }
            if(plan.limit>0 && same>=plan.limit || slot<0 && Lots.Count>=160) return "Достигнут лимит";
            if(slot<0 && !plan.Available(profiles[wallet.lastHero])) return "Нужен уровень "+plan.level;
            if(slot<0 && !plan.Affordable(wallet,Vault,wallet.lastHero)) return "Мало ресурсов";
            return null;
        }

        // Test the candidate alone. Overlapping the previous NavMesh would mask closed paths.
        bool Accessible(List<Lot> next)
        {
            if(!NavMesh.SamplePosition(Centre+back*4,out var start,.65f,1)) return false;
            bool Reach(Vector3 p,float tolerance=.91f)=>NavMesh.SamplePosition(p,out var end,tolerance,1) &&
                NavMesh.CalculatePath(start.position,end.position,1,townPath) && townPath.status==NavMeshPathStatus.PathComplete;
            if(!Reach(traveller.position)) return false;
            for(int i=1;i<Stops.Length;i++) if(!Reach(Centre+Stops[i]+back*1.72f,1.05f)) return false;
            foreach(var group in Schedules) foreach(var p in group) if(!Reach(InTown(p),.96f)) return false;
            foreach(var a in next) if(a.kind>=YardKind.Garden && !Reach(a.Original?InTown(a.Door)+forward*2:InTown(a.Door),.68f)) return false;
            if(people!=null) foreach(var c in people) if(!Reach(c.root.position)) return false;
            return true;
        }

        bool CommitYard()
        {
            if(!yardOpen || !hasLot || saveError || editing>=Lots.Count || confirmExpansion) return false;
            if(demolish && (editing<=0 || Lots[editing].kind==YardKind.Garden && Farm.Planted)) return false;
            if(!demolish)
            {
                yardReason=CheckLot(proposed,editing);
                if(yardReason!=null) return false;
            }
            var next=new List<Lot>(Lots);
            if(demolish) next.RemoveAt(editing);
            else if(editing>=0) next[editing]=proposed;
            else next.Add(proposed);
            var mesh=BakeYard(next);
            yardReason="Перекрыт маршрут";
            if(!mesh) return false;
            bool accepted=false;
            if(townFloor.valid) townFloor.Remove();
            try
            {
                townFloor=NavMesh.AddNavMeshData(mesh);
                if(!townFloor.valid || !Accessible(next)) return false;
                if(editing<0 && !blueprints.Find(proposed.kind).Pay(wallet,Vault,profiles[wallet.lastHero])) return false;
                accepted=true;
            }
            finally
            {
                if(!accepted)
                {
                    if(townFloor.valid) townFloor.Remove();
                    townFloor=NavMesh.AddNavMeshData(townMesh);
                    Destroy(mesh);
                }
            }
            Destroy(townMesh);
            townMesh=mesh;
            account.village.lots=next;
            string message=demolish?"Убрано":editing>=0?"Перемещено":"Построено";
            ClearDraft();
            DrawLots();
            SaveAccount();
            sound.Play(Cue.Build);
            yardNote=message;
            if(people!=null) foreach(var c in people)
            {
                if(c.action!=DailyAction.Walking) continue;
                int key=c.point;
                occupied.Remove(key);
                if(!Route(c,key<Places?Residence(key):Schedules[key/Places][key%Places],key)) PlanTrip(c,c.goal);
            }
            return true;
        }
    }
}

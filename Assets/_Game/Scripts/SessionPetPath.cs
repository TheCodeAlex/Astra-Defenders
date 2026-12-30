using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        // Only search if the direct segment is blocked. A local grid travels with the pet.
        const int PathWidth=45, PathCells=PathWidth*PathWidth;
        const float PetCell=.5f;
        readonly int[] petQueue=new int[PathCells],petParent=new int[PathCells];
        Vector3 pathOrigin,petWaypoint,petDestination;
        float petRepath;
        bool petDetour;

        bool PetSpace(Vector3 p)
        {
            if(menu)
            {
                var local=p-Centre;
                return (local-ConstrainVillage(local)).sqrMagnitude<.000001f;
            }
            if(Mathf.Abs(p.x)>48 || Mathf.Abs(p.z)>48 || p.sqrMagnitude<2.97f*2.97f) return false;
            foreach(var plot in plots)
                if(plot.kind>=0 && (plot.position.x-p.x)*(plot.position.x-p.x)+
                    (plot.position.z-p.z)*(plot.position.z-p.z)<1.9f*1.9f) return false;
            foreach(var (pos,radius,height) in grove.scenery)
            {
                float dx=p.x-pos.x,dz=p.z-pos.z,r=radius+.44f;
                if(dx*dx+dz*dz<r*r) return false;
            }
            return true;
        }

        bool PetClear(Vector3 a,Vector3 b)
        {
            int steps=Mathf.CeilToInt(Distance(a,b)/.14f);
            for(int i=1;i<=steps;i++) if(!PetSpace(LerpUnclamped(a,b,(float)i/steps))) return false;
            return true;
        }

        Vector3 PetPlace(Transform actor)
        {
            var home=actor.position;
            home.y=0;
            var offset=actor.right*1.52f-actor.forward*.85f;
            offset.y=0;
            for(int ring=0;ring<4;ring++)
                for(int j=0;j<12;j++)
                {
                    float angle=30*((j+1)/2)*(j%2==0?1:-1);
                    var p=home+Quaternion.Euler(0,angle,0)*offset*(1+ring*.64f);
                    if(PetSpace(p)) return p;
                }
            return home;
        }

        Vector3 PetNode(int index)=>pathOrigin+new Vector3(index%PathWidth-PathWidth/2,0,
            index/PathWidth-PathWidth/2)*PetCell;

        Vector3 PetCorner(Vector3 start,Vector3 goal)
        {
            pathOrigin=start;
            System.Array.Clear(petParent,0,PathCells);
            const int origin=PathCells/2;
            int first=0,last=1,best=origin;
            petQueue[0]=origin;
            petParent[origin]=-1;
            float closest=(goal-start).sqrMagnitude;
            while(first<last)
            {
                int i=petQueue[first++];
                var p=PetNode(i);
                float d=(p-goal).sqrMagnitude;
                if(d<closest){best=i;closest=d;}
                if(d<.38f && PetClear(p,goal)){best=i;break;}
                void Visit(int n)
                {
                    if((uint)n>=PathCells || petParent[n]!=0) return;
                    if(!PetSpace(PetNode(n)) || !PetSpace((p+PetNode(n))*.5f)){petParent[n]=-1;return;}
                    petParent[n]=i+1;
                    petQueue[last++]=n;
                }
                if(i%PathWidth>0) Visit(i-1);
                if(i%PathWidth<PathWidth-1) Visit(i+1);
                Visit(i-PathWidth);
                Visit(i+PathWidth);
            }
            // Skip intermediate cells only when the entire shortcut is walkable.
            while(best!=origin)
            {
                var point=PetNode(best);
                if(PetClear(start,point)) return point;
                best=petParent[best]-1;
            }
            return start;
        }

        void MovePet(Transform actor,float dt)
        {
            var home=actor.position;
            var goal=PetPlace(actor);
            if(!PetSpace(goal)){petRoot.gameObject.SetActive(false);return;}
            if(!petRoot.gameObject.activeSelf || (petRoot.position-goal).sqrMagnitude>144 || !PetSpace(petRoot.position))
            {
                petRoot.SetPositionAndRotation(goal,Quaternion.LookRotation(-actor.forward));
                petRoot.gameObject.SetActive(true);
                petDetour=false;
                petStride=0;
            }
            if(dt<=0) return;
            Vector3 from=petRoot.position;
            if(PetClear(from,goal)) petDetour=false;
            else
            {
                petRepath-=dt;
                if(!petDetour || (from-petWaypoint).sqrMagnitude<.012f || (petDestination-goal).sqrMagnitude>1.44f ||
                    petRepath<=0 || !PetClear(from,petWaypoint))
                {
                    petWaypoint=PetCorner(from,goal);
                    petDestination=goal;
                    petRepath=.45f;
                    petDetour=true;
                }
            }
            var delta=(petDetour?petWaypoint:goal)-from;
            float speed=Mathf.Clamp((Distance(from,goal)-.10f)*7,0,10);
            var step=MoveTowards(from,from+delta,speed*dt);
            if(PetClear(from,step)) petRoot.position=step;
            float travel=Distance(from,petRoot.position);
            float pace=travel/dt;
            petStride=Mathf.MoveTowards(petStride,Mathf.Clamp01(pace*.38f),dt*8);
            petStep+=travel*(petKind==Favorite.Bear?3.7f:4.4f);
            var eyeLine=view.transform.position-petRoot.position;
            eyeLine.y=0;
            var look=pace>.48f?delta:Slerp(eyeLine.normalized,(home-petRoot.position).normalized,
                .32f+.2f*Mathf.Sin(Time.time*.93f));
            if(look.sqrMagnitude>.001f)
                petRoot.rotation=Quaternion.RotateTowards(petRoot.rotation,Quaternion.LookRotation(look),dt*(pace>.48f?630:165));
        }
    }
}
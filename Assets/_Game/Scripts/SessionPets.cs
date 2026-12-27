using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        Transform petRoot,petBody,petTail;
        readonly Transform[] limbs=new Transform[4];
        Favorite petKind;
        float petStep,petStride;
        bool showingPet;
        static readonly string[] PetBonus={"","Движение и атаки +10%","Урон героя +10%","Макс. здоровье +25"};

        void MakePet(Favorite next)
        {
            if(petRoot)
            {
                petRoot.gameObject.SetActive(false);
                Destroy(petRoot.gameObject);
            }
            petRoot=petBody=petTail=null;
            System.Array.Clear(limbs,0,limbs.Length);
            petKind=next;
            petStep=petStride=0;
            if(next==Favorite.None) return;
            petRoot=new GameObject(Animals[(int)next]).transform;
            petRoot.SetParent(transform,false);
            string key=next==Favorite.Kit?"Kit":next==Favorite.Owl?"Luna":"Bor";
            petBody=forge.Mount(petRoot,key+"Coat",zero,Quaternion.identity).transform;
            if(next==Favorite.Owl)
            {
                limbs[0]=forge.Mount(petBody,"LunaLeft",new Vector3(-.214f,.054f,0),Quaternion.identity).transform;
                limbs[1]=forge.Mount(petBody,"LunaRight",new Vector3(.214f,.054f,0),Quaternion.identity).transform;
            }
            else
            {
                bool cat=next==Favorite.Kit;
                if(cat) petTail=forge.Mount(petBody,"KitTail",new Vector3(0,.427f,-.32f),Quaternion.identity).transform;
                for(int i=0;i<4;i++)
                {
                    float x=(i%2==0?1:-1)*(cat?.132f:.188f);
                    float z=(i<2?1:-1)*(cat?.197f:.25f);
                    var anchor=new Vector3(x,cat?.304f:.36f,z);
                    limbs[i]=forge.Mount(petRoot,key+(i<2?"Fore":"Hind"),anchor,Quaternion.identity).transform;
                }
            }
            petRoot.gameObject.SetActive(false);
        }

        static Vector3 PetBounds(Vector3 p,bool town)
        {
            if(town) return Centre+ConstrainVillage(p-Centre);
            p.x=Mathf.Clamp(p.x,-48,48);
            p.z=Mathf.Clamp(p.z,-48,48);
            if(p.sqrMagnitude<7.84f) p=(p==zero?right:p.normalized)*2.8f;
            return p;
        }

        void FollowPet(float dt)
        {
            if(menu && !inVillage) return;
            Favorite selected=menu?wallet.favorite:profile.favorite;
            if(petKind!=selected) MakePet(selected);
            if(!petRoot) return;
            var actor=menu?traveller:hero;
            bool preview=menu && visiting==4 && workshop<0;
            bool show=preview || (actor && actor.gameObject.activeInHierarchy &&
                (menu?!choosingHero && workshop<0:hp.Alive && !match.Finished));
            if(!show)
            {
                if(petRoot.gameObject.activeSelf) petRoot.gameObject.SetActive(false);
                return;
            }
            // The dialogue camera hides the traveller. Place the selected pet by Elissa.
            if(preview)
            {
                var zoologist=locals[4];
                petRoot.gameObject.SetActive(true);
                petRoot.localScale=one*.81f;
                petRoot.SetPositionAndRotation(zoologist.TransformPoint(-.89f,.025f,-.21f),
                    zoologist.rotation*Quaternion.Euler(0,151,0));
                showingPet=true;
                petStride=0;
            }
            else
            {
                if(showingPet)
                {
                    petRoot.localScale=one;
                    petRoot.gameObject.SetActive(false);
                    showingPet=false;
                }
                MovePet(actor,dt);
            }
            AnimatePet();
        }

        void MovePet(Transform actor,float dt)
        {
            var home=actor.position;
            var offset=actor.right*1.52f-actor.forward*.85f;
            var goal=PetBounds(home+offset,menu);
            if((goal-home).sqrMagnitude<.85f) goal=PetBounds(home-offset,menu);
            bool snap=!petRoot.gameObject.activeSelf || (petRoot.position-goal).sqrMagnitude>100;
            if(snap)
            {
                petRoot.SetPositionAndRotation(goal,Quaternion.LookRotation(-actor.forward));
                petRoot.gameObject.SetActive(true);
            }
            var delta=goal-petRoot.position;
            float distance=delta.magnitude;
            float speed=Mathf.Clamp((distance-.10f)*7,0,10);
            petRoot.position=PetBounds(MoveTowards(petRoot.position,goal,speed*dt),menu);
            petStride=Mathf.MoveTowards(petStride,Mathf.Clamp01(speed*.38f),dt*8);
            petStep+=speed*dt*4.4f;
            // At rest look back towards the player, with a slow glance towards the hero.
            Vector3 eyeLine=view.transform.position-petRoot.position;
            eyeLine.y=0;
            var look=speed>.48f?delta:Vector3.Slerp(eyeLine.normalized,(home-petRoot.position).normalized,
                .32f+.2f*Mathf.Sin(Time.time*.93f));
            if(look.sqrMagnitude>.001f)
                petRoot.rotation=Quaternion.RotateTowards(petRoot.rotation,Quaternion.LookRotation(look),dt*(speed>.48f?630:165));
        }

        void AnimatePet()
        {
            float t=Time.time;
            if(petKind==Favorite.Owl)
            {
                float beat=Mathf.Sin(t*10);
                petBody.localPosition=up*(1.46f+.09f*Mathf.Sin(t*3)+.046f*Mathf.Sin(t*10+1));
                petBody.localRotation=Quaternion.Euler(12*petStride,8*Mathf.Sin(t*2),0);
                limbs[0].localRotation=Quaternion.Euler(0,0,-12-38*beat);
                limbs[1].localRotation=Quaternion.Euler(0,0,12+38*beat);
                return;
            }
            petBody.localPosition=up*(.012f*Mathf.Sin(t*3)+.049f*petStride*Mathf.Abs(Mathf.Cos(petStep)));
            petBody.localRotation=Quaternion.Euler(3*petStride*Mathf.Sin(petStep*2),0,1.8f*Mathf.Sin(t*2));
            if(petTail) petTail.localRotation=Quaternion.Euler(7+7*Mathf.Sin(t*3),26*Mathf.Sin(t*3.4f),0);
            for(int i=0;i<4;i++)
            {
                float phase=petStep+(i==1 || i==2?Mathf.PI:0);
                limbs[i].localRotation=Quaternion.Euler(petStride*33*Mathf.Sin(phase),0,0);
                var p=limbs[i].localPosition;
                p.y=(petTail?.304f:.36f)+.065f*petStride*Mathf.Max(0,Mathf.Cos(phase));
                limbs[i].localPosition=p;
            }
        }

        void PetStatus(int y)
        {
            int id=(int)profile.favorite;
            var accent=id==1?Gold:id==2?Lilac:Amber;
            Panel(20,y,220,43,HudGlass);
            Panel(20,y,3,43,accent);
            var matrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(new Vector3(45,y+22),Quaternion.identity,one*.56f);
            AnimalIcon(id,0,0,accent);
            GUI.matrix=matrix;
            Text(66,y-3,165,Animals[id],14,accent);
            Text(66,y+15,174,PetBonus[id],12,Paper);
        }
    }
}

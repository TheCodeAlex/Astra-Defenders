using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        Transform petRoot,petBody,petTail,petAura,petMedal;
        readonly Transform[] limbs=new Transform[4],hareEars=new Transform[2],petLights=new Transform[10];
        Favorite petKind;
        int petVisualLevel;
        float petStep,petStride,legHeight,wingClock;
        bool showingPet;
        static int PetTint(Favorite kind)=>kind switch
        {Favorite.Owl=>2,Favorite.Bear=>5,Favorite.Fox=>0,Favorite.Hare=>1,_=>4};

        void MakePet(Favorite next,int level)
        {
            if(petRoot)
            {
                petRoot.gameObject.SetActive(false);
                Destroy(petRoot.gameObject);
            }
            petRoot=petBody=petTail=petAura=petMedal=null;
            System.Array.Clear(limbs,0,limbs.Length);
            petKind=next;
            petStep=petStride=0;
            petVisualLevel=level;
            showingPet=false;
            if(next==Favorite.None) return;
            petRoot=new GameObject(Animals[(int)next]).transform;
            petRoot.SetParent(transform,false);
            string key=next switch {Favorite.Kit=>"Kit",Favorite.Owl=>"Luna",Favorite.Fox=>"Iskra",
                Favorite.Hare=>"FrostHare",_=>"Bor"};
            petBody=forge.Mount(petRoot,key+"Coat",zero,Quaternion.identity).transform;
            if(next==Favorite.Owl)
            {
                limbs[0]=forge.Mount(petBody,"LunaLeft",new Vector3(-.214f,.054f,0),Quaternion.identity).transform;
                limbs[1]=forge.Mount(petBody,"LunaRight",new Vector3(.214f,.054f,0),Quaternion.identity).transform;
            }
            else
            {
                if(next==Favorite.Kit || next==Favorite.Fox)
                    petTail=forge.Mount(petBody,key+"Tail",new Vector3(0,.427f,-.32f),Quaternion.identity).transform;
                bool bear=next==Favorite.Bear,hare=next==Favorite.Hare;
                legHeight=bear?.36f:hare?.256f:next==Favorite.Fox?.332f:.304f;
                if(hare)
                    for(int i=0;i<2;i++)
                        hareEars[i]=forge.Mount(petBody,key+(i==0?"Left":"Right"),
                            new Vector3(i==0?-.124f:.124f,.878f,.109f),Quaternion.identity).transform;
                for(int i=0;i<4;i++)
                {
                    float x=(i%2==0?1:-1)*(bear?.188f:hare?.14f:.132f);
                    float z=(i<2?1:-1)*(bear?.25f:hare?.167f:.197f);
                    limbs[i]=forge.Mount(petRoot,key+(i<2?"Fore":"Hind"),new Vector3(x,legHeight,z),Quaternion.identity).transform;
                }
            }
            if(level>=2)
            {
                var socket=next switch
                {
                    Favorite.Owl=>new Vector3(0,-.116f,.292f),
                    Favorite.Bear=>new Vector3(0,.53f,.563f),
                    Favorite.Hare=>new Vector3(0,.45f,.406f),
                    _=>new Vector3(0,next==Favorite.Fox?.497f:.468f,.455f)
                };
                petMedal=forge.Mount(petBody,"PetMedal",socket,Quaternion.identity,level==4?1.06f:.95f).transform;
            }
            int tint=PetTint(next);
            petAura=Symbol(petRoot,petRoot.position+up*.047f,.78f,tint,4);
            for(int i=0;i<petLights.Length;i++)
                petLights[i]=Symbol(petRoot,petRoot.position,.1f,i%3==0?4:tint,1);
            petRoot.gameObject.SetActive(false);
        }

        void FollowPet(float dt)
        {
            if(menu && !inVillage) return;
            bool preview=menu && visiting==4 && workshop<0;
            var selected=preview?petCard:menu?wallet.favorite:profile.favorite;
            int level=wallet.pets.Level(selected);
            if(petKind!=selected || petVisualLevel!=level) MakePet(selected,level);
            if(!petRoot) return;
            var actor=menu?traveller:hero;
            bool show=preview || (actor && actor.gameObject.activeInHierarchy &&
                (menu?!choosingHero && workshop<0 && !gardenOpen && !yardOpen:hp.Alive && !match.Finished));
            if(!show)
            {
                if(petRoot.gameObject.activeSelf) petRoot.gameObject.SetActive(false);
                return;
            }
            if(preview)
            {
                var keeper=locals[4];
                petRoot.gameObject.SetActive(true);
                petRoot.localScale=one*(selected switch {Favorite.Owl=>1.09f,Favorite.Hare=>1.26f,
                    Favorite.Kit=>1.52f,Favorite.Bear=>1.23f,_=>1.37f});
                petRoot.SetPositionAndRotation(keeper.TransformPoint(petKind==Favorite.Owl?1.31f:1.39f,.05f,-1.04f),
                    keeper.rotation*Quaternion.Euler(0,164+Mathf.Sin(Time.time*1.3f)*17,0));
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
            AnimatePet(dt);
        }

        void AnimatePet(float dt)
        {
            float t=Time.time;
            float age=showingPet?Time.unscaledTime-petCheer:10;
            float joy=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.69f));
            float flare=Mathf.Clamp01(1-age/1.35f);
            float face=showingPet?Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*1.75f)),8):0;
            if(petKind==Favorite.Owl)
            {
                wingClock+=dt*(8.4f+5*petStride+6*joy);
                float beat=Mathf.Sin(wingClock);
                petBody.localPosition=up*((showingPet?.94f:1.46f)+.09f*Mathf.Sin(t*3)+.046f*Mathf.Sin(wingClock+1)+joy*.18f);
                petBody.localRotation=Quaternion.Euler(12*petStride-7*joy,12*Mathf.Sin(t*1.7f),face*13);
                limbs[0].localRotation=Quaternion.Euler(0,0,-12-38*beat);
                limbs[1].localRotation=Quaternion.Euler(0,0,12+38*beat);
            }
            else
            {
                bool hare=petKind==Favorite.Hare;
                float jump=joy*.21f+(hare?.19f*petStride*Mathf.Max(0,Mathf.Sin(petStep))+.09f*face:0);
                float bob=.012f*Mathf.Sin(t*3)+.044f*petStride*Mathf.Abs(Mathf.Cos(petStep));
                petBody.localPosition=up*(jump+bob);
                petBody.localRotation=Quaternion.Euler(3*petStride*Mathf.Sin(petStep*2)-joy*8,0,1.8f*Mathf.Sin(t*2)+face*5);
                if(petTail) petTail.localRotation=Quaternion.Euler(7+7*Mathf.Sin(t*3),
                    (petKind==Favorite.Fox?35:26)*Mathf.Sin(t*3.4f+joy*3),0);
                if(hare)
                    for(int i=0;i<2;i++)
                        hareEars[i].localRotation=Quaternion.Euler(-22*petStride-12*face,0,
                            (i==0?1:-1)*(7+6*Mathf.Sin(t*3+i)+17*joy));
                for(int i=0;i<4;i++)
                {
                    float phase=petStep+((hare?i>=2:i==1 || i==2)?Mathf.PI:0);
                    float wave=i==0 && !hare?face:0;
                    limbs[i].localRotation=Quaternion.Euler(petStride*33*Mathf.Sin(phase)-wave*58-(i<2?1:-1)*joy*29,0,wave*14);
                    var p=limbs[i].localPosition;
                    p.y=legHeight+jump+wave*.065f+.065f*petStride*Mathf.Max(0,Mathf.Cos(phase));
                    limbs[i].localPosition=p;
                }
            }
            bool seal=showingPet || petVisualLevel==PetCollection.Limit;
            if(petAura.gameObject.activeSelf!=seal) petAura.gameObject.SetActive(seal);
            if(seal)
            {
                petAura.rotation=Quaternion.Euler(90,t*29,0);
                petAura.localScale=one*((showingPet?.82f:.57f)+flare*.26f);
            }
            int count=showingPet?10:petVisualLevel>=3?petVisualLevel:0;
            for(int i=0;i<petLights.Length;i++)
            {
                var mote=petLights[i];
                if(mote.gameObject.activeSelf!=(i<count)) mote.gameObject.SetActive(i<count);
                if(i>=count) continue;
                float phase=Mathf.Repeat(i*.618f+t*.47f-flare*.55f,1);
                var dir=Quaternion.Euler(0,t*56+i*137,0)*forward;
                mote.localPosition=dir*(showingPet?.69f:.46f)+up*(phase*(.69f+flare*.85f)+.07f+
                    (petKind==Favorite.Owl && !showingPet?.69f:0));
                mote.rotation=view.transform.rotation;
                mote.localScale=one*((.081f+.12f*flare)*Mathf.Sin(phase*Mathf.PI));
            }
        }

        void PetStatus(int y)
        {
            var pet=profile.favorite;
            var accent=PetColor(pet);
            Panel(20,y,220,43,HudGlass);
            Panel(20,y,3,43,accent);
            var matrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(new Vector3(45,y+22),Quaternion.identity,one*.56f);
            AnimalIcon((int)pet,0,0,accent);
            GUI.matrix=matrix;
            Text(66,y-3,165,PetName(pet),14,accent);
            Text(66,y+15,174,PetCollection.Benefit(pet,profile.petLevel),12,Paper);
        }
    }
}

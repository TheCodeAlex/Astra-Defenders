using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] NurseryTabs={"Семена","Торговля","Справочник","Расширение"};
        int nurseryPage,plantId,displayStage,receiveId=1,bundle=1;
        bool swapping;
        Transform nurseryPot,displayPlant,potRune;
        readonly Transform[] waterDrops=new Transform[14];
        float nurseryChanged=-10,dealAt=-10;
        string saleNote;

        void PlaceGardener()
        {
            // Prefer a free point on a protected walkway, including in villages built before Miron.
            foreach(var place in new[]{Stops[5],new Vector3(10.3f,0,4.03f),new Vector3(-9.35f,0,4.02f),
                new Vector3(-9.45f,0,-5.06f),new Vector3(0,0,5.08f)})
            {
                bool blocked=false;
                foreach(var lot in Lots)
                {
                    if(lot.Original || lot.kind==YardKind.Paving) continue;
                    var b=lot.Bounds(blueprints);
                    var pos=new Vector2(place.x,place.z);
                    if(DistanceToLot(b,pos)<2.1f || DistanceToLot(b,pos-Vector2.up*1.72f)<.25f ||
                        lot.kind>=YardKind.Garden && (lot.Door-pos).sqrMagnitude<7.6f){blocked=true;break;}
                }
                if(!blocked){Stops[5]=place;return;}
            }
        }

        void OpenNursery()
        {
            nurseryPage=0;bundle=1;swapping=false;
            dealAt=-10;saleNote=null;
            if(!nurseryPot)
            {
                nurseryPot=forge.Mount(locals[5],"MironPot",new Vector3(1.4f,.085f,-.89f),Quaternion.identity,1.11f).transform;
                potRune=Symbol(nurseryPot,nurseryPot.position+up*.04f,.71f,5,4);
                for(int i=0;i<waterDrops.Length;i++)
                    waterDrops[i]=Symbol(nurseryPot,nurseryPot.position,.082f,i%4==0?5:1,1);
            }
            nurseryPot.gameObject.SetActive(true);
            ShowCrop(cropChoice);
        }

        void ShowCrop(int index,int stage=4)
        {
            displayStage=stage;
            plantId=index;
            if(plantId==receiveId) receiveId=(plantId+1)%6;
            if(displayPlant)
            {
                displayPlant.gameObject.SetActive(false);
                Destroy(displayPlant.gameObject);
            }
            displayPlant=forge.Mount(nurseryPot,Crop.Model(index,stage),up*.482f,Quaternion.identity).transform;
            nurseryChanged=Time.unscaledTime;
        }

        float PourPhase(float t)
        {
            float u=Mathf.Repeat(t-nurseryChanged,4.7f);
            return Mathf.SmoothStep(0,1,u/.58f)*Mathf.SmoothStep(1,0,(u-1.6f)/.76f);
        }

        void AnimateNursery(float t)
        {
            if(visiting!=5)
            {
                if(nurseryPot.gameObject.activeSelf) nurseryPot.gameObject.SetActive(false);
                return;
            }
            float strength=PourPhase(t),age=t-nurseryChanged;
            float pulse=Mathf.Clamp01(1-(t-dealAt)/.92f);
            displayPlant.localScale=one*(Mathf.SmoothStep(.3f,displayStage<2?1.18f:.97f,age/.57f)+.04f*Mathf.Sin(3*t)+.18f*pulse);
            displayPlant.localRotation=Quaternion.Euler(4*Mathf.Sin(t*2),t*21,3*Mathf.Cos(3*t));
            potRune.rotation=Quaternion.Euler(90,t*36,0);
            potRune.localScale=one*(.72f+.29f*pulse);
            var tip=mainArms[5].TransformPoint(.42f,-.552f,-.061f);
            var soil=nurseryPot.TransformPoint(new Vector3(-.18f,.515f,-.19f));
            for(int i=0;i<waterDrops.Length;i++)
            {
                var drop=waterDrops[i];
                float f=Mathf.Repeat(t*1.7f+i*.382f,1);
                var dir=Quaternion.Euler(0,137*i,0)*right;
                var point=Lerp(tip,soil,f)+up*(.63f*f*(1-f))+dir*.095f*f;
                float size=.095f*Mathf.Clamp01((strength-.68f)*4);
                if(i%4==0)
                {
                    point=soil+dir*(.37f+f*.42f)+up*f*1.21f;
                    size=.086f+.13f*pulse;
                }
                drop.SetPositionAndRotation(point,view.transform.rotation);
                drop.localScale=one*(size*Mathf.Sin(f*Mathf.PI));
            }
        }

        void ConfirmTrade(string note,Cue cue)
        {
            SaveAccount();
            saleNote=note;
            dealAt=celebrated=Time.unscaledTime;
            sound.Play(cue);
        }

        bool Trade(GardenTrade offer)
        {
            if(visiting!=5 || saveError || Time.unscaledTime-dealAt<.45f ||
                !offer.Accept(gardenBook,wallet,Vault,profiles[wallet.lastHero])) return false;
            string note=offer.deal switch
            {
                GardenDeal.Seeds=>"Семена на складе   +"+offer.units,
                GardenDeal.Sell=>"Получено золота   +"+offer.units*gardenBook.SellPrice(offer.source,book),
                _=>CropNames[offer.target]+"   +"+offer.units+"   •   На складе"
            };
            ConfirmTrade(note,Cue.Gold);
            return true;
        }

        bool ExtendGarden(int previous)
        {
            if(visiting!=5 || saveError || !gardenBed || Time.unscaledTime-dealAt<.45f ||
                !Farm.Expand(gardenBook,account,previous)) return false;
            AddTier(previous/3);
            ConfirmTrade("Грядок в саду   "+Farm.slots.Length,Cue.Build);
            return true;
        }

        void VisitBeds()
        {
            visiting=-1;
            nurseryPot.gameObject.SetActive(false);
            if(talking)
            {
                traveller.gameObject.SetActive(true);
                footRing.gameObject.SetActive(true);
                talking=false;
            }
            VillageCamera();
            cropChoice=plantId;
            OpenGarden();
        }
    }
}
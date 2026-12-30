using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        GardenBook gardenBook;
        FarmSaveData Farm=>account.farm;
        bool gardenOpen,gardenDirty;
        bool gardenInspect;
        float gardenOrbit;
        float gardenSaveIn=30;
        int bedIndex,cropChoice;
        Transform gardenBed;
        readonly Transform[] stalks=new Transform[FarmSaveData.MaxCapacity];
        readonly Transform[] dew=new Transform[FarmSaveData.MaxCapacity];
        readonly int[] gardenVisuals=new int[FarmSaveData.MaxCapacity];
        RenderTexture floraAtlas;
        readonly System.Random gardenRng=new();
        static readonly string[] CropNames={"Огнецвет","Ледяной корень","Грозовой лист","Лунная трава","Звёздный цветок","Кровавый лотос"};
        static readonly string[] GrowthNames={"Семя","Росток","Молодое","Взрослое","Созрело"};
        static readonly Color[] Petals={
            new(1,.54f,.22f),new(.42f,.90f,1),new(.81f,.66f,1),new(.36f,.98f,.77f),
            new(1,.82f,.40f),new(1,.41f,.59f)};
        static readonly int[] GardenGlow={0,1,2,5,4,0};
        string gardenMessage;
        float gardenNotice,burstTime=-10;
        int burstSlot;
        Color burstColor;

        void GrowGarden(float seconds)
        {
            if(saveError || !Farm.Advance(gardenBook,seconds)) return;
            gardenDirty=true;
            gardenSaveIn-=seconds;
            if(gardenSaveIn<=0) SaveAccount();
        }

        void OpenGarden()
        {
            if(!inVillage || yardOpen || choosingHero || visiting>=0 || saveError) return;
            if(!gardenBed){OpenYard();yardPage=1;SelectLot(YardKind.Garden);return;}
            gardenOpen=true;
            walking=false;
            walker.SetBool("Move",false);
            walker.CrossFadeInFixedTime("Idle",.13f,0,0);
            gardenMessage=null;
            bedIndex=0;
            for(int i=0;i<Farm.slots.Length;i++)
                if(Farm.slots[i].Stage(gardenBook)==4){bedIndex=i;break;}
            sound.Play(Cue.Tap);
        }
        void InspectGarden(bool on)
        {
            gardenInspect=on;
            traveller.gameObject.SetActive(!on);
            footRing.gameObject.SetActive(!on);
            if(on)
            {
                gardenOrbit=-12;
                GardenCamera();
            }
            else VillageCamera();
        }

        void GardenCamera()
        {
            var mouse=Mouse.current;
            if(mouse!=null && VillageLook && Time.frameCount>ignoreLookThrough)
                gardenOrbit=Mathf.Repeat(gardenOrbit+mouse.delta.ReadValue().x*.13f*prefs.sensitivity+180,360)-180;
            var rotation=Quaternion.Euler(38,gardenBed.eulerAngles.y+gardenOrbit,0);
            int rows=Farm.slots.Length/3-2;
            var focus=gardenBed.position+up*(.33f+.32f*rows);
            view.transform.SetPositionAndRotation(focus-rotation*forward*(3.87f+rows*.72f),rotation);
            view.fieldOfView=36;
            view.nearClipPlane=1.82f;
            ClearTownView(focus);
        }

        void CloseGarden()
        {
            if(gardenInspect) InspectGarden(false);
            gardenOpen=false;
            if(gardenDirty) SaveAccount();
            sound.Play(Cue.Tap);
        }

        void GardenNotice(string note)
        {
            gardenMessage=note;
            gardenNotice=Time.unscaledTime+3;
        }

        void PlantCrop()
        {
            if(!gardenOpen || saveError || !Farm.Plant(gardenBook,bedIndex,cropChoice,Vault,
                profiles[wallet.lastHero],gardenRng)) return;
            SaveAccount();
            GardenNotice("Посажено   •   "+CropNames[cropChoice]);
            GardenBurst(cropChoice);
            sound.Play(Cue.Build);
        }

        void BuySeed()
        {
            if(!gardenOpen || saveError) return;
            if(!Farm.Buy(gardenBook,wallet,Vault,profiles[wallet.lastHero]))
            {
                GardenNotice(wallet.gold<gardenBook.seedPrice?"Не хватает золота":"На складе нет места");
                return;
            }
            SaveAccount();
            GardenNotice("Семена   +1");
            sound.Play(Cue.Gold);
        }

        void GardenBurst(int species)
        {
            burstTime=Time.unscaledTime;
            burstSlot=bedIndex;
            burstColor=Petals[species];
        }
        void Gather(bool all)
        {
            if(!gardenOpen || saveError) return;
            int n=0,seeds=0,before=Vault.Waiting;
            string label="";
            for(int i=0;i<Farm.slots.Length;i++)
            {
                if(!all && i!=bedIndex) continue;
                var p=Farm.slots[i];
                if(!Farm.Harvest(gardenBook,i,Vault,profiles[wallet.lastHero])) continue;
                if(n==0){bedIndex=i;GardenBurst(p.species);}
                label=CropNames[p.species]+"  ×"+gardenBook.crops[p.species].amount;
                if(p.bonusSeed) seeds++;
                n++;
            }
            if(n==0) return;
            SaveAccount();
            string target=Vault.Waiting>before?"Есть в резерве":"На складе";
            GardenNotice(target+"   •   "+(n==1?label:"Грядок   "+n)+(seeds>0?"   •   Семена  +"+seeds:""));
            sound.Play(Cue.Heal);
        }

        static Vector3 ShelfAnchor(int row)=>new(0,.965f+(row-2)*.635f,.46f+(row-2)*.12f);
        static Vector3 SproutPosition(int i)=>i<6?new Vector3((i%3-1)*.58f,.306f,.33f-i/3*.66f):
            ShelfAnchor(i/3)+right*((i%3-1)*.569f)+up*.021f;
        void AddTier(int row)=>forge.Mount(gardenBed,"OrchardTier",ShelfAnchor(row),Quaternion.identity);
        void AttachGarden(Transform bed)
        {
            gardenBed=bed;
            for(int i=2;i<Farm.slots.Length/3;i++) AddTier(i);
            for(int i=0;i<stalks.Length;i++)
            {
                gardenVisuals[i]=-1;
                stalks[i]=dew[i]=null;
            }
            AnimateGarden();
        }

        void AnimateGarden()
        {
            if(!gardenBed || !gardenBed.gameObject.activeInHierarchy) return;
            float t=Time.time;
            for(int i=0;i<Farm.slots.Length;i++)
            {
                var p=Farm.slots[i];
                int stage=p.Stage(gardenBook),id=p.Empty?-1:5*p.species+stage;
                if(gardenVisuals[i]!=id)
                {
                    if(stalks[i]) Destroy(stalks[i].gameObject);
                    if(dew[i]) Destroy(dew[i].gameObject);
                    gardenVisuals[i]=id;
                    if(p.Empty) continue;
                    var m=forge.Mount(gardenBed,Crop.Model(p.species,stage),SproutPosition(i),Quaternion.identity,i>=6?.404f:.487f);
                    stalks[i]=m.transform;
                    if(stage==4)
                    {
                        m.sharedMaterial=windowGlass;
                        dew[i]=Symbol(gardenBed,m.transform.position,.19f,GardenGlow[p.species],1);
                    }
                }
                if(p.Empty) continue;
                float a=i*2.39f+t*1.93f;
                stalks[i].localRotation=Quaternion.Euler(3*Mathf.Cos(a),i*13-30,4*Mathf.Sin(a));
                if(stage!=4) continue;
                dew[i].localPosition=SproutPosition(i)+new Vector3(.162f*Mathf.Cos(a),.70f+.15f*Mathf.Sin(2*a),.16f*Mathf.Sin(a));
                dew[i].localScale=one*(.12f+.072f*Mathf.Cos(a*2.3f));
                dew[i].rotation=view.transform.rotation;
            }
        }

        void PrepareFloraAtlas()
        {
            if(portraitCamera || floraAtlas && floraAtlas.IsCreated()) return;
            if(!floraAtlas) floraAtlas=new RenderTexture(6*192,5*192,24,RenderTextureFormat.ARGB32)
                {name="Herbarium",filterMode=FilterMode.Bilinear};
            floraAtlas.Create();
            var studio=new GameObject("Garden studio").transform;
            studio.SetParent(transform,false);
            studio.position=up*160;
            for(int i=0;i<6;i++) for(int s=0;s<5;s++)
            {
                var model=forge.Mount(studio,Crop.Model(i,s),zero,Quaternion.Euler(-22,-18,0));
                var size=model.bounds.size;
                model.transform.localScale=one*(1.79f/Mathf.Max(size.x,size.y));
                model.transform.position+=studio.position+new Vector3(2*i-5,4-2*s,0)-model.bounds.center;
                model.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Photograph(studio,floraAtlas,5);
        }

        void FloraIcon(int species,int stage,float x,float y,float size,float alpha=1)
        {
            if(!floraAtlas || !floraAtlas.IsCreated()) return;
            Color old=GUI.color;
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x-size/2,y-size/2,size,size),floraAtlas,
                new Rect(species/6f,(4-stage)/5f,1/6f,.2f),true);
            GUI.color=old;
        }
        void ResourceIcon(LootKind type,float x,float y,float size,float alpha=1)
        {
            if(type>LootKind.Gear) FloraIcon(LootAward.CropIndex(type),4,x+size/2,y+size/2,size,alpha);
            else CacheIcon((int)type,x,y,size,alpha);
        }
    }
}

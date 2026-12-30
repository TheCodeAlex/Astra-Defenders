using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Vector3 Centre=new(180,0,0);
        Vector3 DepotDoor=>InTown(account.village.lots[0].Door)-Centre;
        const int Architect=6;
        const float PlazaScale=1.6f;
        readonly Vector3[] Stops={zero,new(-21,0,9),new(21,0,9),new(-23,0,-6),new(23,0,-6),new(10.2f,0,-6.5f),new(-9.45f,0,-5.06f)};
        static readonly Vector3 AnvilPoint=new(21.54f,0,8.2f);
        static readonly string[] Services={"Портал","Наставница","Кузнец","Рекрутер","Зоолог","Садовник","Строитель"};
        static readonly string[] TownNames={"Врата Астры","Афелия","Брайн","Дрейк","Элисса","Мирон","Торен"};
        readonly Transform[] locals=new Transform[TownNames.Length];
        float azimuth,tilt=25,townZoom=1,stageClip;
        // Carry the current balance across scene loads. Cold starts use the persisted ledger.
        static VillageLedger travelWallet;
        VillageLedger wallet;
        bool inVillage,walking;
        int visiting=-1,client;
        Lesson lesson;
        Vector3 stageCamera;
        Transform traveller,gate,gateLight,footRing;
        Animator walker;
        MeshRenderer gateRenderer;
        Material gateStone,gateVeil;

        void EnterVillage()
        {
            if(inVillage) return;
            inVillage=true;
            ignoreLookThrough=Time.frameCount+1;
            stageCamera=view.transform.position;
            stageClip=view.nearClipPlane;
            void Building(string key,float x,float z,float yaw=0)
            {
                var art=forge.Mount(transform,"Haven"+key,Centre+right*x+forward*z,Quaternion.Euler(0,yaw,0));
                if(key is "Square" or "Pines" or "Garlands") art.transform.localScale=new Vector3(PlazaScale,1,PlazaScale);
                if(key is not ("Square" or "Anvil" or "Garlands" or "Pines")) scenery.Add(art);
                if(key is "Smith" or "School" or "Garden" or "Hall" or "Inn" or "Garlands")
                    LightFacade(art,key=="Garlands");
            }
            Building("Square",0,0);
            Building("Pines",0,0);
            Building("Garlands",0,0);
            Pollen(Centre);
            Building("School",-24.65f,14.4f,-30);
            Building("Smith",24.65f,14.4f,30);
            Building("Inn",0,22.2f);
            Building("Hall",-30,-6.2f,-72);
            Building("Garden",30,-6.2f,72);
            blueprints=Resources.Load<BuildingCatalog>("BuildingCatalog");
            ResidentialRows();
            PlaceGardener();
            PlaceArchitect();
            DrawLots();
            Building("Anvil",AnvilPoint.x,AnvilPoint.z);
            LightSquare();
            mill=forge.Mount(transform,"HavenWindmill",Centre+new Vector3(0,4.78f,18.78f),Quaternion.identity).transform;
            gateRenderer=forge.Mount(transform,"HavenGate",Centre,Quaternion.identity);
            gate=gateRenderer.transform;
            sightShader=Resources.Load<Shader>("Sightline");
            gateStone=gateRenderer.sharedMaterial;
            gateVeil=SightMaterial(gateStone);
            gateLight=Symbol(gate,Centre+up*2.59f,2.38f,5,5);
            gateLight.rotation=Quaternion.identity;
            Symbol(gate,Centre+up*.528f,2.13f,5,4);
            var glow=gate.gameObject.AddComponent<Light>();
            glow.type=LightType.Point;
            glow.color=Mint;glow.range=5;glow.intensity=2.2f;
            PopulateTown();
            footRing=Symbol(transform,Centre,.91f,5,4);
            RefreshTraveller();
            StartVillageDay();
            VillageCamera();
        }

        Transform Villager(int id,Vector3 position,Quaternion rotation)
        {
            var actor=Instantiate(champions[id],position,rotation);
            actor.SetActive(true);
            return actor.transform;
        }

        void RefreshTraveller()
        {
            var p=traveller?traveller.position:Centre+back*9.7f;
            var q=traveller?traveller.rotation:Quaternion.identity;
            if(traveller) Destroy(traveller.gameObject);
            traveller=Villager(wallet.lastHero,p,q);
            traveller.name="Traveller";
            walker=traveller.GetComponentInChildren<Animator>();
            walking=false;
        }

        void StageCamera()
        {
            view.transform.SetPositionAndRotation(stageCamera,Quaternion.Euler(1.5f,0,0));
            view.nearClipPlane=stageClip;
            view.fieldOfView=49;
            ApplyLighting(Place.Stage);
        }

        void VillageCamera()
        {
            Vector3 p=traveller.position;
            footRing.position=p+up*.055f;
            var orbit=Quaternion.Euler(tilt,azimuth,0);
            view.transform.SetPositionAndRotation(p+up*2.7f-orbit*forward*(11.7f*townZoom),orbit);
            // Keep trees and rooftops directly behind the player out of the foreground.
            float angle=tilt*Mathf.Deg2Rad;
            float groundDepth=view.transform.position.y/(Mathf.Sin(angle)+Mathf.Tan(26*Mathf.Deg2Rad)*Mathf.Cos(angle));
            view.nearClipPlane=Mathf.Min(7.65f*townZoom,.93f*groundDepth);
            view.fieldOfView=52;
            ApplyLighting(Place.Village);
            ClearTownView(p+up*1.35f);
        }

        // Only capture the mouse when walking or inspecting a bed. Menu buttons need a pointer.
        bool VillageLook=>inVillage && !choosingHero && visiting<0 && workshop<0 && !Configuring &&
            !yardOpen && !bagsOpen && !treasury && (!gardenOpen || gardenInspect) &&
            Keyboard.current?.altKey.isPressed!=true && (isolated || Application.isFocused);
        int ignoreLookThrough;

        void ReadOrbit(Keyboard key)
        {
            var mouse=Mouse.current;
            if(mouse!=null && VillageLook && Time.frameCount>ignoreLookThrough)
            {
                var delta=mouse.delta.ReadValue()*prefs.sensitivity;
                azimuth+=delta.x*.13f;
                tilt=Mathf.Clamp(tilt-delta.y*.11f,15,54);
                townZoom=Mathf.Clamp(townZoom-.09f*Mathf.Clamp(mouse.scroll.ReadValue().y,-1,1),.69f,1.8f);
            }
            if(key!=null && key.homeKey.wasPressedThisFrame){azimuth=0;tilt=25;townZoom=1;}
            azimuth=Mathf.Repeat(azimuth,360);
        }

        void PortalCamera()
        {
            StageCamera();
            view.transform.position+=right*champions[choice].transform.position.x;
            view.transform.rotation=Quaternion.Euler(4.5f,0,0);
            view.fieldOfView=44;
            for(int i=0;i<champions.Length;i++) champions[i].SetActive(i==choice);
        }

        int NearStop()
        {
            var p=traveller.position-Centre;
            int best=p.sqrMagnitude<=3.7f*3.7f?0:-1;
            float distance=2.55f*2.55f;
            for(int i=1;i<Stops.Length;i++)
            {
                float d=(Stops[i]-p).sqrMagnitude;
                if(d>distance) continue;
                best=i;
                distance=d;
            }
            if(best!=-1) return best;
            if((p-DepotDoor).sqrMagnitude<(account.village.lots[0].Original?7.84f:2.56f)) return Stops.Length;
            foreach(var lot in account.village.lots)
                if(lot.kind==YardKind.Workshop && (p-(InTown(lot.Door)-Centre)).sqrMagnitude<2.56f) return Stops.Length+1;
            if(gardenBed && (p-(gardenBed.position-Centre)).sqrMagnitude<7.84f) return Stops.Length+2;
            return -1;
        }

        void Interact()
        {
            int stop=NearStop();
            if(stop<0) return;
            if(stop==Architect){OpenYard();return;}
            if(stop==Stops.Length){OpenBags(wallet.lastHero,1);return;}
            if(stop==Stops.Length+1){choice=wallet.lastHero;OpenTreasury();return;}
            if(stop==Stops.Length+2){OpenGarden();return;}
            sound.Play(Cue.Tap);
            if(stop==0)
            {
                choosingHero=true;
                selectedStage=chapter.Frontier(account.progress);
                ShowHero(choice);
                PortalCamera();
            }
            else
            {
                visiting=stop;
                lesson=stop==2?Lesson.Armor:Lesson.Power;
                client=wallet.lastHero;
                if(stop==1) OpenAcademy(client);
                if(stop==3) OpenRecruitment();
                if(stop==4) OpenSanctuary();
                if(stop==5) OpenNursery();
                if(stop==2)
                {
                    smithMastery=false;
                    RebuildSmith(null);
                }
            }
        }

        void LeavePortal()
        {
            PreviewPose(-1);
            choosingHero=false;
            choice=wallet.lastHero;map=wallet.lastMap;
            RefreshTraveller();
            VillageCamera();
        }

        Vector3 ConstrainVillage(Vector3 v)
        {
            // Cut the corners of the square around the shopfronts.
            v=VillageLayout.ClampToSquare(v);
            void Avoid(Vector3 point,float radius)
            {
                Vector3 delta=v-point;
                if(delta.sqrMagnitude<radius*radius) v=point+(delta==zero?back:delta.normalized)*radius;
            }
            Avoid(zero,2.88f);
            for(int i=1;i<Stops.Length;i++) Avoid(Stops[i],1.08f);
            Avoid(AnvilPoint,.92f);
            float sign=Mathf.Sign(v.x);
            Avoid(new Vector3(Brazier.x*sign,0,Brazier.z),.96f);
            foreach(var peg in Posts) Avoid(new Vector3(peg.x*sign,0,peg.y),.52f);
            return VillageLayout.ClampToSquare(AvoidLots(AvoidStalls(v)));
        }
        static readonly Vector2[] Posts={new(5.04f,-19.6f),new(13.008f,-19.6f),new(5.04f,13.36f),new(13.008f,13.36f)};

        void VillageTick(Keyboard key)
        {
            if(yardOpen){YardTick(key);return;}
            if(!choosingHero && visiting<0 && key!=null && key.gKey.wasPressedThisFrame){OpenGarden();return;}
            if(!choosingHero && visiting<0 && key!=null && key.bKey.wasPressedThisFrame){OpenYard();return;}
            if(key!=null && key.iKey.wasPressedThisFrame && visiting<0)
            {OpenBags(choosingHero?choice:wallet.lastHero,0);return;}
            if(key!=null && key.escapeKey.wasPressedThisFrame)
            {
                if(choosingHero) LeavePortal();
                else if(visiting==3) LeaveRecruitment();
                else visiting=visiting<0?0:-1;
                return;
            }
            if(choosingHero || visiting>=0) return;
            float dt=Time.deltaTime;
            ReadOrbit(key);
            var v=zero;
            if(key!=null)
            {
                if(key.wKey.isPressed || key.upArrowKey.isPressed) v+=forward;
                if(key.sKey.isPressed || key.downArrowKey.isPressed) v+=back;
                if(key.aKey.isPressed || key.leftArrowKey.isPressed) v+=left;
                if(key.dKey.isPressed || key.rightArrowKey.isPressed) v+=right;
            }
            v=Quaternion.Euler(0,azimuth,0)*v;
            if(v!=zero)
            {
                traveller.rotation=Quaternion.RotateTowards(traveller.rotation,Quaternion.LookRotation(v),720*dt);
                traveller.position=Centre+ConstrainVillage(traveller.position-Centre+v.normalized*(6.65f*dt*(1+profiles[wallet.lastHero].PetEffect(Favorite.Kit))));
            }
            bool moving=v!=zero && !(key!=null && key.eKey.wasPressedThisFrame);
            if(moving!=walking)
            {
                walking=moving;
                walker.SetBool("Move",moving);
                walker.CrossFadeInFixedTime(moving?"Run":"Idle",.13f,0,0);
            }
            VillageCamera();
            if(key!=null && key.eKey.wasPressedThisFrame) Interact();
        }

        bool Purchase()
        {
            if(visiting<1 || visiting>3) return false;
            var p=profiles[client];
            if(visiting==3) return Enlist(false,0);
            if(!wallet.Improve(p,lesson)) return false;
            SaveAccount();
            Celebrate();
            return true;
        }

        bool ChooseFavorite(Favorite next)
        {
            if(visiting!=4 || saveError || !wallet.Choose(next)) return false;
            petCard=next;
            petCheer=Time.unscaledTime;
            SyncPet();
            SaveAccount();
            Celebrate();
            return true;
        }
    }
}

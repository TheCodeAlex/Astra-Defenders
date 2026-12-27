using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Vector3 Centre=new(180,0,0);
        static readonly Vector3[] Stops={zero,new(-8.4f,0,4),new(8.4f,0,4),new(-8.4f,0,-5.7f),new(8.4f,0,-5.7f)};
        static readonly string[] Services={"Портал","Наставница","Кузнец","Рекрутер","Зоолог"};
        static readonly string[] TownNames={"Врата Астры","Афелия","Брайн","Дрейк","Элисса"};
        readonly Transform[] locals=new Transform[Stops.Length];
        float azimuth,tilt=25,townZoom=1,stageClip;
        // Carry the current balance across scene loads. Cold starts use the persisted ledger.
        static VillageLedger travelWallet;
        VillageLedger wallet;
        bool inVillage,walking;
        int visiting=-1,client;
        Lesson lesson;
        Vector3 stage;
        Transform traveller,gate,gateLight,footRing;
        Animator walker;
        MeshRenderer gateRenderer;
        Material gateStone,gateVeil;

        void EnterVillage()
        {
            if(inVillage) return;
            inVillage=true;
            stage=view.transform.position;
            stageClip=view.nearClipPlane;
            void Building(string key,float x,float z,float yaw=0)
            {
                var art=forge.Mount(transform,"Haven"+key,Centre+right*x+forward*z,Quaternion.Euler(0,yaw,0));
                if(key is not ("Square" or "Anvil" or "Garlands" or "Pines")) scenery.Add(art);
            }
            Building("Square",0,0);
            Building("Pines",0,0);
            Building("Garlands",0,0);
            Pollen(Centre);
            Building("School",-11.6f,8.85f,-30);
            Building("Smith",11.6f,8.85f,30);
            Building("Inn",0,15);
            Building("Hall",-14,-4.75f,-72);
            Building("Garden",14,-4.75f,72);
            Building("Anvil",8.94f,3.2f);
            mill=forge.Mount(transform,"HavenWindmill",Centre+new Vector3(0,4.78f,11.58f),Quaternion.identity).transform;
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
            var p=traveller?traveller.position:Centre+back*7.6f;
            var q=traveller?traveller.rotation:Quaternion.identity;
            if(traveller) Destroy(traveller.gameObject);
            traveller=Villager(wallet.lastHero,p,q);
            traveller.name="Traveller";
            walker=traveller.GetComponentInChildren<Animator>();
            walking=false;
        }

        void StageCamera()
        {
            view.transform.SetPositionAndRotation(stage,Quaternion.Euler(1.5f,0,0));
            view.nearClipPlane=stageClip;
            view.fieldOfView=49;
            RenderSettings.fogStartDistance=5;
            RenderSettings.fogEndDistance=31;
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
            RenderSettings.fogStartDistance=19;
            RenderSettings.fogEndDistance=45;
            ClearTownView(p+up*1.35f);
        }

        void ReadOrbit(Keyboard key,float dt)
        {
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                if(mouse.rightButton.isPressed)
                {
                    Vector2 drag=mouse.delta.ReadValue()*(.18f*prefs.sensitivity);
                    azimuth+=drag.x;
                    tilt=Mathf.Clamp(tilt-drag.y,15,54);
                }
                townZoom=Mathf.Clamp(townZoom-.09f*Mathf.Clamp(mouse.scroll.ReadValue().y,-1,1),.69f,1.46f);
            }
            if(key!=null)
            {
                if(key.qKey.isPressed) azimuth-=95*dt;
                if(key.rKey.isPressed) azimuth+=95*dt;
                if(key.homeKey.wasPressedThisFrame){azimuth=0;tilt=25;townZoom=1;}
            }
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
            return best;
        }

        void Interact()
        {
            int stop=NearStop();
            if(stop<0) return;
            sound.Play(Cue.Tap);
            if(stop==0)
            {
                choosingHero=true;
                ShowHero(choice);
                PortalCamera();
            }
            else
            {
                visiting=stop;
                lesson=stop==2?Lesson.Armor:Lesson.Power;
                client=wallet.lastHero;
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

        static Vector3 ConstrainVillage(Vector3 v)
        {
            // Cut the corners of the square around the shopfronts.
            v.z=Mathf.Clamp(v.z,-11.65f,10.64f);
            float width=Mathf.Min(9.92f,15.28f-v.z,19.65f+v.z);
            v.x=Mathf.Clamp(v.x,-width,width);
            void Avoid(Vector3 point,float radius)
            {
                Vector3 delta=v-point;
                if(delta.sqrMagnitude<radius*radius) v=point+(delta==zero?back:delta.normalized)*radius;
            }
            Avoid(zero,2.88f);
            for(int i=1;i<Stops.Length;i++) Avoid(Stops[i],1.08f);
            Avoid(new Vector3(8.94f,0,3.2f),.92f);
            float sign=Mathf.Sign(v.x);
            foreach(var peg in Posts) Avoid(new Vector3(peg.x*sign,0,peg.y),.52f);
            Avoid(new Vector3(6*sign,0,11),.82f);
            return v;
        }
        static readonly Vector2[] Posts={new(3.15f,-12.25f),new(8.13f,-12.25f),new(3.15f,8.35f),new(8.13f,8.35f)};

        void VillageTick(Keyboard key)
        {
            if(key!=null && key.escapeKey.wasPressedThisFrame)
            {
                if(choosingHero) LeavePortal();
                else visiting=visiting<0?0:-1;
                return;
            }
            if(choosingHero || visiting>=0) return;
            float dt=Time.deltaTime;
            ReadOrbit(key,dt);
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
                traveller.position=Centre+ConstrainVillage(traveller.position-Centre+v.normalized*(5.6f*dt*(wallet.favorite==Favorite.Kit?1.1f:1)));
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
            if(!(visiting==3?wallet.Hire():wallet.Improve(p,lesson))) return false;
            if(!isolated)
            {
                if(visiting!=3) p.Save(HeroProfile.Key(client));
                wallet.Save();
            }
            Celebrate();
            return true;
        }

        bool ChooseFavorite(Favorite next)
        {
            if(visiting!=4 || !wallet.Choose(next)) return false;
            foreach(var p in profiles) p.favorite=next;
            if(!isolated) wallet.Save();
            Celebrate();
            return true;
        }
    }
}

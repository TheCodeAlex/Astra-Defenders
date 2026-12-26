using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Vector3 Centre=new(180,0,0);
        static readonly Vector3[] Stops={zero,new(-5.65f,0,.4f),new(5.65f,0,.4f),new(-2.51f,0,-4.03f)};
        static readonly string[] Services={"Портал","Наставница","Кузнец","Наёмница"};
        static readonly int[] Residents={0,1,2,3};
        readonly Transform[] locals=new Transform[4];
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
            void Building(string key,float x,float z,float yaw=0)
                =>forge.Mount(transform,"Haven"+key,Centre+right*x+forward*z,Quaternion.Euler(0,yaw,0));
            Building("Square",0,0);
            Building("Pines",0,0);
            Pollen(Centre);
            Building("School",-8.5f,5.1f,-24.64f);
            Building("Smith",8.5f,5.1f,24.64f);
            Building("Inn",0,12);
            Building("Inn",-13,-3,-67);
            Building("School",13,-3,67);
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
            for(int i=1;i<4;i++)
            {
                var place=Centre+Stops[i];
                locals[i]=Villager(Residents[i],place,Quaternion.LookRotation(back-Stops[i].normalized*.55f));
                locals[i].name=Services[i];
                Symbol(transform,place+up*.05f,.89f,i==1?2:i==2?4:5,4);
            }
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
            view.fieldOfView=49;
            RenderSettings.fogStartDistance=5;
            RenderSettings.fogEndDistance=31;
        }

        void VillageCamera()
        {
            var p=traveller.position;
            footRing.position=p+up*.055f;
            view.transform.SetPositionAndRotation(p+new Vector3(0,6.55f,-9.6f),Quaternion.Euler(24,0,0));
            view.fieldOfView=52;
            RenderSettings.fogStartDistance=15;
            RenderSettings.fogEndDistance=38;
            // Keep the walkable northern side visible when the gate is between camera and player.
            bool behind=p.z>.58f && Mathf.Abs(p.x-Centre.x)<3.6f;
            if(gateLight.gameObject.activeSelf==behind) gateRenderer.sharedMaterial=behind?gateVeil:gateStone;
            gateLight.gameObject.SetActive(!behind);
            if(behind) gateVeil.SetVector(FocusPoint,p+up*1.35f);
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
                if(d>distance || (i==3 && d>2.2f*2.2f)) continue;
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
            v.x=Mathf.Clamp(v.x,-6.8f,6.8f);
            v.z=Mathf.Clamp(v.z,-9,7.3f);
            float width=Mathf.Lerp(4.06f,6.8f,Mathf.InverseLerp(-5.3f,-2.62f,v.z));
            if(v.z>1.3f) width=Mathf.Lerp(6.8f,3.54f,Mathf.InverseLerp(1.3f,3.4f,v.z));
            v.x=Mathf.Clamp(v.x,-width,width);
            if(v.sqrMagnitude<2.8f*2.8f) v=(v==zero?back:v.normalized)*2.8f;
            for(int i=1;i<Stops.Length;i++)
            {
                var delta=v-Stops[i];
                if(delta.sqrMagnitude<1) v=Stops[i]+(delta==zero?back:delta.normalized);
            }
            // Counters stand just inside the fence.
            if(v.z< -2.63f && Mathf.Abs(v.x)>4.85f) v.x=Mathf.Sign(v.x)*4.85f;
            return v;
        }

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
            var v=zero;
            if(key!=null)
            {
                if(key.wKey.isPressed || key.upArrowKey.isPressed) v+=forward;
                if(key.sKey.isPressed || key.downArrowKey.isPressed) v+=back;
                if(key.aKey.isPressed || key.leftArrowKey.isPressed) v+=left;
                if(key.dKey.isPressed || key.rightArrowKey.isPressed) v+=right;
            }
            if(v!=zero)
            {
                traveller.rotation=Quaternion.RotateTowards(traveller.rotation,Quaternion.LookRotation(v),720*dt);
                traveller.position=Centre+ConstrainVillage(traveller.position-Centre+v.normalized*(5.6f*dt));
            }
            bool moving=v!=zero && !(key!=null && key.eKey.wasPressedThisFrame);
            if(moving!=walking)
            {
                walking=moving;
                walker.SetBool("Move",moving);
                walker.CrossFadeInFixedTime(moving?"Run":"Idle",.13f,0,0);
            }
            for(int i=1;i<locals.Length;i++)
            {
                var delta=traveller.position-locals[i].position;
                var dir=delta.sqrMagnitude<13?delta:back-Stops[i].normalized*.55f;
                locals[i].rotation=Quaternion.RotateTowards(locals[i].rotation,Quaternion.LookRotation(dir),dt*185);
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
            return true;
        }
    }
}

using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] ResidentMeshes={"","Aphelia","Brian","Drake","Elissa"};
        static readonly float[] Fronts={0,-24,0,-66,66};
        static readonly int[] GuildTints={5,2,0,4,5};
        readonly Transform[] heads=new Transform[5],mainArms=new Transform[5],offArms=new Transform[5];
        readonly List<MeshRenderer> scenery=new();
        readonly Transform[] motes=new Transform[20];
        Transform mill,flare;
        Light forgeGlow;
        float impactAt,nextHammer,celebrated=-10;
        bool talking;

        void PopulateTown()
        {
            for(int i=1;i<locals.Length;i++)
            {
                var place=Centre+Stops[i];
                var root=locals[i]=new GameObject(TownNames[i]).transform;
                root.SetParent(transform,false);
                root.SetPositionAndRotation(place,Quaternion.Euler(0,Fronts[i],0));
                Transform Part(string key,Vector3 socket)=>forge.Mount(root,ResidentMeshes[i]+key,socket,Quaternion.identity).transform;
                Part("Coat",zero);
                heads[i]=Part("Head",up*1.55f);
                float shoulder=i==2?.539f:i==3?.469f:.42f;
                mainArms[i]=Part("Right",right*shoulder+up*1.41f);
                offArms[i]=Part("Left",left*shoulder+up*1.41f);
                Symbol(root,place+up*.055f,1.11f,GuildTints[i],4);
            }
            flare=Symbol(transform,Centre+new Vector3(8.94f,1.23f,3.2f),.52f,0,1);
            forgeGlow=flare.gameObject.AddComponent<Light>();
            forgeGlow.type=LightType.Point;
            forgeGlow.color=new Color(1,.38f,.085f);
            forgeGlow.range=3.6f;
            forgeGlow.shadows=LightShadows.None;
            for(int j=0;j<motes.Length;j++)
                motes[j]=Symbol(transform,Centre,.094f,j<8?4:j<14?2:5,1);
        }

        void ClearTownView(Vector3 focus)
        {
            var eye=view.transform.position;
            var ray=new Ray(eye,focus-eye);
            float length=Distance(eye,focus);
            bool Blocks(Renderer r,float padding)
            {
                var b=r.bounds;
                b.Expand(padding);
                return b.IntersectRay(ray,out float d) && d<length-.5f;
            }
            bool covered=Blocks(gateRenderer,1.5f);
            if(gateLight.gameObject.activeSelf==covered)
            {
                gateRenderer.sharedMaterial=covered?gateVeil:gateStone;
                gateLight.gameObject.SetActive(!covered);
            }
            gateVeil.SetVector(FocusPoint,focus);
            foreach(var r in scenery)
            {
                // The four shopfronts share a material but are independent occluders.
                // Keep the entire backdrop opaque in the service close-ups.
                r.forceRenderingOff=visiting<=0 && Blocks(r,.85f);
            }
            mill.gameObject.SetActive(!Blocks(mill.GetComponent<Renderer>(),1));
        }

        void Celebrate()
        {
            celebrated=Time.unscaledTime;
            sound.Play(Cue.Tap);
        }

        void AnimateTown()
        {
            if(choosingHero || workshop>=0) return;
            float t=Time.unscaledTime;
            mill.Rotate(0,0,-16*Time.unscaledDeltaTime);
            // The dialogue camera places the resident beside the service sheet.
            if(visiting>0)
            {
                var actor=locals[visiting];
                view.transform.SetPositionAndRotation(actor.TransformPoint(1.69f,2.01f,-4.72f),
                    actor.rotation*Quaternion.Euler(7.5f,0,0));
                view.nearClipPlane=stageClip;
                view.fieldOfView=43;
                ClearTownView(actor.position+up*1.4f);
                if(!talking)
                {
                    traveller.gameObject.SetActive(false);
                    footRing.gameObject.SetActive(false);
                    talking=true;
                    celebrated=-10;
                }
            }
            else if(talking)
            {
                traveller.gameObject.SetActive(true);
                footRing.gameObject.SetActive(true);
                talking=false;
                VillageCamera();
            }

            for(int i=1;i<locals.Length;i++)
            {
                var actor=locals[i];
                bool engaged=visiting==i;
                var dir=actor.InverseTransformPoint(traveller.position);
                float turn=engaged?-14:dir.sqrMagnitude<17?Mathf.Clamp(Mathf.Atan2(-dir.x,-dir.z)*Mathf.Rad2Deg,-46,46):9*Mathf.Sin(t*.94f+i);
                float breath=Mathf.Sin(t*2.7f+i);
                float nod=engaged?3*breath:i==2?-16:i==3?-10:5*breath;
                float age=t-celebrated;
                if(engaged && age<.68f) nod-=17*Mathf.Sin(age*9.2f);
                heads[i].localRotation=Quaternion.Slerp(heads[i].localRotation,Quaternion.Euler(nod,turn,breath*2),9*Time.unscaledDeltaTime);
                heads[i].localPosition=up*(1.55f+.016f*breath);
                float arm=8+breath*3,other=10-breath*4;
                switch(i)
                {
                    case 1:
                        arm=11+4*breath;other=38+11*Mathf.Sin(t*1.35f);
                        break;
                    case 2:
                        // Fast downswing, short contact and a slower recovery.
                        float phase=Mathf.Repeat(t,2.16f);
                        arm=phase<.26f?Mathf.SmoothStep(108,20,phase/.26f):Mathf.SmoothStep(20,108,(phase-.48f)/1.07f);
                        if(phase>=.245f && phase<.54f && t>=nextHammer){impactAt=t;nextHammer=t+1.4f;}
                        break;
                    case 3:
                        arm=46+6*breath;
                        float salute=Mathf.Clamp01(2.7f-3*Mathf.Abs(Mathf.Repeat(t,5)-2));
                        other+=119*salute;
                        break;
                    case 4:
                        arm=23+17*Mathf.Sin(t*1.7f);other=11+breath*3;
                        break;
                }
                mainArms[i].localRotation=Quaternion.Euler(arm,0,i==2?0:i==1?-8:4+2*breath);
                offArms[i].localRotation=Quaternion.Euler(other,0,-5);
            }
            float pulse=Mathf.Clamp01(1-(t-impactAt)*3.3f);
            forgeGlow.enabled=activeQuality>0;
            forgeGlow.intensity=.62f+4.8f*pulse*pulse;
            flare.rotation=view.transform.rotation;
            flare.localScale=one*(.14f+pulse*.57f);
            for(int i=0;i<motes.Length;i++)
            {
                float a=i*2.4f+t;
                float cycle=Mathf.Repeat(i*.372f+t*.47f,1);
                var m=motes[i];
                Vector3 pos;
                if(i<8)
                {
                    cycle=Mathf.Clamp01((t-impactAt)*1.95f);
                    var arc=new Vector3(Mathf.Sin(a)*.67f,(1-cycle)*3.2f,Mathf.Cos(a)*.62f);
                    pos=flare.position+arc*cycle;
                }
                else
                {
                    int id=i<14?1:4;
                    pos=locals[id].position+new Vector3(Mathf.Cos(a)*.87f,cycle*2.67f,-.5f+Mathf.Sin(a)*.52f);
                }
                if(visiting>0 && t-celebrated<.87f)
                {
                    cycle=(t-celebrated)/.87f;
                    pos=locals[visiting].position+new Vector3(Mathf.Cos(a)*1.12f,cycle*2.94f,Mathf.Sin(a)*.87f);
                }
                m.SetPositionAndRotation(pos,view.transform.rotation);
                m.localScale=one*(.12f*Mathf.Sin(Mathf.PI*cycle));
            }
        }
    }
}

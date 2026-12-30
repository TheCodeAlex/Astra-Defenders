using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        VillageCycle clock;
        float dusk,nextVillageSave;
        readonly Transform[] flies=new Transform[37];
        AudioSource meadow,crickets;
        bool testingClock;
        static readonly string[] Periods={"УТРО","ДЕНЬ","ВЕЧЕР","НОЧЬ"};

        void StartVillageDay()
        {
            clock=Resources.Load<VillageCycle>("VillageCycle");
            if(!(account.villageHour>=0 && account.villageHour<24)) account.villageHour=8;
            nextVillageSave=Time.unscaledTime+45;
            StartMarket();
            meadow=Pasture(false);
            crickets=Pasture(true);
            for(int i=0;i<flies.Length;i++) flies[i]=Symbol(transform,Centre,.085f,i%4==0?5:4,1);
        }

        // Two quiet, non-synchronous loops. Envelope endpoints are zero at the seams.
        AudioSource Pasture(bool night)
        {
            const int rate=22050;
            var samples=new float[(night?17:23)*rate];
            var random=new System.Random(night?37:11);
            float wind=0;
            for(int i=0;i<samples.Length;i++)
            {
                wind=.978f*wind+.022f*((float)random.NextDouble()*2-1);
                samples[i]=wind*Mathf.Sin(Mathf.PI*i/samples.Length)*.5f;
            }
            int groups=night?13:6;
            for(int g=0;g<groups;g++)
            {
                int start=(int)((g+.19f*random.NextDouble())*(samples.Length-rate)/groups);
                int count=night?5:3, length=night?910:3250;
                for(int p=0;p<count;p++)
                {
                    float hz=(night?3400:1540)+random.Next(240)+p*(night?0:161);
                    for(int i=0;i<length;i++)
                    {
                        float x=(float)i/length,t=(float)i/rate;
                        float env=Mathf.Sin(Mathf.PI*x);
                        samples[start+p*(length+810)+i]+=(night?.14f:.21f)*env*env*
                            Mathf.Sin(2*Mathf.PI*t*(hz+(night?36:630)*x*(1-x)));
                    }
                }
            }
            var src=gameObject.AddComponent<AudioSource>();
            src.clip=AudioClip.Create(night?"Дол • сверчки":"Дол • птицы",samples.Length,1,rate,false);
            src.clip.SetData(samples,0);
            src.spatialBlend=0;
            src.playOnAwake=false;
            src.volume=0;
            src.loop=true;
            src.Play();
            return src;
        }

        void TickVillageDay()
        {
            if(!clock) return;
            float dt=Time.deltaTime;
            bool live=!yardOpen && !choosingHero && visiting<0 && workshop<0 && !bagsOpen && !Configuring && !treasury;
            if(live && !testingClock)
            {
                GrowGarden(dt);
                float last=account.villageHour;
                account.villageHour=clock.Advance(last,dt);
                if(last>account.villageHour) account.villageDays++;
                MoveMarket(dt);
                if(Time.unscaledTime>=nextVillageSave && !isolated && !saveError)
                {
                    nextVillageSave=Time.unscaledTime+45;
                    SaveAccount();
                }
            }
            float volume=activePlace==Place.Village?prefs.master*prefs.effects*(live?.46f:.18f):0;
            meadow.volume=Mathf.MoveTowards(meadow.volume,volume*(1-dusk),dt);
            crickets.volume=Mathf.MoveTowards(crickets.volume,volume*dusk,dt);
            if(activePlace!=Place.Village) return;
            LightVillage();
            YardLights();
            AnimateGarden();
            AnimateMarket(dt);
            float t=Time.time;
            for(int i=0;i<flies.Length;i++)
            {
                var m=flies[i];
                bool on=dusk>.03f && i<flies.Length*ParticleDensity;
                if(m.gameObject.activeSelf!=on) m.gameObject.SetActive(on);
                if(!on) continue;
                float a=i*2.39996f+t*.05f,r=4+i%7;
                float pulse=Mathf.Max(0,Mathf.Sin(t*(1.4f+i%4*.25f)+i*4.11f));
                var p=new Vector3(r*Mathf.Cos(a)+.43f*Mathf.Sin(i+t),1.2f+.8f*Mathf.Sin(2.5f*i+t*.7f),r*Mathf.Sin(a));
                m.SetPositionAndRotation(Centre+p,view.transform.rotation);
                m.localScale=one*(dusk*(.065f+pulse*.21f));
            }
        }

        void LightVillage()
        {
            float h=account.villageHour;
            dusk=VillageCycle.Lamps(h);
            float day=Mathf.SmoothStep(0,1,Mathf.Min(Mathf.InverseLerp(6,10,h),Mathf.InverseLerp(18.5f,15,h)));
            float evening=Mathf.SmoothStep(0,1,Mathf.Min(Mathf.InverseLerp(14,18,h),Mathf.InverseLerp(21,19,h)));
            float dark=Mathf.SmoothStep(0,1,Mathf.Max(Mathf.InverseLerp(18,21,h),Mathf.InverseLerp(7,4.5f,h)));
            Color Shade(uint morning,uint noon,uint gold,uint night)
            {
                Color C(uint v)=>new Color32((byte)(v>>16),(byte)(v>>8),(byte)v,255);
                return Color.Lerp(Color.Lerp(Color.Lerp(C(morning),C(noon),day),C(gold),evening),C(night),dark);
            }
            RenderSettings.ambientSkyColor=Shade(0xe4c6cc,0xaedafe,0xf5a787,0x758ddd);
            RenderSettings.ambientEquatorColor=Shade(0x9b8698,0x9da2a0,0xbe7793,0x525b94);
            RenderSettings.ambientGroundColor=Shade(0x695062,0x68544e,0x693853,0x2a305e);
            RenderSettings.fogColor=view.backgroundColor=Shade(0xe8c5a9,0x99ccd4,0xe68c7f,0x202957);
            RenderSettings.fogStartDistance=yardOpen?50:12+day*6;
            RenderSettings.fogEndDistance=yardOpen?90:38+day*16-dark*4;
            var sun=RenderSettings.sun;
            if(sun)
            {
                sun.transform.rotation=Quaternion.Euler(22+day*35+dark*14,h*15-180,0);
                sun.color=Shade(0xffc898,0xffefcf,0xff9348,0x94bbff);
                sun.intensity=1.48f+day*.18f-dark*.87f;
                sun.shadowStrength=.83f-dark*.24f;
            }
            windowGlass.SetColor("_EmissionColor",Color.white*(.09f+dusk*(activeQuality>=2?2.36f:1.55f)));
            glare.intensity.Override(activeQuality>=2?.15f+dusk*.20f:0);
            grade.saturation.Override(5+evening*7);
        }

        void VillageClockUI()
        {
            int min=(int)(account.villageHour*60);
            var period=VillageCycle.Period(account.villageHour);
            Color tint=period==DayPeriod.Night?Lilac:period==DayPeriod.Day?Mint:Gold;
            Frame(24,96,248,48,Brass);
            float x=47,y=120;
            Diamond(x,y,14,tint);
            if(period==DayPeriod.Night) Diamond(x+4,y-4,12,Ink);
            else for(int i=0;i<4;i++) Diamond(x+12*Mathf.Cos(i*1.57f),y+12*Mathf.Sin(i*1.57f),4,tint);
            Text(71,103,104,Periods[(int)period],16,tint);
            Text(177,102,83,$"{min/60:00}:{min%60:00}",18,Paper,true);
            Panel(34,136,228,2,Ocean);
            Panel(34,136,228*account.villageHour/24,2,tint);
            Citizen nearest=null;
            float distance=7.8f;
            if(people!=null) foreach(var c in people)
            {
                float d=(c.root.position-traveller.position).sqrMagnitude;
                if(!c.root.gameObject.activeSelf || d>=distance) continue;
                distance=d;nearest=c;
            }
            if(nearest==null) return;
            int id=nearest.id;
            int y0=gardenBed?205:150;
            Panel(24,y0,248,61,HudGlass);
            Text(35,y0+1,230,FolkNames[id]+"   •   "+Jobs[id],14,Paper,true);
            Text(35,y0+27,230,Doing[(int)nearest.action],14,Mint,true);
        }

        void ReleaseVillageDay()
        {
            if(townFloor.valid) townFloor.Remove();
            if(townMesh) Destroy(townMesh);
            if(meadow) Destroy(meadow.clip);
            if(crickets) Destroy(crickets.clip);
        }
    }
}

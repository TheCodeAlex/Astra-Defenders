using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static bool nightReturn;
        IEnumerator MarketProbe()
        {
            if(!isolated || !menu || saveError){Application.Quit(151);yield break;}
            if(captureUI) yield return StartDisplayProbe();
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            EnterVillage();
            testingClock=true;
            if(people==null || !townFloor.valid || people.Length!=12){Application.Quit(152);yield break;}
            if(nightReturn)
            {
                if(VillageCycle.Period(account.villageHour)!=DayPeriod.Night || !people[2].root.gameObject.activeSelf ||
                    people[1].root.gameObject.activeSelf){Application.Quit(153);yield break;}
                yield return Capture("NightReturn",.48f);
                Debug.Log("ASTRA_MARKET_OK cycle=24 residents=12 services=32 nightReload=true");
                Application.Quit(0);yield break;
            }
            int[] states=new int[people.Length];
            int services=0;
            int[] shots={0,1700,2000,5500,5650,7200,11100};
            string[] names={"Morning","Delivery","Noon","Supper","Sunset","Moonlight","Dawn"};
            for(int i=0;i<=12000;i++)
            {
                account.villageHour=clock.Advance(8,i*.1f);
                MoveMarket(.1f);
                foreach(var c in people)
                {
                    if(c.action==DailyAction.Idle || c.point<0 || occupied.Count!=people.Length ||
                        (c.root.position-Centre).sqrMagnitude<2.6f*2.6f)
                    {
                        Debug.LogError($"Route failed {c.id} {c.point} {c.root.position} at {account.villageHour}");
                        Application.Quit(154);yield break;
                    }
                    states[c.id]|=1<<(int)c.action;
                }
                if(i%600==0) yield return null;
                if(i==0 || i==2500 || i==5200 || i==8000)
                {
                    LightVillage();
                    UpdateTownLights();
                    foreach(var l in townLights)
                        if(l.fire && l.glow.gameObject.activeSelf!=(dusk>.035f)){Application.Quit(155);yield break;}
                    for(int j=0;j<=Stops.Length;j++)
                    {
                        traveller.position=Centre+(j==Stops.Length?DepotDoor+forward*2:j==0?back*3.1f:Stops[j]+back);
                        Interact();
                        bool ok=j==0?choosingHero:j==Architect?yardOpen:j==Stops.Length?bagsOpen && bagZone==1:visiting==j;
                        if(!ok){Debug.LogError($"Closed service {j}");Application.Quit(156);yield break;}
                        if(j==0) LeavePortal();else if(j==Architect) CloseYard();else if(j==Stops.Length) CloseBags();else visiting=-1;
                        services++;
                    }
                }
                int shot=System.Array.IndexOf(shots,i);
                if(shot<0) continue;
                azimuth=0;tilt=19;townZoom=1.04f;
                traveller.position=Centre+back*8.15f;
                if(shot==1 || shot==3)
                {
                    var c=people[shot==1?1:5];
                    traveller.position=c.root.position+back*1.8f+left*1.88f;
                    townZoom=.7f;tilt=16;
                }
                VillageCamera();
                yield return Capture(names[shot],.6f);
                if(shot==0)
                {
                    traveller.position=Centre+new Vector3(-6.98f,0,-7.55f);
                    tilt=17;townZoom=.72f;
                    VillageCamera();
                    yield return Capture("Merchant",.46f);
                }
            }
            for(int id=0;id<people.Length;id++)
            {
                Debug.Log($"ASTRA_SCHEDULE {id} states={states[id]}");
                if(states[id]!=126){Application.Quit(157);yield break;}
            }
            if(services!=4*(Stops.Length+1)){Application.Quit(158);yield break;}
            account.villageHour=15.8f;
            foreach(int side in new[]{-1,1})
            {
                traveller.position=Centre+ConstrainVillage(new Vector3(11.8f*side,0,-1.55f));
                azimuth=-side*86;tilt=24;townZoom=1.13f;
                VillageCamera();
                yield return Capture(side<0?"WestStreet":"EastStreet",.46f);
            }
            traveller.position=Centre+Stops[Architect]+back*1.72f+right*1.36f;
            azimuth=0;tilt=16;townZoom=.75f;VillageCamera();
            yield return Capture("Architect",.46f);
            traveller.position=Centre+back*9.7f;
            azimuth=0;tilt=35;townZoom=1.77f;
            VillageCamera();
            yield return Capture("WideSquare",.52f);
            nightReturn=true;
            account.villageHour=23.5f;
            Load("MainMenu");
        }
    }
}

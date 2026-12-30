using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static int nurseryStep;
        IEnumerator GardenerProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(187);
                throw new System.InvalidOperationException("Gardener "+label);
            }
            Check(isolated && menu && !saveError,"profile");
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if(captureUI && nurseryStep==0) yield return StartDisplayProbe();
            EnterVillage();
            testingClock=true;
            account.villageHour=15.1f;
            void MeetGardener()
            {
                traveller.position=Centre+Stops[5]+back*1.72f;
                VillageCamera();
                Interact();
                Check(visiting==5,"entrance");
            }
            if(nurseryStep==2)
            {
                Check(wallet.gold==179 && Farm.slots.Length==12 && !Farm.Planted && Vault.Count(LootKind.FireBloom)==1 &&
                    Vault.Count(LootKind.IceRoot)==7 && Vault.Count(LootKind.BloodLotus)==4,"trades after reload");
                Debug.Log($"ASTRA_GARDENER_OK beds={Farm.slots.Length} gold={wallet.gold} crops=6 trade=true reload=true");
                Application.Quit(0);yield break;
            }
            if(nurseryStep==1)
            {
                Check(gardenBed && Farm.Ready(gardenBook)==12 && Farm.slots[11].species==5,"reload");
                traveller.position=InTown(Lots[1].Door);
                OpenGarden();
                bedIndex=11;
                yield return Capture("MironBeds",.71f);
                InspectGarden(true);
                yield return Capture("MironTerraces",.58f);
                InspectGarden(false);
                Gather(true);Gather(true);
                Check(!Farm.Planted && Vault.Count(LootKind.FireBloom)==6,"harvest once");
                CloseGarden();
                MeetGardener();
                nurseryPage=1;bundle=3;
                yield return Capture("MironSale",.75f);
                var sale=new GardenTrade(GardenDeal.Sell,3);
                Check(Trade(sale) && !Trade(sale) && wallet.gold==179,"payment "+wallet.gold);
                yield return new WaitForSecondsRealtime(.55f);
                swapping=true;bundle=1;receiveId=1;
                yield return Capture("MironSwap",.41f);
                Check(Trade(new GardenTrade(GardenDeal.Swap,1,0,1)),"exchange");
                nurseryStep=2;
                Load("MainMenu");yield break;
            }
            traveller.position=Centre+Stops[5]+back*2.35f;
            tilt=20;azimuth=12;townZoom=.75f;
            VillageCamera();
            yield return Capture("MironSquare",.57f);
            MeetGardener();
            Check(!Trade(new GardenTrade(GardenDeal.Seeds,1)) && !ExtendGarden(6),"locked");
            wallet.gold=500;
            bundle=10;
            yield return Capture("MironSeeds",.82f);
            Check(Trade(new GardenTrade(GardenDeal.Seeds,10)) && wallet.gold==420,"buy");
            nurseryPage=2;
            ShowCrop(4);
            yield return Capture("MironGuide",.89f);
            ShowCrop(4,1);
            yield return Capture("MironSprout",.68f);
            Check(displayPlant && displayStage==1 && !Farm.Planted,"preview only");
            ShowCrop(4);
            Check(Trade(new GardenTrade(GardenDeal.Seeds,2)) && Vault.Count(LootKind.Seed)==12,"second buy");
            foreach(var kind in new[]{LootKind.Wood,LootKind.Stone})
                Check(Vault.Collect(new LootAward{kind=kind,quantity=20,run="nursery",level="probe"},profiles[0]),"supply");
            VisitBeds();
            Check(yardOpen && proposed.kind==YardKind.Garden,"yard");
            RotateLot();RotateLot();RotateLot();
            Check(CommitYard(),"building "+yardReason);
            CloseYard();
            OpenGarden();
            bedIndex=cropChoice=0;PlantCrop();CloseGarden();
            MeetGardener();
            nurseryPage=3;
            yield return Capture("MironExpand",.85f);
            var first=Farm.slots[0];
            Check(ExtendGarden(6) && !ExtendGarden(6) && Farm.slots.Length==9 && first==Farm.slots[0],"tier one");
            yield return Capture("MironNine",.78f);
            Check(ExtendGarden(9) && !ExtendGarden(12) && Farm.slots.Length==12 && wallet.gold==164,"tier two");
            VisitBeds();
            for(int i=1;i<12;i++)
            {
                bedIndex=i;cropChoice=i%6;
                PlantCrop();
            }
            Check(Vault.Count(LootKind.Seed)==0,"seeds used");
            GrowGarden(305);
            Check(Farm.Ready(gardenBook)==12,"ripe");
            CloseGarden();
            nurseryStep=1;
            Load("MainMenu");
        }
    }
}
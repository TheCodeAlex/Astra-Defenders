using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static int gardenStep;
        IEnumerator GardenProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(172);
                throw new System.InvalidOperationException("Garden "+label+" "+yardReason);
            }
            Check(isolated && !saveError,"profile");
            if(captureUI && menu && gardenStep==0) yield return StartDisplayProbe();
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if(gardenStep==1)
            {
                Check(!menu && stage?.id=="forest-01","campaign");
                Check(Farm.Ready(gardenBook)==0,"growth on load");
                match.StartWave();
                float before=Farm.slots[0].elapsed;
                paused=true;Time.timeScale=0;
                yield return new WaitForSecondsRealtime(.29f);
                Check(Farm.slots[0].elapsed==before,"paused");
                paused=false;Time.timeScale=3;
                yield return new WaitForSeconds(6.5f);
                Time.timeScale=1;
                Check(Farm.Ready(gardenBook)==6,"battle growth");
                Debug.Log($"ASTRA_FARM_BATTLE stage={stage.id} elapsed={match.seconds} ready={Farm.Ready(gardenBook)}");
                gardenStep=2;
                Load("MainMenu");
                yield break;
            }
            EnterVillage();
            testingClock=true;
            if(gardenStep==2)
            {
                Check(gardenBed && Farm.Ready(gardenBook)==6,"ripe after travel");
                account.villageHour=16.5f;
                traveller.position=gardenBed.position+new Vector3(1.43f,0,-1.69f);
                tilt=31;azimuth=-18;townZoom=.69f;
                VillageCamera();
                yield return Capture("GardenOutside",.61f);
                OpenGarden();
                bedIndex=5;
                yield return Capture("GardenReady",.59f);
                Check(floraAtlas && floraAtlas.IsCreated(),"portraits");
                InspectGarden(true);
                gardenOrbit=12;
                yield return Capture("GardenClose",.53f);
                InspectGarden(false);
                Check(traveller.gameObject.activeSelf && view.fieldOfView==52,"camera reset");
                Gather(false);
                int lotus=Vault.Count(LootKind.BloodLotus);
                Gather(false);
                Check(lotus==gardenBook.crops[5].amount && Vault.Count(LootKind.BloodLotus)==lotus,"one harvest");
                Gather(true);
                Check(!Farm.Planted,"empty");
                foreach(var c in gardenBook.crops) Check(Vault.Count(c.resource)==c.amount,"yield "+c.resource);
                Gather(true);
                CloseGarden();
                OpenBags(0,1);
                RefreshBag(Vault.items.Find(x=>x.kind==LootKind.BloodLotus));
                yield return Capture("GardenLoot",.52f);
                CloseBags();
                OpenTreasury();
                inspected=LootKind.FireBloom;
                yield return Capture("GardenTreasury",.43f);
                treasury=false;
                OpenGarden();
                BuySeed();
                bedIndex=2;cropChoice=3;PlantCrop();
                Check(!Farm.slots[2].Empty,"replant");
                CloseGarden();
                gardenStep=3;
                Load("MainMenu");
                yield break;
            }
            if(gardenStep==3)
            {
                Check(Farm.slots[2].species==3 && Farm.Ready(gardenBook)==0,"second reload");
                foreach(var c in gardenBook.crops) Check(Vault.Count(c.resource)==c.amount,"no duplicates");
                Debug.Log("ASTRA_GARDEN_OK slots=6 species=6 stages=5 campaign=true harvest=true replant=true");
                Application.Quit(0);yield break;
            }
            wallet.gold=249;
            foreach(var kind in new[]{LootKind.Wood,LootKind.Stone,LootKind.Seed})
                Vault.Collect(new LootAward{kind=kind,quantity=kind==LootKind.Seed?9:10,run="garden",level="probe"},profiles[0]);
            OpenGarden();
            Check(yardOpen && proposed.kind==YardKind.Garden,"catalog");
            RotateLot();RotateLot();RotateLot();
            Check(CommitYard(),"build");
            CloseYard();
            traveller.position=InTown(Lots[1].Door);
            Interact();
            Check(gardenOpen,"entrance");
            yield return Capture("GardenEmpty",.56f);
            for(int i=0;i<6;i++)
            {
                bedIndex=cropChoice=i;
                PlantCrop();PlantCrop();
                Farm.slots[i].elapsed=gardenBook.crops[i].seconds*new[]{.03f,.23f,.53f,.78f,1f,.86f}[i];
            }
            Check(Vault.Count(LootKind.Seed)==3,"payment");
            bedIndex=2;
            yield return Capture("GardenStages",.69f);
            CloseGarden();
            OpenYard();
            SelectLot(YardKind.Garden,1);
            demolish=true;
            Check(!CommitYard(),"protect crops");
            ClearDraft();
            SelectLot(YardKind.Garden,1);
            RotateLot();
            Check(CommitYard() && Farm.Ready(gardenBook)==1,"reorient");
            CloseYard();
            // The final few seconds advance entirely in the running campaign scene.
            foreach(var p in Farm.slots) p.elapsed=gardenBook.crops[p.species].seconds-5;
            gardenStep=1;
            StartCampaign();
        }
    }
}

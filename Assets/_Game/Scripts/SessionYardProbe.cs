using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static bool yardReturn;
        static string yardItem;
        IEnumerator YardProbe()
        {
            if(!isolated || !menu || saveError){Application.Quit(161);yield break;}
            if(captureUI) yield return StartDisplayProbe();
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            EnterVillage();
            testingClock=true;
            void Need(bool ok,string step)
            {
                if(ok) return;
                Application.Quit(162);
                throw new System.InvalidOperationException("Yard "+step+" "+yardReason);
            }
            if(yardReturn)
            {
                Need(Lots.Count>=3 && !Lots[0].Original && Lots[0].turn==3 && Vault.expansions==1,"restore");
                Need(Vault.items.Exists(a=>a.id==yardItem && a.stored),"same gear");
                traveller.position=Centre+DepotDoor;
                Need(NearStop()==Stops.Length,"depot door");
                Interact();
                Need(bagsOpen && bagZone==1,"open warehouse");
                CloseBags();
                traveller.position=Centre+new Vector3(-4,0,-1.7f);
                azimuth=-61;tilt=16;townZoom=.78f;
                VillageCamera();
                yield return Capture("NewDepot",.5f);
                for(int n=0;n<6000;n++)
                {
                    account.villageHour=clock.Advance(8,n*.2f);
                    MoveMarket(.2f);
                    foreach(var c in people) Need(c.action!=DailyAction.Idle && c.point>=0,"route "+c.id);
                    if(n%600==0) yield return null;
                }
                OpenYard();
                SelectLot(YardKind.Fence);
                ShiftLot(0,0);
                Need(!CommitYard(),"portal after reload");
                SelectLot(YardKind.Store);
                ShiftLot(0,-45);
                Need(CommitYard() && Lots[0].Original,"return south");
                Debug.Log($"ASTRA_YARD_OK lots={Lots.Count} cells={Vault.StorageLimit} restored=true residents={people.Length}");
                Application.Quit(0);yield break;
            }
            wallet.gold=350;
            for(int i=0;i<3;i++)
                Vault.Collect(new LootAward{kind=(LootKind)i,quantity=42,run="yard",level="test"},profiles[0]);
            var gear=new LootAward{run="yard",level="test"};
            gear.SetGear(new Spoil(1,0,2));yardItem=gear.id;
            Need(Vault.Collect(gear,profiles[0]) && gear.stored,"seed gear");
            OpenYard();
            SelectLot(YardKind.Fence);
            ShiftLot(0,0);
            Need(!CommitYard() && yardReason=="Зона портала","portal");
            yield return Capture("Blocked",.62f);
            ShiftLot(-16,3);
            Need(!CommitYard() && yardReason=="Место жителя","job");
            ShiftLot(60,0);
            Need(!CommitYard(),"bounds");
            ClearDraft();
            Need(wallet.gold==350 && Vault.Count(LootKind.Wood)==42 && Lots.Count==1,"free cancel");
            SelectLot(YardKind.Fountain);
            ShiftLot(-12,0);
            yield return Capture("Catalog",.54f);
            Need(CommitYard() && !CommitYard() && wallet.gold==320 && Vault.Count(LootKind.Ore)==41 &&
                Vault.Count(LootKind.Stone)==36,"fountain");
            SelectLot(YardKind.Bench);
            ShiftLot(-12,0);
            Need(!CommitYard() && wallet.gold==320,"overlap");
            SelectLot(YardKind.Fountain,1);RotateLot();ShiftLot(0,0);ClearDraft();
            Need(Lots[1].turn==0 && Lots[1].x== -12 && lotArt[1].gameObject.activeSelf,"cancel move");
            SelectLot(YardKind.Fountain,1);demolish=true;
            Need(CommitYard() && Lots.Count==1 && wallet.gold==320,"remove");
            yardPage=1;
            SelectLot(YardKind.Store);
            ShiftLot(-12,0);
            for(int i=0;i<3;i++) RotateLot();
            yield return Capture("Relocation",.47f);
            Need(CommitYard() && wallet.gold==320,"relocate");
            Need(Vault.Expand(wallet),"expand");
            void Place(YardKind kind,int x,int z)
            {
                SelectLot(kind);
                ShiftLot(x,z);
                Need(CommitYard(),"place "+kind);
            }
            Place(YardKind.Lamp,10,0);
            Place(YardKind.Flowers,12,0);
            Place(YardKind.Paving,0,-12);
            CloseYard();
            account.villageHour=19.25f;
            traveller.position=Centre+new Vector3(3.55f,0,-2.14f);
            tilt=16;azimuth=36;townZoom=.72f;VillageCamera();
            yield return Capture("Lantern",.61f);
            yardReturn=true;
            Load("MainMenu");
        }
    }
}

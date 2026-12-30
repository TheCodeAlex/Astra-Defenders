using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    // Activated only by the isolated Windows smoke player.
    public partial class Session
    {
        IEnumerator InventoryProbe()
        {
            if(!isolated || !menu || saveError){Application.Quit(140);yield break;}
            if(captureUI) yield return StartDisplayProbe();
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            EnterVillage();
            wallet.gold=587;
            azimuth=180;
            tilt=18;
            traveller.position=Centre+back*6.6f;
            VillageCamera();
            yield return Capture("SouthGate",.43f);
            traveller.position=Centre+DepotDoor+forward*2;
            VillageCamera();
            yield return Capture("Warehouse",.48f);
            LootAward Give(Spoil gear)
            {
                var a=new LootAward{run="bag",level="forest-05",source=LootSource.Elite};
                a.SetGear(gear);
                Vault.Collect(a,profiles[0]);
                return a;
            }
            for(int i=0;i<14;i++)
                Vault.Collect(new LootAward{kind=(LootKind)i,quantity=i>=10?3:12+i*4,
                    source=i<10?LootSource.Common:LootSource.Boss,run="bag",level="forest-05"},profiles[0]);
            for(int i=0;i<15;i++) Give(new Spoil(1+i%3,(i/3)%3,(i/2)%3));
            for(int s=0;s<3;s++)
            for(int q=0;q<3;q++)
            {
                var gear=Give(new Spoil(0,s,q));
                if(q==1) Vault.Toggle(gear,profiles[0]);
            }
            var blade=Give(new Spoil(0,0,2));
            Vault.Collect(new LootAward{kind=LootKind.FireBloom,quantity=1,source=LootSource.Garden,run="bag",level="garden"},profiles[0]);
            if(!Vault.Temper(blade,profiles[0],Resources.Load<SmithBook>("SmithBook"),0)){Application.Quit(149);yield break;}
            for(int i=0;i<7;i++)
            {
                var piece=Vault.Split(Vault.items.Find(x=>x.kind==(LootKind)i),4);
                Vault.Transfer(piece,profiles[0],false);
            }
            Interact();
            if(!bagsOpen || bagZone!=1 || Vault.Used(false,0)!=17){Application.Quit(141);yield break;}
            RefreshBag(Vault.items.Find(x=>x.kind==LootKind.Relic));
            yield return Capture("StorageGrid",.55f);
            RefreshBag(Vault.items.Find(x=>x.kind==LootKind.Ore));
            yield return Capture("IronOre",.37f);
            RefreshBag(Vault.items.Find(x=>x.kind==LootKind.Wood));
            yield return Capture("Timber",.37f);
            bagGrade=2;
            bagSort=1;
            RefreshBag(null);
            yield return Capture("StorageFiltered",.3f);
            SelectZone(0);
            RefreshBag(blade);
            yield return Capture("Inventory",.62f);
            void Drag(int index,Vector2 destination)
            {
                var start=TileAt(index).center;
                BagPointer(new Event{type=EventType.MouseDown,button=0,mousePosition=start,clickCount=1});
                BagPointer(new Event{type=EventType.MouseDrag,button=0,mousePosition=destination});
                BagPointer(new Event{type=EventType.MouseUp,button=0,mousePosition=destination});
            }
            Drag(blade.cell,TileAt(21).center);
            if(blade.cell!=21 || blade.stored){Application.Quit(146);yield break;}
            Drag(21,ZoneTab(1).center);
            if(!blade.stored){Application.Quit(147);yield break;}
            SelectZone(1);
            RefreshBag(blade);
            Drag(blade.cell%24,ZoneTab(0).center);
            if(blade.stored || blade.upgrade!=1){Application.Quit(148);yield break;}
            SelectZone(0);
            RefreshBag(blade);
            AskBag("Продать");
            yield return Capture("SaleDialog",.27f);
            bagDialog=null;
            EquipCopy(blade);
            if(!blade.worn || profiles[0].Damage<1.129f){Application.Quit(142);yield break;}
            var herb=Vault.items.Find(x=>x.kind==LootKind.Herb && x.InBag(0));
            RefreshBag(herb);
            AskBag("Разделить");
            yield return Capture("SplitDialog",.32f);
            ApplyBagAction();
            if(Vault.Count(LootKind.Herb)!=28 || Vault.Used(false,0)!=18){Application.Quit(143);yield break;}
            TakeItem(selectedReward,true);
            if(Vault.Used(false,0)!=17){Application.Quit(144);yield break;}
            CloseBags();
            traveller.position=Centre+back*3.1f;
            VillageCamera();Interact();
            SetWorkshop(0);
            yield return Capture("Loadout",.4f);
            SetWorkshop(-1);
            account.Pack(profiles,records);
            var snapshot=JsonUtility.FromJson<CampaignSaveData>(JsonUtility.ToJson(account));
            var roster=new HeroProfile[4];
            if(!snapshot.Unpack(roster,new BestRun[4]) ||
                roster[0].equippedItems[0]?.id!=blade.id || roster[0].Damage<1.129f)
            {Application.Quit(145);yield break;}
            Debug.Log($"ASTRA_BAGS_OK bag={Vault.Used(false,0)} storage={Vault.Used(true)} attack={roster[0].Damage}");
            Application.Quit(0);
        }
    }
}

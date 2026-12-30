using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static string temperedBlade,temperedArmor;
        IEnumerator SmithProbe()
        {
            void Check(bool success,string action)
            {
                if(success) return;
                Application.Quit(181);
                throw new System.InvalidOperationException("Smith "+action);
            }
            Check(isolated && !saveError,"profile");
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if(!menu)
            {
                Check(owner==0 && stage?.id=="forest-01","campaign");
                Check(profile.equippedItems[0]?.id==temperedBlade && profile.equippedItems[1]?.id==temperedArmor,"same copies");
                Check(Mathf.Abs(profile.Damage-1.17f)<.0001f && hp.Value==BaseHealth(0)+24,"stats");
                match.StartWave();
                yield return new WaitForSeconds(.5f);
                var attack=HeroDamage();
                float expected=rules.strike*Power(0)*1.17f*(attack.critical?rules.multiplier:1);
                Check(Mathf.Abs(attack.amount-expected)<.01f,"attack");
                Debug.Log($"ASTRA_SMITH_OK rank=5 damage={attack.amount} hp={MaxHp} harvest=true transfer=true");
                Application.Quit(0); yield break;
            }
            if(captureUI) yield return StartDisplayProbe();
            EnterVillage();
            testingClock=true;
            account.villageHour=17.6f;
            wallet.gold=350;
            var knight=profiles[0];
            void Stock(LootKind kind,int n)=>Check(Vault.Collect(new LootAward{kind=kind,quantity=n,
                source=LootSource.Boss,run="smith",level="forest-05"},knight),"stock "+kind);
            LootAward Give(int slot,int grade)
            {
                var a=new LootAward{run="smith",level="forest-05",source=LootSource.Boss};
                a.SetGear(new Spoil(0,slot,grade));
                Check(Vault.Collect(a,knight),"gear");
                return a;
            }
            Stock(LootKind.Wood,5);Stock(LootKind.Stone,4);Stock(LootKind.Seed,6);
            OpenGarden();
            RotateLot();RotateLot();RotateLot();
            Check(CommitYard(),"build");
            CloseYard();
            OpenGarden();
            for(int i=0;i<6;i++)
            {
                bedIndex=i;
                cropChoice=new[]{0,1,2,2,4,0}[i];
                PlantCrop();
                Check(!Farm.slots[i].Empty,"plant");
            }
            GrowGarden(301);
            Gather(true);
            CloseGarden();
            Check(Vault.Count(LootKind.FireBloom)==6 && Vault.Count(LootKind.IceRoot)==3,"harvest");
            var sword=Give(0,2);
            var twin=Give(0,2);
            var armor=Give(1,1);
            Give(0,0);Give(1,0);Give(0,1);
            Check(Vault.Toggle(sword,knight) && Vault.Toggle(armor,knight),"equip");
            Stock(LootKind.Ore,29);
            traveller.position=Centre+Stops[2]+back*1.6f;
            VillageCamera();
            yield return Capture("SmithStreet",.46f);
            Interact();
            Check(SmithOpen && smithItem==sword,"interaction");
            client=1;
            RebuildSmith(null);
            Check(smithItem==null,"empty bag");
            yield return Capture("SmithEmpty",.43f);
            client=0;
            RebuildSmith(sword);
            OpenBags(0,0);
            Check(!SmithOpen,"inventory covers shop");
            CloseBags();
            Check(SmithOpen && smithItem==sword && selectedReward==sword,"restore selection");
            yield return Capture("SmithFirst",.7f);
            Check(StrikeItem(sword,0) && !StrikeItem(sword,0),"first");
            yield return new WaitForSecondsRealtime(1.05f);
            Check(StrikeItem(sword,1),"second");
            yield return new WaitForSecondsRealtime(2.15f);
            int ore=Vault.Count(LootKind.Ore);
            Check(!StrikeItem(sword,2) && Vault.Count(LootKind.Ore)==ore,"missing trophy");
            yield return Capture("SmithMissing",.28f);
            Stock(LootKind.Chitin,1);Stock(LootKind.FrostHeart,1);Stock(LootKind.EmberHeart,1);
            yield return Capture("SmithReady",.41f);
            Check(StrikeItem(sword,2),"third");
            yield return Capture("SmithSparks",.34f);
            yield return new WaitForSecondsRealtime(1.02f);
            Check(StrikeItem(sword,3),"fourth");
            yield return new WaitForSecondsRealtime(1.03f);
            Check(StrikeItem(sword,4),"fifth");
            yield return new WaitForSecondsRealtime(1.03f);
            Check(!StrikeItem(sword,5) && twin.upgrade==0 && sword.upgrade==5,"cap");
            yield return Capture("SmithMax",.33f);
            SelectSmithItem(armor);
            Check(StrikeItem(armor,0),"armor");
            yield return Capture("SmithArmor",1.24f);
            Check(Vault.Toggle(twin,knight) && Vault.Transfer(sword,knight,true) && Vault.Transfer(sword,knight,false) &&
                Vault.Toggle(sword,knight) && sword.upgrade==5,"storage");
            temperedBlade=sword.id;
            temperedArmor=armor.id;
            smithMastery=true;
            yield return Capture("SmithMastery",.47f);
            visiting=-1;
            yield return null;
            StartCampaign();
        }
    }
}

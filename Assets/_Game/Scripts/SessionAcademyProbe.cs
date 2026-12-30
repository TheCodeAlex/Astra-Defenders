using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        IEnumerator AcademyProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(182);
                throw new System.InvalidOperationException("Academy "+label);
            }
            Check(isolated && !saveError,"profile");
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if(!menu)
            {
                Check(owner==1 && stage?.id=="forest-01","campaign");
                Check(profile.Ultimate.rank==3 && profile.Has(7) && profile.study.Rank(7)==1,"ranks");
                Check(profiles[0].study.Rank(7)==0 && profiles[0].Ultimate.rank==0,"separate heroes");
                Check(Mathf.Abs(profile.Haste-.11f)<.001f && Mathf.Abs(profile.Damage-1.20f)<.001f,"passive");
                yaw=0;pitch=24;
                hero.SetPositionAndRotation(forward*13,Quaternion.identity);
                match.StartWave();match.timer=20;
                Foe Place(float x)
                {
                    var f=CreateEnemy(Breed.Elite,0,0);
                    f.body.position=hero.position+forward*7+right*x;
                    f.max=2000;
                    f.hp=new Health(f.max);
                    return f;
                }
                var aim=Place(0);
                var edge=Place(7.2f);
                var beyond=Place(-8.1f);
                Check(ActivateUltimate() && !ActivateUltimate(),"cast");
                Check(edge.hp.Value<edge.max && beyond.hp.Value==beyond.max,"area");
                Check(Mathf.Abs(aim.status.Slow-.65f)<.001f &&
                    Mathf.Abs(aim.status.MagicDuration-4.5f)<.001f,"slow");
                Check(Mathf.Abs(ultimateLeft-18.7f)<.01f,"cooldown");
                yield return Capture("AcademyCast",.12f);
                Debug.Log($"ASTRA_ACADEMY_OK hero={owner} ability=3 passive=1 radius={profile.Ultimate.radius} cooldown={UltimatePeriod} slow=65%");
                Application.Quit(0);yield break;
            }
            if(captureUI) yield return StartDisplayProbe();
            EnterVillage();
            testingClock=true;
            account.villageHour=18.6f;
            traveller.position=Centre+Stops[1]+back*1.72f;
            VillageCamera();
            Interact();
            Check(AcademyOpen,"entrance");
            PickStudy(Studies.Ultimate);
            Check(!Learn(0),"level gate");
            yield return Capture("AcademyLocked",.64f);
            var mage=profiles[1];
            mage.Win(HeroProfile.MaxXP);
            OpenAcademy(1);
            PickStudy(7);
            Check(ChooseStudy() && mage.Has(7),"select");
            Check(!Learn(0),"cost");
            yield return Capture("AcademyMissing",.4f);
            wallet.gold=970;
            void Stock(LootKind kind,int n)=>Check(Vault.Collect(new LootAward{kind=kind,quantity=n,
                source=LootSource.Elite,run="study",level="forest-05"},mage),"stock");
            Stock(LootKind.StormLeaf,5);
            Stock(LootKind.Flower,11);
            Stock(LootKind.Crystal,12);
            Stock(LootKind.Relic,3);
            Check(Learn(0) && !Learn(0),"passive rank");
            yield return Capture("AcademyPassive",1.02f);
            PickStudy(0);
            Check(ChooseStudy() && mage.Haste==0,"unequip");
            PickStudy(7);
            Check(ChooseStudy() && mage.Has(7),"reselect");
            PickStudy(Studies.Ultimate);
            yield return Capture("AcademyReady",.41f);
            Check(Learn(0),"rank one");
            yield return new WaitForSecondsRealtime(.9f);
            Check(Learn(1),"rank two");
            yield return Capture("AcademyEffect",.42f);
            yield return Capture("AcademyFinalCost",1.31f);
            Check(Learn(2),"rank three");
            yield return Capture("AcademyMax",.99f);
            Check(!Learn(3) && wallet.gold==485 && Vault.Count(LootKind.Flower)==2,"cap");
            basicLessons=true;
            yield return Capture("AcademyBasics",.36f);
            visiting=-1;
            yield return null;
            traveller.position=Centre+back*3.1f;
            Interact();
            Check(choosingHero,"portal");
            SelectHero(1);
            SetWorkshop(1);skillsTab=true;
            yield return Capture("AcademyLoadout",.44f);
            SetWorkshop(-1);
            StartCampaign();
        }
    }
}

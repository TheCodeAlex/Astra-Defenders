using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        IEnumerator ElissaProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(186);
                throw new System.InvalidOperationException("Elissa "+label);
            }

            void Around(Transform actor,Vector3 centre,string what)
            {
                actor.rotation=Quaternion.identity;
                var offset=right*1.52f-forward*.85f;
                actor.position=centre+left*4.25f-offset;
                petRoot.gameObject.SetActive(false);
                FollowPet(.02f);
                actor.position=centre+right*4.25f-offset;
                int turns=0;
                for(int i=0;i<180;i++)
                {
                    var previous=petRoot.position;
                    FollowPet(.025f);
                    if(petDetour) turns++;
                    Check(PetSpace(petRoot.position) && PetClear(previous,petRoot.position) &&
                        Distance(previous,petRoot.position)<.251f,what+" crossing");
                }
                Check(turns>0 && Distance(petRoot.position,centre+right*4.25f)<.2f,what+" destination "+(petRoot.position-centre));
                Debug.Log($"ASTRA_PET_ROUTE {what} turns={turns}");
            }

            Check(isolated && !saveError,"profile");
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if(!menu)
            {
                Check(owner==1 && stage?.id=="forest-01" && wallet.gold==240,"campaign");
                Check(profile.favorite==Favorite.Fox && profile.petLevel==4 && wallet.pets.Owned==5,"saved state");
                Check(Mathf.Abs(UltimatePeriod-17.6f)<.01f,"ultimate");
                FollowPet(.02f);
                Check(petRoot && petTail && petMedal && petAura.gameObject.activeSelf && !petRoot.GetComponentInChildren<Collider>(),"model");
                Around(hero,zero,"core");
                yaw=0;pitch=21;
                hero.SetPositionAndRotation(forward*13,Quaternion.identity);
                yield return Capture("ElissaBattle",1.3f);
                match.StartWave();match.timer=20;
                var foe=CreateEnemy(Breed.Elite,0,0);
                foe.body.position=hero.position+forward*8;
                Check(ActivateUltimate() && Mathf.Abs(ultimateLeft-17.6f)<.01f,"active ability");
                yield return Capture("ElissaSpell",.15f);
                Debug.Log($"ASTRA_ELISSA_OK count={wallet.pets.Owned} pet={profile.favorite} level={profile.petLevel} cooldown={UltimatePeriod} gold={wallet.gold}");
                Application.Quit(0);yield break;
            }
            if(captureUI) yield return StartDisplayProbe();
            EnterVillage();
            testingClock=true;
            account.villageHour=15.3f;
            traveller.position=Centre+Stops[4]+back*1.72f;
            VillageCamera();
            Interact();
            Check(visiting==4 && wallet.pets.Owned==3 && ChooseFavorite(Favorite.Kit),"starter");
            yield return Capture("ElissaKit",.78f);
            petCard=Favorite.Owl;
            yield return Capture("ElissaOwl",.55f);
            petCard=Favorite.Bear;
            yield return Capture("ElissaBear",.54f);
            petCard=Favorite.Fox;
            Check(!ChooseFavorite(Favorite.Fox) && !TrainPet(0) && wallet.favorite==Favorite.Kit,"locked");
            yield return Capture("ElissaMissing",.53f);
            profiles[1].Win(1000);
            wallet.gold=850;
            void Stock(LootKind kind,int n)
            {
                for(int i=0;i<n;i++)
                    Check(Vault.Collect(new LootAward{kind=kind,quantity=1,source=LootSource.Elite,run="pet",level="forest-05"},
                        profiles[wallet.lastHero]),"stock");
            }
            Stock(LootKind.Crystal,5);Stock(LootKind.FireBloom,8);Stock(LootKind.IceRoot,2);Stock(LootKind.Relic,1);
            yield return Capture("ElissaUnlock",.41f);
            Check(floraAtlas && floraAtlas.IsCreated(),"plant icons");
            Check(TrainPet(0) && !TrainPet(0) && wallet.favorite==Favorite.Kit,"unlock");
            yield return Capture("ElissaAdopt",.94f);
            Check(ChooseFavorite(Favorite.Fox) && TrainPet(1),"train");
            yield return new WaitForSecondsRealtime(.9f);
            Check(TrainPet(2),"third");
            yield return Capture("ElissaTraining",.33f);
            yield return Capture("ElissaRank",1.42f);
            Check(TrainPet(3) && profiles[2].petLevel==4,"max");
            yield return Capture("ElissaMax",1.72f);
            petCard=Favorite.Hare;
            Check(TrainPet(0) && ChooseFavorite(Favorite.Hare) && wallet.gold==240,"hare");
            yield return Capture("ElissaHare",.97f);
            Check(hareEars[0] && hareEars[1] && hareEars[0].localPosition.y>.85f && Mathf.Abs(profiles[0].Guard-.05f)<.001f,"guard");
            Check(ChooseFavorite(Favorite.Fox),"switch");
            visiting=-1;
            yield return null;
            yield return null;
            Around(traveller,Centre,"portal");
            traveller.position=Centre+back*6.2f;
            VillageCamera();
            yield return Capture("ElissaVillage",1.4f);
            traveller.position=Centre+back*3.1f;
            Interact();
            Check(choosingHero,"portal");
            SelectHero(1);
            StartCampaign();
        }
    }
}
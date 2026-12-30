using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        IEnumerator DrakeProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(184);
                throw new System.InvalidOperationException("Drake "+label);
            }
            Check(isolated && !saveError,"profile");
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if(!menu)
            {
                Check(owner==1 && stage?.id=="forest-01","campaign");
                Check(ally && allyMember.id==1 && allyRank==3 && !wallet.contract && wallet.gold==115,"contract");
                yaw=0;pitch=20;
                hero.SetPositionAndRotation(forward*13,Quaternion.identity);
                ally.SetPositionAndRotation(Formation(),hero.rotation);
                match.StartWave();match.timer=20;
                Foe Place(float x)
                {
                    var f=CreateEnemy(Breed.Elite,0,0);
                    f.body.position=ally.position+forward*8+right*x;
                    f.max=2000;
                    f.hp=new Health(f.max);
                    return f;
                }
                var aim=Place(0);
                var edge=Place(2.2f);
                var beyond=Place(-4.4f);
                TickAlly(.01f);
                Check(allyTarget==aim && match.dealt==0,"windup");
                Time.timeScale=.32f;
                yield return Capture("DrakeCast",.32f);
                float deadline=Time.realtimeSinceStartup+4;
                while(match.dealt==0 && Time.realtimeSinceStartup<deadline) yield return null;
                Check(aim.hp.Value<aim.max && edge.hp.Value<edge.max && beyond.hp.Value==beyond.max,"area");
                Check(aim.status.Chilled.Active && Mathf.Abs(aim.status.Slow-.4f)<.001f,"slow");
                yield return Capture("DrakeFrost",.22f);
                Debug.Log($"ASTRA_DRAKE_OK recruit={allyMember.id} rank={allyRank} slow={aim.status.Slow} gold={wallet.gold} hit={match.dealt}");
                Time.timeScale=1;
                Application.Quit(0);yield break;
            }
            if(captureUI) yield return StartDisplayProbe();
            EnterVillage();
            testingClock=true;
            account.villageHour=17.6f;
            traveller.position=Centre+Stops[3]+back*1.72f;
            VillageCamera();
            Interact();
            Check(visiting==3 && Candidate.id==0 && !Purchase(),"entrance");
            yield return Capture("DrakeIva",.68f);
            wallet.gold=800;
            PreviewRecruit(2);
            Check(!Purchase() && !Enlist(true,0) && wallet.gold==800,"lock");
            yield return Capture("DrakeLocked",.42f);
            profiles[0].Win(HeroProfile.MaxXP);
            yield return Capture("DrakeBran",.65f);
            PreviewRecruit(1);
            yield return Capture("DrakeRecruit",.75f);
            Check(Enlist(true,0) && !Enlist(true,0),"first");
            yield return new WaitForSecondsRealtime(.9f);
            Check(Enlist(true,1),"second");
            yield return Capture("DrakeTraining",.41f);
            yield return Capture("DrakeRank",1.33f);
            Check(Purchase() && !Purchase(),"single");
            yield return new WaitForSecondsRealtime(.84f);
            Check(Enlist(true,2) && wallet.gold==115 && wallet.contractId==1,"rank");
            yield return Capture("DrakeHired",.89f);
            PreviewRecruit(0);
            Check(!Purchase() && wallet.gold==115 && wallet.contractId==1,"no replacement");
            LeaveRecruitment();
            yield return null;
            traveller.position=Centre+back*3.1f;
            Interact();
            Check(choosingHero,"portal");
            Check(!recruitModel,"preview closed");
            SelectHero(1);
            yield return Capture("DrakePortal",.52f);
            StartCampaign();
        }
    }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static int survivalStep;
        static int expectedWallet;
        IEnumerator EndlessProbe()
        {
            if(!isolated){Application.Quit(120);yield break;}
            if(menu)
            {
                if(survivalStep==0)
                {
                    if(captureUI) yield return StartDisplayProbe();
                    Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
                    EnterVillage();
                    expectedWallet=wallet.gold;
                }
                traveller.position=Centre+back*3.1f;
                VillageCamera();
                Interact();
                SelectHero(1);
                endlessTab=true;
                map=Battlefield.Pass;
                yield return Capture(survivalStep==0?"EndlessPortal":"EndlessRecords",.4f);
                if(!choosingHero || wallet.gold!=expectedWallet){Application.Quit(121);yield break;}
                if(survivalStep==3)
                {
                    historyPage=2;
                    yield return Capture("EndlessHistory",.32f);
                    var bookkeeper=account.endless;
                    var record=bookkeeper.Best(1,map);
                    if(bookkeeper.history.Count!=3 || !bookkeeper.history[0].retired || bookkeeper.history[1].retired ||
                        record==null || record.paid!=120 || record.bosses!=120/survival.bossEvery || account.progress.victories.Count!=0 ||
                        records[1]!=null || !bookkeeper.Valid()){Application.Quit(122);yield break;}
                    Debug.Log($"ASTRA_ENDLESS_OK waves={record.paid} bosses={record.bosses} paid={wallet.gold} history=3");
                    Application.Quit(0);
                    yield break;
                }
                StartEndless();
                yield break;
            }

            if(!match.Endless || attempt.paid!=0 || map!=Battlefield.Pass || match.wave!=0 ||
                wallet.gold!=expectedWallet || owner!=1){Application.Quit(123);yield break;}
            int goal=survivalStep==2?120:7;
            int crowd=0,projectiles=0,fx=0;
            var samples=new List<float>();
            Time.timeScale=4;
            if(goal==120)
            {
                match.xp=1000000;
                talents.Check(match);
                while(talents.Choosing) talents.Choose(0,match);
                if(!talents.Capped){Application.Quit(124);yield break;}
            }
            // Accelerate the spawn queue and lethal damage. The player still runs combat,
            // pooled deaths, drops, advancement, ledger writes and the UI on real frames.
            for(int w=1;w<=goal;w++)
            {
                match.StartWave();
                while(match.phase==Phase.Fighting)
                {
                    while(match.pending>0 && foes.Count<rules.activeLimit) Spawn();
                    match.timer=90;
                    crowd=Mathf.Max(crowd,foes.Count);
                    if(foes.Count>rules.activeLimit){Application.Quit(125);yield break;}
                    for(int i=0;i<Mathf.Min(foes.Count,6);i++)
                    {
                        Fireball(hero.position+up,foes[i],1,1,1);
                        Beam(hero.position+up,foes[i].Pos+up,1);
                    }
                    projectiles=Mathf.Max(projectiles,bolts.Count+shots.Count);
                    fx=Mathf.Max(fx,marks.Count+pulses.Count+activeLines.Count+falling.Count);
                    if(w==21 && match.kills>0 && match.pending>0) yield return Capture("EndlessWave21",.22f);
                    yield return null;
                    foreach(var enemy in foes) Hurt(enemy,10000000);
                    yield return null;
                    while(talents.Choosing) Pick(0);
                    samples.Add(Time.unscaledDeltaTime);
                }
                expectedWallet+=survival.Reward(map,w,w%survival.bossEvery==0?1:0);
                if(match.wave!=w || attempt.paid!=w || wallet.gold!=expectedWallet || match.Finished)
                {Application.Quit(126);yield break;}
                PayWave();
                if(wallet.gold!=expectedWallet){Application.Quit(127);yield break;}
                if(w==5 && survivalStep==0) yield return Capture("WavePayout",.20f);
                yield return new WaitForSeconds(.91f);
                if(goal==120 && w%10==0)
                    Debug.Log($"ASTRA_ENDLESS_SAMPLE wave={w} kills={match.kills} crowdPeak={crowd} shotsPeak={projectiles} fxPeak={fx} dying={dying.Count} allocatedMiB={Profiler.GetTotalAllocatedMemoryLong()/1048576}");
            }
            Time.timeScale=1;
            if(goal==120)
            {
                samples.Sort();
                Debug.Log($"ASTRA_ENDLESS_FRAMES samples={samples.Count} medianMs={samples[samples.Count/2]*1000:F2} p95ms={samples[(int)(samples.Count*.95f)]*1000:F2}");
                yield return Capture("EndlessWave121",.28f);
            }
            match.StartWave();
            int herbs=Vault.Count(LootKind.Herb);
            nextAwards=new List<LootAward>{new LootAward{kind=LootKind.Herb,quantity=1,run=runId,source=LootSource.Common,level=stage.id}};
            DropReward(hero.position,1,1,1);
            UpdateLoot(false,1);
            if(survivalStep==0)
            {
                paused=true;
                Time.timeScale=0;
                yield return Capture("EndlessPause",.3f);
                LeaveEndless();
            }
            else match.core.Hit(100000);
            yield return null;
            FinishRun();
            FinishRun();
            if(!attempt.closed || attempt.paid!=goal || wallet.gold!=expectedWallet || Vault.Count(LootKind.Herb)!=herbs+1)
            {Application.Quit(128);yield break;}
            yield return Capture(survivalStep==0?"EndlessExit":survivalStep==1?"EndlessLoss":"Endless120",.35f);
            survivalStep++;
            Load("MainMenu");
        }
    }
}

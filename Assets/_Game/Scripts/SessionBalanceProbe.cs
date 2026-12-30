using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        // On-demand Windows verification. Play the first campaign level with normal rewards and costs.
        IEnumerator BalanceProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(188);
                throw new System.InvalidOperationException("Balance "+label);
            }
            Check(isolated && !saveError,"profile");
            if(menu)
            {
                if(captureUI) yield return StartDisplayProbe();
                SelectHero(3);
                StartCampaign();
                yield break;
            }
            Check(stage?.id=="forest-01" && owner==3 && !testRun,"first level");
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            Random.InitState(stage.seed);
            talents.ranks[(int)Talent.Ice]=1;
            var savedRotation=hero.rotation;
            float priorYaw=yaw,priorPitch=pitch;
            hero.rotation=Quaternion.Euler(0,yaw+51,0);
            pitch=26;
            Shoot(0,1);
            Time.timeScale=.12f;
            yield return Capture("FrostBolt",.56f);
            Time.timeScale=1;
            hero.rotation=savedRotation;
            yaw=priorYaw;pitch=priorPitch;
            var sample=bolts.Find(b=>b.frozen);
            if(sample!=null){Destroy(sample.body.gameObject);bolts.Remove(sample);}
            talents.ranks[(int)Talent.Ice]=0;
            BeginPlanning();
            SelectPlot(StartPad);
            yield return Capture("CampaignTowers",.52f);
            Close();
            int prepared=-1;
            bool hitArmor=false;
            Time.captureDeltaTime=.08f;
            while(!match.Finished)
            {
                Check(match.seconds<400,"timeout");
                if(talents.Choosing)
                {
                    int slot=System.Array.IndexOf(talents.options,(int)Talent.Engineer);
                    Pick(slot<0?2:slot);
                    yield return null;
                    continue;
                }
                if(match.phase==Phase.Waiting && prepared!=match.wave)
                {
                    prepared=match.wave;
                    for(int rank=0;rank<5;rank++)
                    for(int pad=0;pad<3;pad++)
                    foreach(int lane in match.Plan.lanes)
                    {
                        var p=plots[3*lane+pad];
                        int kind=(lane+pad)%3;
                        if(p.blocked || p.level!=rank || match.gold<rules.Tower(kind)[rank].cost) continue;
                        Check(Build(p,kind,rank),"purchase");
                    }
                    if(prepared==3 && hp.Alive)
                    {
                        Time.captureDeltaTime=0;
                        BeginPlanning();
                        SelectPlot(plots.Find(p=>p.level>0));
                        probeGate=match.Plan.lanes[0];
                        yield return Capture("CampaignUpgrade",.5f);
                        probeGate=-1;
                        Close();
                        Time.captureDeltaTime=.08f;
                    }
                }
                if(hp.Alive && match.phase==Phase.Fighting)
                {
                    Foe target=null;
                    float best=float.MaxValue;
                    foreach(var enemy in foes)
                    {
                        if(!enemy.hp.Alive) continue;
                        float weight=enemy.Pos.magnitude+.35f*Distance(hero.position,enemy.Pos);
                        if(weight>=best) continue;
                        target=enemy;best=weight;
                    }
                    if(target!=null)
                    {
                        var delta=target.Pos-hero.position;
                        if(delta.sqrMagnitude>.0001f)
                        {
                            hero.rotation=Quaternion.LookRotation(delta);
                            yaw=hero.eulerAngles.y;
                        }
                        float range=talents.Range(rules.spellReach);
                        if(delta.magnitude>range*.82f)
                        {
                            var dir=delta.normalized;
                            if(hero.position.magnitude<3.35f && Dot(dir,hero.position.normalized)<-.34f)
                            {
                                var tangent=Cross(up,hero.position.normalized);
                                dir=Dot(tangent,dir)>=0?tangent:-tangent;
                            }
                            PlaceHero(hero.position+dir*(rules.speed*Time.deltaTime));
                        }
                        if(delta.magnitude<=range) BeginAttack();
                    }
                }
                if(!hitArmor && lastArmorFlash>0 && Time.time-lastArmorFlash<.2f)
                {
                    hitArmor=true;
                    Time.captureDeltaTime=0;
                    Time.timeScale=.16f;
                    yield return Capture("PiercingBolt",.22f);
                    if(!talents.Choosing) Time.timeScale=1;
                    Time.captureDeltaTime=.08f;
                }
                yield return null;
            }
            Time.captureDeltaTime=0;
            Check(match.phase==Phase.Victory && receipt!=null && receipt.first && !testRun,"victory");
            var totals=match.totals;
            Check(totals.squad>0 && totals.towers[0]+totals.towers[1]+totals.towers[2]>0 &&
                Mathf.Abs(totals.Total-match.dealt)<1,"damage accounting");
            yield return Capture("CampaignDebrief",1.14f);
            Debug.Log($"ASTRA_BALANCE_OK level={stage.id} kills={match.kills} core={match.core.Value} damage={totals.Total} towerCount={match.built} reactions={totals.reactionDamage} armor={hitArmor}");
            Application.Quit(0);
        }
    }
}
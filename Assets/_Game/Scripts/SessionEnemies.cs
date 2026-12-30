using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        sealed class Foe
        {
            public Transform body;
            public Transform[] parts;
            public Animator anim;
            public Health hp;
            public Breed breed;
            public EnemyDefinition stats;
            public int lane,serial;
            public float max,wait,windup,slam,offset,motionTime,stuck;
            public float orbitLock;
            public float strikeIn,reactionReady,strideRate;
            public Vector3 strikePoint;
            public bool aimHero,veiled;
            public Renderer[] boundsParts;
            public List<(Renderer renderer,Material[] normal,Material[] ghost)> surfaces;
            public readonly StatusEffectController status=new();
            public string motion;
            public bool chasing;
            public LineRenderer warning;
            public Vector3 Pos=>body.position;
            public bool Boss=>breed==Breed.Boss;
            public bool Ranged=>breed==Breed.Archer;
            public float StrikeDelay=>Ranged?.32f:Boss?.38f:.24f;
            public void Play(string state,float duration=0)
            {
                if(motion==state && duration==0) return;
                motion=state; motionTime=duration;
                anim.CrossFadeInFixedTime(state,.09f,0,0);
            }
        }

        readonly GameObject[] models=new GameObject[6];
        readonly Stack<Foe>[] reserve=new Stack<Foe>[6];
        readonly List<(Foe foe,float end)> dying=new();
        Foe king;
        int spawnCount;
        NavMeshDataInstance floor;
        NavMeshData nav;
        NavMeshPath path;
        readonly Vector3[] corners=new Vector3[12];

        readonly Dictionary<Material,Material> sightSkins=new();
        static readonly int FocusPoint=Shader.PropertyToID("_Focus");
        static readonly int Dissolve=Shader.PropertyToID("_Dissolve");
        MaterialPropertyBlock deathBlock;
        Shader sightShader;
        Material SightMaterial(Material source)
        {
            if(sightSkins.TryGetValue(source,out var copy)) return copy;
            copy=new Material(sightShader);
            if(source.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
            else if(source.HasProperty("_MainTex")) copy.SetTexture("_BaseMap",source.GetTexture("_MainTex"));
            if(source.HasProperty("_BaseColor")) copy.SetColor("_BaseColor",source.GetColor("_BaseColor"));
            else if(source.HasProperty("_Color")) copy.SetColor("_BaseColor",source.GetColor("_Color"));
            sightSkins.Add(source,copy);
            return copy;
        }

        void SetVeil(Foe f,bool veil)
        {
            if(f.veiled==veil) return;
            if(f.surfaces==null)
            {
                f.surfaces=new();
                f.boundsParts??=f.body.GetComponentsInChildren<Renderer>(true);
                foreach(var r in f.boundsParts)
                {
                    if(!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                    Material[] normal=r.sharedMaterials;
                    var ghost=new Material[normal.Length];
                    for(int i=0;i<normal.Length;i++)
                        if(normal[i]) ghost[i]=SightMaterial(normal[i]);
                    f.surfaces.Add((r,normal,ghost));
                }
            }
            foreach(var part in f.surfaces) part.renderer.sharedMaterials=veil?part.ghost:part.normal;
            f.veiled=veil;
        }

        void ClearHeroView()
        {
            if(menu) return;
            var target=hero.position+up*1.25f;
            var delta=view.transform.position-target;
            float length=delta.magnitude;
            var ray=new Ray(view.transform.position,-delta);
            bool playing=!planning && hp.Alive && !match.Finished;
            void Check(Foe f)
            {
                bool blocked=false;
                if(playing && Dot(f.Pos-hero.position,delta)>.18f*length)
                {
                    if(f.boundsParts==null) f.boundsParts=f.body.GetComponentsInChildren<Renderer>(true);
                    foreach(var part in f.boundsParts)
                    {
                        if(!part.enabled || !(part is SkinnedMeshRenderer || part is MeshRenderer)) continue;
                        if(part.bounds.IntersectRay(ray,out float distance) && distance<length-.1f)
                        {blocked=true; break;}
                    }
                }
                SetVeil(f,blocked);
            }
            foreach(var f in foes) Check(f);
            foreach(var gone in dying)
            {
                float progress=Mathf.InverseLerp(.56f,0,gone.end-Time.time);
                if(progress<=0){Check(gone.foe);continue;}
                SetVeil(gone.foe,true);
                deathBlock??=new MaterialPropertyBlock();
                deathBlock.SetFloat(Dissolve,progress);
                foreach(var part in gone.foe.surfaces) part.renderer.SetPropertyBlock(deathBlock);
            }
            // Only friendly arcs use this material. Danger lines and area previews keep their opacity.
            if(lightningSkin) lightningSkin.SetVector(FocusPoint,new Vector4(target.x,target.y,target.z,playing?1:0));
            foreach(var skin in sightSkins.Values) skin.SetVector(FocusPoint,target);
        }

        void SetupEnemies()
        {
            sightShader=Resources.Load<Shader>("Sightline");
            for(int i=0;i<models.Length;i++)
            {
                models[i]=Resources.Load<GameObject>("Bestiary/"+rules.enemies[i].prefab);
                if(!models[i]) throw new System.InvalidOperationException("Run PrepareMonsters.Generate for "+rules.enemies[i].prefab);
                reserve[i]=new Stack<Foe>();
            }
            // Only solid geometry blocks a route. Pads and towers are passable.
            var sources=new List<NavMeshBuildSource>();
            void Box(Vector3 center,Vector3 size,int area)
            {
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.Translate(center),size=size,area=area});
            }
            Box(down*.25f,new Vector3(100,.5f,100),0);
            Box(up*2,new Vector3(3.6f,4,3.6f),1);
            foreach(var dir in routes)
                for(int sign=-1;sign<=1;sign+=2) Box(dir*45+Cross(dir,up)*4*sign+up*3,new Vector3(2,6,2),1);
            nav=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),sources,new Bounds(zero,new Vector3(104,16,104)),zero,Quaternion.identity);
            floor=NavMesh.AddNavMeshData(nav);
            path=new NavMeshPath();
        }

        void OnDestroy()
        {
            if(stage!=null) Destroy(rules);
            ReleaseLighting();
            ReleaseVillageDay();
            if(yardAtlas){yardAtlas.Release();Destroy(yardAtlas);}
            if(floraAtlas){floraAtlas.Release();Destroy(floraAtlas);}
            if(probeTarget)
            {
                if(view) view.targetTexture=null;
                probeTarget.Release();
                Destroy(probeTarget);
            }
            if(floor.valid) floor.Remove();
            if(nav) Destroy(nav);
            foreach(var skin in sightSkins.Values) Destroy(skin);
            DisposeEffects();
        }

        void Spawn()
        {
            var wave=match.CurrentWave;
            var plan=match.Plan;
            int amount=Mathf.Min(match.pending,plan.lanes.Length*wave.groupSize);
            amount=Mathf.Min(amount,rules.activeLimit-foes.Count);
            if(amount<=0) return;
            for(int i=0;i<amount;i++)
            {
                int index=plan.queue.Length-match.pending;
                int lane=plan.Lane(index);
                float offset=((index/plan.lanes.Length)%3-1)*1.6f;
                CreateEnemy(plan.queue[index],lane,offset);
                match.pending--;
            }
            match.timer=wave.groupDelay;
        }

        Foe CreateEnemy(Breed breed,int lane,float offset)
        {
            int k=(int)breed;
            Foe f;
            if(reserve[k].Count!=0) f=reserve[k].Pop();
            else
            {
                var body=Instantiate(models[k]).transform;
                f=new Foe{body=body,breed=breed,stats=rules.enemies[k],anim=body.GetComponentInChildren<Animator>()};
                if(f.Boss && stage!=null && map!=Battlefield.Forest)
                {
                    foreach(var part in body.GetComponentsInChildren<Renderer>(true)) part.enabled=false;
                    f.parts=MountGuardian(body,map==Battlefield.Pass);
                    body.name=stage.title;
                }
            }
            f.serial++;
            f.lane=lane; f.offset=offset; f.chasing=false;
            f.wait=f.windup=f.motionTime=f.stuck=0;
            f.status.Reset(breed);
            f.orbitLock=0;
            f.slam=rules.stompInterval;
            f.max=rules.EnemyHP(breed,match.wave,match.CurrentWave)*(1+.01f*VillageLedger.HealthPercent(map));
            f.hp=new Health(f.max);
            Vector3 dir=routes[lane];
            f.body.SetPositionAndRotation(dir*45+Cross(dir,up)*offset,Quaternion.LookRotation(-dir));
            f.body.gameObject.SetActive(true);
            f.anim.speed=1;
            f.anim.Rebind();
            f.strikeIn=f.reactionReady=0;
            f.strideRate=.94f+(spawnCount%7)*.02f;
            f.anim.Play("Move",0,Mathf.Repeat(++spawnCount*.618034f,1));
            f.motion="Move";
            if(f.Boss)
            {
                king=f;
                if(f.parts!=null){f.slam=3.5f;AnimateGuardian(f);}
            }
            foes.Add(f);
            return f;
        }

        void Hurt(Foe f,float damage)=>ApplyHit(f,new DamageRoll(damage));

        void ApplyHit(Foe f,DamageRoll hit)=>ResolveDamage(f,hit,-1);
        void TowerHit(Foe f,float damage,int schoolId)=>ResolveDamage(f,new DamageRoll(damage),schoolId);
        void ReactionHit(Foe f,float damage)=>ResolveDamage(f,new DamageRoll(damage),3);

        void ResolveDamage(Foe f,DamageRoll hit,int channel)
        {
            if(!f.hp.Alive || match.Finished) return;
            float applied=hit.amount*(1-f.stats.armor+f.status.ArmorReduction);
            float dealt=Mathf.Min(f.hp.Value,applied);
            if(hit.critical && dealt>0) sound.Play(Cue.Critical);
            ShowDamage(f,dealt,hit.critical);
            match.dealt+=dealt;
            if(channel<0) match.totals.squad+=dealt;
            else if(channel==3) match.totals.reactionDamage+=dealt;
            else match.totals.towers[channel]+=dealt;
            if(!f.hp.Hit(applied))
            {
                if(f.strikeIn<=0 && f.windup<=0 && f.motionTime<=0 && Time.time>=f.reactionReady &&
                    (f.Pos-hero.position).sqrMagnitude<24*24)
                {
                    f.reactionReady=Time.time+.68f;
                    f.Play("Recoil",.21f);
                }
                return;
            }
            match.kills++;
            if(f.Boss) match.bosses++;
            EndWarning(f);
            if(king==f) king=null;
            if(stage!=null && !testRun && !saveError)
                nextAwards=RollLoot(f.Boss?LootSource.Boss:f.breed==Breed.Elite?LootSource.Elite:LootSource.Common);
            DropReward(f.Pos,Random.value,f.stats.gold,f.stats.souls);
        }

        void Recycle()
        {
            for(int i=dying.Count-1;i>=0;i--)
            {
                if(Time.time<dying[i].end) continue;
                var f=dying[i].foe;
                if(f.surfaces!=null)
                    foreach(var part in f.surfaces) part.renderer.SetPropertyBlock(null);
                SetVeil(f,false);
                f.body.gameObject.SetActive(false);
                reserve[(int)f.breed].Push(f);
                dying.RemoveAt(i);
            }
        }

        void HitHero(float damage)
        {
            if(heroImmortal || !hp.Alive || immune>0 || !match.core.Alive) return;
            flash=.22f;
            sound.Play(Cue.Hurt);
            if(owner==0) immune=.32f;
            if(owner==2) immune=IsCampaign?rules.campaign.barbarianGrace:.22f;
            damage*=(1-profile.Guard)*(shieldLeft>0?profile.Ultimate.ShieldFactor:1f);
            if(!hp.Hit(damage*(1-talents.Bonus(Talent.StoneSkin)))) {Flinch();return;}
            dodgeLeft=actionEnd=0;
            stride=null;
            match.totals.deaths++;
            revive=rules.respawn;
            hero.gameObject.SetActive(false);
            Close();
        }

        bool Stomp(Foe f,float dt)
        {
            f.slam-=dt;
            if(f.windup<=0 && f.slam<=rules.warningTime)
            {
                f.windup=rules.warningTime;
                f.strikeIn=0;
                f.Play("Slam",rules.warningTime);
                SignalRift(f);
                WarnGuardian(f);
                sound.Play(Cue.Horn,Distance(hero.position,f.Pos));
            }
            if(f.windup<=0) return false;
            f.windup-=dt;
            f.warning.widthMultiplier=.13f+.1f*(1+Mathf.Sin(f.windup*24));
            riftSkin.SetFloat(ChargeId,Mathf.Clamp01(1-f.windup/rules.warningTime));
            if(f.windup>0) return true;
            f.slam=rules.stompInterval*(stage!=null && f.hp.Value<=f.max*stage.bossPhase?.67f:1);
            ResolveOmens();
            BreakGround(f);
            if(Distance(f.Pos,hero.position)<=rules.stompRadius)
                HitHero(MapDamage(rules.stompDamage));
            return true;
        }

        void Navigate(Foe f,Vector3 point,float step)
        {
            var from=f.Pos;
            var next=point;
            if(NavMesh.Raycast(from,point,out _,NavMesh.AllAreas))
            {
                if(NavMesh.SamplePosition(point,out var goal,2,NavMesh.AllAreas) &&
                   NavMesh.CalculatePath(from,goal.position,NavMesh.AllAreas,path) &&
                   path.GetCornersNonAlloc(corners)>1) next=corners[1];
            }
            next.y=0;
            var moved=MoveTowards(from,next,step);
            if(Distance(from,moved)<step*.1f) f.stuck+=Time.deltaTime;
            else f.stuck=0;
            if(f.stuck>3)
            {
                Debug.LogWarning("Rejoining lane "+f.lane);
                f.chasing=false;
                f.stuck=0;
                moved=ArenaLayout.Road(map,routes[f.lane],Mathf.Clamp(Dot(from,routes[f.lane]),4,45));
            }
            f.body.position=moved;
        }

        void TickEnemies(float dt)
        {
            for(int i=foes.Count-1;i>=0;i--)
            {
                var f=foes[i];
                TickStatuses(f,dt);
                if(!f.hp.Alive)
                {
                    f.anim.speed=1; f.Play("Die");
                    dying.Add((f,Time.time+.8f)); foes.RemoveAt(i); continue;
                }
                if(!match.core.Alive) break;
                if(f.status.Frozen.Active)
                {
                    f.anim.speed=0;
                    continue;
                }
                float slow=f.status.Slow;
                f.wait-=dt;
                f.motionTime-=dt;
                if(f.Boss)
                {
                    AnimateGuardian(f);
                    if(Stomp(f,dt)) { f.anim.speed=1; continue; }
                }
                if(f.strikeIn>0)
                {
                    f.strikeIn=Mathf.Max(0,f.strikeIn-dt);
                    if(f.strikeIn==0) LandStrike(f);
                    continue;
                }
                var lane=routes[f.lane];
                float distance=Distance(f.Pos,hero.position);
                float leash=Distance(hero.position,ArenaLayout.Road(map,lane,Mathf.Clamp(Dot(hero.position,lane),0,45)));
                float aggro=f.chasing?(f.Ranged?10:6):(f.Ranged?6:3);
                f.chasing=hp.Alive && leash<=8 && distance<=aggro;
                float radius=f.Ranged?8:f.Boss?2:1.55f;
                float reach=f.chasing?radius:radius+1.85f;
                var point=f.chasing?hero.position:zero;
                var diff=point-f.Pos;
                if(diff.sqrMagnitude>.001f)
                    f.body.rotation=Quaternion.RotateTowards(f.body.rotation,Quaternion.LookRotation(diff),dt*540);
                if(diff.magnitude>reach+.02f)
                {
                    if(f.motionTime<=0) f.Play("Move");
                    float speed=Mathf.Max(.4f,1-slow);
                    f.anim.speed=f.motion=="Move"?speed*f.strideRate:1;
                    float progress=Dot(f.Pos,lane);
                    if(!f.chasing && progress>7)
                    {
                        float waypoint=map==Battlefield.Forest?(progress>26?24:progress>14?12:5):progress-2;
                        point=ArenaLayout.Road(map,lane,waypoint,-f.offset);
                        if(map!=Battlefield.Forest && (point-f.Pos).sqrMagnitude>.001f)
                            f.body.rotation=Quaternion.LookRotation(point-f.Pos);
                    }
                    Navigate(f,point,Mathf.Min(diff.magnitude-reach,f.stats.speed*speed*dt));
                }
                else if(f.wait<=0)
                {
                    f.wait=f.stats.interval;
                    f.anim.speed=1;
                    f.Play("Hit",.7f);
                    f.strikeIn=f.StrikeDelay;
                    f.aimHero=f.chasing;
                    f.strikePoint=point;
                }
                else if(f.motionTime<=0) f.Play("Idle");
            }
        }

        float MapDamage(float damage)=>rules.EnemyDamage(damage,match.wave)*(1+.01f*VillageLedger.DamagePercent(map));

        void LandStrike(Foe f)
        {
            float damage=MapDamage(f.stats.damage);
            if(f.Ranged) EnemyShot(f.Pos+up*1.6f,f.strikePoint+up,damage,f.aimHero);
            else if(!f.aimHero) StrikeKeep(damage,f.Pos);
            else if(hp.Alive && InSwing(f,hero.position))
            {
                float taken=IsCampaign?rules.campaign.MeleeTaken(owner,f.breed):owner==0?.68f:1;
                if(taken<1 && !heroImmortal && immune<=0 && match.core.Alive) GuardFlash(f.Pos);
                HitHero(damage*taken);
                Sparks(hero.position,3,6,2.4f);
            }
        }

        void StopCombat()
        {
            foreach(var f in foes)
            {
                EndWarning(f);
                f.anim.speed=0;
            }
            animator.speed=0;
            match.pending=0;
            ClearShots();
        }
    }
}

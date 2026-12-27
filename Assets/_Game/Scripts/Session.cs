using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session : MonoBehaviour
    {
        public Rules rules;
        public Camera view;
        public GameObject[] champions;
        public Transform[] pads;
        public Transform coreGem;
        public GameObject goblin, coin, turret;
        public Material[] elements;
        public bool menu;
        static int choice;
        Match match;
        Health hp;
        Transform hero;
        Animator animator;
        Grove grove;
        Forge forge;
        float yaw, pitch=23, dash, swing, revive, immune, flash;
        float impactDelay;
        bool windingUp;
        bool paused;
        Plot selected;
        readonly List<Plot> plots=new();
        readonly List<Foe> foes=new();

        readonly Vector3[] routes={forward,right,back,left};
        readonly string[] directions={"Север","Восток","Юг","Запад"};
        readonly string[] names={"Огонь","Лёд","Молния"};
        bool Free => godPanel || menu || paused || talents.Choosing || planning || match.Finished;

        void Start()
        {
            match=new Match(rules);
            talents=new Progression(rules.growth);
            InitOptions();
            ApplyLighting(menu?Place.Stage:Terrain switch {
                Battlefield.Pass=>Place.Pass,Battlefield.Caldera=>Place.Caldera,_=>Place.Forest});
            bool returning=menu && travelWallet!=null;
            wallet=travelWallet??(isolated?new VillageLedger():VillageLedger.Read());
            travelWallet=null;
            if(menu){choice=wallet.lastHero;map=wallet.lastMap;emblems=Resources.Load<Texture2D>("BattleEmblems");}
            InitProfiles();
            InitRoster();
            if(!menu && map!=Battlefield.Forest)
                for(int i=0;i<pads.Length;i++)
                    pads[i].position=ArenaLayout.Pad(map,routes[i/3],i%3)+up*pads[i].position.y;
            grove=gameObject.AddComponent<Grove>();
            grove.Create(this);
            forge=gameObject.AddComponent<Forge>();
            forge.Landscape(this,grove);
            for(int i=0;i<champions.Length;i++)
                if(menu || i==choice) forge.Dress(champions[i].transform,i,profiles[i],menu);
            if(menu)
            {
                view.fieldOfView=49;
                view.transform.rotation=Quaternion.Euler(1.5f,0,0);
            }
            hp=new Health(MaxHp);
            foreach(var t in pads) plots.Add(new Plot{position=t.position});
            if(!menu)
            {
                SetupEnemies();
                InitCombatHUD();
                hero=champions[choice].transform;
                yaw=90*match.Plan.lanes[0];
                var facing=Quaternion.Euler(0,yaw,0);
                hero.SetPositionAndRotation(facing*new Vector3(5,0,8),facing);
                hero.gameObject.SetActive(true);
                animator=hero.GetComponentInChildren<Animator>();
            }
            SetupRunes();
            if(returning) EnterVillage();
            if(!menu && bringAlly){bringAlly=false;SpawnAlly();}
            if(!menu)
            {
                TrackCore();
                Follow();
            }
            CursorState();
        }

        void CursorState()
        {
            Cursor.lockState=Free?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=Free;
        }

        void OnDisable()
        {
            wheel?.Dispose();
            wheel=null;
            SaveDistance();
            RevertDisplay();
            if(godPanel || paused || talents?.Choosing==true) Time.timeScale=1;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
        void OnApplicationFocus(bool focus){if(focus && match!=null) CursorState();}
        void Update()
        {
            if(workshop>=0)
            {
                if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) SetWorkshop(-1);
                return;
            }
            if(HandleOptions()) return;
            var key=Keyboard.current;
            if(menu)
            {
                if(inVillage) VillageTick(key);
                return;
            }
            if(match.Finished) return;
            if(HandleGodMode(key)) return;
            if(talents.Choosing)
            {
                if(key!=null)
                {
                    if(key.digit1Key.wasPressedThisFrame) Pick(0);
                    else if(key.digit2Key.wasPressedThisFrame) Pick(1);
                    else if(key.digit3Key.wasPressedThisFrame) Pick(2);
                    else if(key.digit4Key.wasPressedThisFrame) Pick(3);
                }
                return;
            }
            if(key!=null && key.escapeKey.wasPressedThisFrame)
            {
                if(planning) Close();
                else {paused=!paused; Time.timeScale=paused?0:1; CursorState();}
                return;
            }
            if(paused) return;
            if(key!=null && (key.eKey.wasPressedThisFrame || key.bKey.wasPressedThisFrame))
            {
                if(planning) Close(); else BeginPlanning();
                return;
            }
            float dt=Time.deltaTime;
            match.seconds+=dt;
            hp.Heal(dt*talents.Bonus(Talent.Regeneration),MaxHp);
            UpdateHealthTrails(dt);
            TickEffects(dt);
            TickUltimate(dt);
            AnimateSpires();
            AnimateCore();
            coreGem.Rotate(0,40*dt,0);
            flash-=dt;
            swing-=dt;
            if(dash>0 && dash<=dt) dashReadyAt=Time.time;
            dash-=dt;
            immune-=dt;
            if(!hp.Alive)
            {
                revive-=dt;
                if(revive<=0) ReviveHero();
            }
            if(hp.Alive && !Free && key!=null)
            {
                Control(key,dt);
                if(match.wave>0 && key.spaceKey.wasPressedThisFrame) match.StartWave();
            }
            if(ally) TickAlly(dt);
            PreviewRange();
            MoveBolts(dt);
            TickModifiers(dt);
            AdvanceAttack(dt);
            if(planning) Locomotion(zero);
            if(match.phase==Phase.Waiting && (match.timer-=dt)<=0) match.StartWave();
            if(match.phase==Phase.Fighting)
            {
                if(match.core.Alive && match.pending>0 && (match.timer-=dt)<=0) Spawn();
                TickTowers(dt);
                TickEnemies(dt);
                bool clear=foes.Count==0 && match.pending==0;
                UpdateLoot(clear,dt);
                if(clear) ClearShots();
                match.Resolve(foes.Count);
                if(match.Finished) {FinishRun(); StopCombat(); Close();}
                else CheckLevel();
            }
            Follow();
        }

        void ReviveHero()
        {
            hp=new Health(MaxHp);
            hero.position=new Vector3(5,0,8);
            hero.gameObject.SetActive(true);
            immune=rules.protection;
        }

        void Control(Keyboard k,float dt)
        {
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                var delta=mouse.delta.ReadValue();
                yaw+=delta.x*.13f*prefs.sensitivity;
                pitch=Mathf.Clamp(pitch-delta.y*.11f*prefs.sensitivity,5,70);
            }
            hero.rotation=Quaternion.Euler(0,yaw,0);
            var input=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,
                                  (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            var dir=hero.rotation*input.normalized;
            float length=rules.speed*dt*(1+talents.Bonus(Talent.Steps)+profile.Speed);
            if(k.shiftKey.wasPressedThisFrame && dash<=0 && !windingUp) StartDodge(input);
            if(dodgeLeft>0)
            {
                StepDodge(dt);
                return;
            }
            Locomotion(input);
            PlaceHero(hero.position+dir*length);
            if(mouse!=null && mouse.rightButton.wasPressedThisFrame) ActivateUltimate();
            if(mouse!=null && mouse.leftButton.isPressed) BeginAttack();
        }

        void BeginAttack()
        {
            if(windingUp || swing>0 || !hp.Alive || Free || dodgeLeft>0) return;
            swing=AttackPeriod;
            windingUp=true;
            impactDelay=Mathf.Min(owner switch {1=>.20f,2=>.29f,3=>.115f,_=>.17f},swing*.45f);
            if(owner==3){bowStart=Time.time; animator.SetBool("Move",false);}
            diagonal=choice==0 && !diagonal && Time.time-lastCut<1.4f;
            lastCut=Time.time;
            actionEnd=Time.time+Mathf.Min(owner==2?.65f:owner==3?.39f:.46f,swing);
            stride=null;
            string motion=owner switch {1=>"Cast",2=>"Cleave",3=>"Shoot",_=>diagonal?"Diagonal":"Attack"};
            animator.CrossFadeInFixedTime(motion,.045f,0,0);
        }

        void AdvanceAttack(float dt)
        {
            if(!windingUp) return;
            if(!hp.Alive || planning){windingUp=false;return;}
            if((impactDelay-=dt)>0) return;
            windingUp=false;
            if(RangedHero){Cast();return;}
            Slash(1);
            if(talents.Rank(Talent.Volley)>0) echoDelay=.18f;
        }

        void Slash(float power)
        {
            sound.Play(Cue.Slash);
            var p=hero.position;
            var arc=new Vector3[13];
            float range=talents.Range(rules.reach+(owner==2?.6f:0));
            float halfArc=owner==2?90:60;
            for(int i=0;i<arc.Length;i++)
                arc[i]=p+up*(power<1?.65f:diagonal?1.95f-i*.13f:1)+Quaternion.Euler(0,(i-6)*halfArc/6,0)*hero.forward*range;
            Trail(arc,power<1?2:ElementColor());
            for(int i=0;i<arc.Length;i++) arc[i]=Lerp(p+up,arc[i],.82f)+up*.12f;
            Trail(arc,4);
            int hitsLanded=0;
            foreach(var f in foes)
            {
                var offset=f.Pos-p;
                if(f.hp.Alive && offset.magnitude<=range && Dot(offset.normalized,hero.forward)>=(owner==2?0:.5f))
                {
                    HeroImpact(f,HeroDamage()*power);
                    hitsLanded++;
                }
            }
            if(power==1 && hitsLanded>0) hp.Heal(Mathf.Min(8,4*hitsLanded),MaxHp);
        }

        readonly RaycastHit[] cameraHits=new RaycastHit[12];
        void Follow()
        {
            if(planning)
            {
                float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                view.orthographic=true;
                view.orthographicSize=Screen.height/(2*scale*MapScale);
                view.transform.SetPositionAndRotation(new Vector3((640-MapX)/MapScale,29,0),Quaternion.Euler(90,0,0));
                CullObstructions(false);
                return;
            }
            view.orthographic=false;
            var target=hero.position+up*1.8f+Quaternion.Euler(0,yaw,0)*right*.95f;
            var rot=Quaternion.Euler(pitch,yaw,0);
            var dir=rot*back;
            cameraRange=Mathf.Lerp(cameraRange,prefs.zoom,1-Mathf.Exp(-14*Time.unscaledDeltaTime));
            if(Mathf.Abs(cameraRange-prefs.zoom)<.01f) cameraRange=prefs.zoom;
            float distance=cameraRange;
            int count=Physics.SphereCastNonAlloc(target,.22f,dir,cameraHits,distance,1<<0);
            for(int i=0;i<count;i++)
            {
                var hit=cameraHits[i];
                if(hit.collider.name=="Keep" || hit.collider.name=="Bastion") continue;
                distance=Mathf.Min(distance,Mathf.Max(.4f,hit.distance-.12f));
            }
            view.transform.SetPositionAndRotation(target+dir*distance,rot);
            CullObstructions(true);
        }

        void TickTowers(float dt)
        {
            foreach(var p in plots)
            {
                if(p.level==0 || (p.cooldown-=dt)>0) continue;
                var tier=rules.Tower(p.kind)[p.level-1];
                Foe aim=null;
                float best=float.MaxValue, nearest=float.MaxValue;
                foreach(var f in foes)
                {
                    float d=Distance(f.Pos,p.position), center=f.Pos.sqrMagnitude;
                    if(!f.hp.Alive || d>tier.range || center>best || (center==best && d>=nearest)) continue;
                    aim=f; best=center; nearest=d;
                }
                if(aim==null){p.cooldown=.18f;continue;}
                p.cooldown=tier.cooldown;
                sound.Play(p.kind==0?Cue.Fire:p.kind==1?Cue.Ice:Cue.Bolt,Distance(hero.position,p.position));
                float damage=tier.damage*(1+talents.Bonus(Talent.Engineer));
                var muzzle=Discharge(p);
                if(p.kind!=0) Beam(muzzle,aim.Pos+up,p.kind,p.level);
                if(p.kind==0)
                {
                    Fireball(muzzle,aim,damage,tier.effect,p.level);
                }
                else if(p.kind==1)
                {
                    Frost(aim.Pos); Hurt(aim,damage);
                    aim.slows.Add(new Vector2(aim.breed==Breed.Boss?tier.effect*.5f:tier.effect,Time.time+rules.freeze));
                }
                else
                {
                    var hit=new HashSet<Foe>();
                    float power=damage;
                    while(aim!=null && hit.Count<tier.effect)
                    {
                        hit.Add(aim); Hurt(aim,power); power*=rules.falloff;
                        if(hit.Count>=tier.effect) break;
                        Foe next=null;
                        float reach=rules.jump;
                        foreach(var f in foes)
                        {
                            float d=Distance(aim.Pos,f.Pos);
                            if(f.hp.Alive && !hit.Contains(f) && d<=reach){next=f; reach=d;}
                        }
                        if(next!=null) Beam(aim.Pos+up,next.Pos+up,2);
                        aim=next;
                    }
                }
            }
        }

    }
}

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
        float yaw, pitch=23, dash, swing, revive, immune, flash;
        float impactDelay;
        bool windingUp;
        bool paused;
        Plot selected, nearby;
        readonly List<Plot> plots=new();
        readonly List<Foe> foes=new();

        readonly Vector3[] routes={forward,right,back,left};
        readonly string[] directions={"Север","Восток","Юг","Запад"};
        readonly string[] names={"Огонь","Лёд","Молния"};
        bool Free => menu || paused || talents.Choosing || selected!=null || match.Finished;

        void Start()
        {
            match=new Match(rules);
            talents=new Progression(rules.growth);
            if(menu)
            {
                view.fieldOfView=49;
                view.transform.rotation=Quaternion.Euler(1.5f,0,0);
                for(int i=0;i<champions.Length;i++)
                    champions[i].transform.position+=right*(i==0?-.5f:.5f);
            }
            hp=new Health(rules.heroHP);
            foreach(var t in pads) plots.Add(new Plot{position=t.position});
            if(!menu)
            {
                SetupEnemies();
                hero=champions[choice].transform;
                yaw=90*match.Plan.lanes[0];
                var facing=Quaternion.Euler(0,yaw,0);
                hero.SetPositionAndRotation(facing*new Vector3(5,0,8),facing);
                hero.gameObject.SetActive(true);
                animator=hero.GetComponentInChildren<Animator>();
                Follow();
            }
            CursorState();
        }

        void CursorState()
        {
            Cursor.lockState=Free?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=Free;
        }

        void OnDisable(){if(paused || talents?.Choosing==true) Time.timeScale=1; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;}
        void OnApplicationFocus(bool focus){if(focus && match!=null) CursorState();}
        void Close(){selected=null; CursorState();}
        void Update()
        {
            if(menu || match.Finished) return;
            var key=Keyboard.current;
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
                if(selected!=null) Close();
                else {paused=!paused; Time.timeScale=paused?0:1; CursorState();}
                return;
            }
            if(paused) return;
            float dt=Time.deltaTime;
            hp.Heal(dt*talents.Bonus(Talent.Regeneration),MaxHp);
            TickEffects(dt);
            AnimateSpires();
            coreGem.Rotate(0,40*dt,0);
            flash-=dt;
            swing-=dt;
            dash-=dt;
            immune-=dt;
            if(!hp.Alive)
            {
                revive-=dt;
                if(revive<=0)
                {
                    hp=new Health(MaxHp);
                    hero.position=new Vector3(5,0,8);
                    hero.gameObject.SetActive(true);
                    immune=rules.protection;
                }
            }
            nearby=null;
            if(hp.Alive && !Free && key!=null)
            {
                Control(key,dt);
                foreach(var p in plots)
                    if(Distance(p.position,hero.position)<=rules.interact) {nearby=p; break;}
                if(nearby!=null && key.eKey.wasPressedThisFrame){selected=nearby; CursorState();}
                if(match.wave>0 && key.spaceKey.wasPressedThisFrame) match.StartWave();
            }
            MoveBolts(dt);
            TickModifiers(dt);
            AdvanceAttack(dt);
            if(selected!=null) animator.SetBool("Move",false);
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
                if(match.Finished) {StopCombat(); Close();}
                else CheckLevel();
            }
            Follow();
        }

        void Control(Keyboard k,float dt)
        {
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                var delta=mouse.delta.ReadValue();
                yaw+=delta.x*.13f;
                pitch=Mathf.Clamp(pitch-delta.y*.11f,5,70);
            }
            hero.rotation=Quaternion.Euler(0,yaw,0);
            var input=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,
                                  (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            animator.SetBool("Move",input!=zero);
            var dir=hero.rotation*input.normalized;
            float length=rules.speed*dt*(1+talents.Bonus(Talent.Steps));
            if(k.shiftKey.wasPressedThisFrame && dash<=0)
            {
                dash=rules.dashDelay;
                length=rules.dash;
                if(dir==zero) dir=hero.forward;
                Beam(hero.position+up,hero.position+up+dir*length,1);
            }
            var p=hero.position+dir*length;
            p.x=Mathf.Clamp(p.x,-48,48); p.z=Mathf.Clamp(p.z,-48,48);
            if(p.magnitude<2.6f) p=(p==zero?right:p.normalized)*2.6f;
            hero.position=p;
            if(mouse!=null && mouse.leftButton.isPressed) BeginAttack();
        }

        void BeginAttack()
        {
            if(windingUp || swing>0 || !hp.Alive || Free) return;
            swing=rules.attackDelay/(1+talents.Bonus(Talent.Haste));
            windingUp=true;
            impactDelay=Mathf.Min(choice==1?.20f:.17f,swing*.45f);
            animator.Play(choice==1?"Cast":"Attack",0,0);
        }

        void AdvanceAttack(float dt)
        {
            if(!windingUp) return;
            if(!hp.Alive || selected!=null){windingUp=false;return;}
            if((impactDelay-=dt)>0) return;
            windingUp=false;
            if(choice==1){Cast();return;}
            Slash(1);
            if(talents.Rank(Talent.Volley)>0) echoDelay=.18f;
        }

        void Slash(float power)
        {
            var p=hero.position;
            var arc=new Vector3[13];
            float range=talents.Range(rules.reach);
            for(int i=0;i<arc.Length;i++) arc[i]=p+up*(power<1?.65f:1)+Quaternion.Euler(0,i*10-60,0)*hero.forward*range;
            Trail(arc,power<1?2:ElementColor());
            foreach(var f in foes)
            {
                var offset=f.Pos-p;
                if(offset.magnitude<=range && Dot(offset.normalized,hero.forward)>=.5f)
                    HeroImpact(f,HeroDamage()*power);
            }
        }

        void Follow()
        {
            var target=hero.position+up*1.8f+Quaternion.Euler(0,yaw,0)*right*.95f;
            var rot=Quaternion.Euler(pitch,yaw,0);
            var dir=rot*back;
            float distance=Physics.SphereCast(target,.22f,dir,out var hit,8.5f,1<<0)?
                Mathf.Max(.4f,hit.distance-.12f):8.5f;
            view.transform.SetPositionAndRotation(target+dir*distance,rot);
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
                float damage=tier.damage*(1+talents.Bonus(Talent.Engineer));
                if(p.kind!=0) Beam(p.position+up*3,aim.Pos+up,p.kind);
                if(p.kind==0)
                {
                    Fireball(p.position+up*3,aim,damage,tier.effect);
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

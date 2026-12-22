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
        bool paused;
        Plot selected, nearby;
        readonly List<Plot> plots=new();
        readonly List<Foe> foes=new();
        readonly List<Transform> loot=new();
        readonly Vector3[] routes={forward,right,back,left};
        readonly string[] directions={"СЕВЕР","ВОСТОК","ЮГ + ЗАПАД"};
        readonly string[] names={"Огонь","Лёд","Молния"};
        bool Free => menu || paused || talents.Choosing || selected!=null || match.Finished;

        void Start()
        {
            match=new Match(rules);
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
                hero=champions[choice].transform;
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

        void OnDisable(){Cursor.lockState=CursorLockMode.None; Cursor.visible=true;}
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
            hp.Heal(dt*.5f*Rank(1),MaxHp);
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
            if(selected!=null) animator.SetBool("Move",false);
            if(match.phase==Phase.Waiting && (match.timer-=dt)<=0) match.StartWave();
            if(match.phase==Phase.Fighting)
            {
                if(match.pending>0 && (match.timer-=dt)<=0) Spawn();
                TickTowers(dt);
                TickEnemies(dt);
                bool clear=foes.Count==0 && match.pending==0;
                for(int i=loot.Count-1;i>=0;i--)
                {
                    if(!clear && (!hp.Alive || Distance(loot[i].position,hero.position)>rules.pickup*(1+.25f*Rank(6)))) continue;
                    match.gold+=rules.reward;
                    match.xp+=rules.souls;
                    Destroy(loot[i].gameObject);
                    loot.RemoveAt(i);
                }
                match.Resolve(foes.Count);
                if(match.Finished) Close();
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
            float length=rules.speed*dt*(1+.05f*Rank(7));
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
            if(mouse!=null && mouse.leftButton.isPressed && swing<=0)
            {
                swing=rules.attackDelay/(1+.1f*Rank(4));
                animator.Play("Attack",0,0);
                if(choice==1){Cast();return;}
                var arc=new Vector3[13];
                for(int i=0;i<arc.Length;i++) arc[i]=p+up+Quaternion.Euler(0,i*10-60,0)*hero.forward*rules.reach;
                Trail(arc,1);
                foreach(var f in foes)
                {
                    var offset=f.Pos-p;
                    if(offset.magnitude<=rules.reach && Dot(offset.normalized,hero.forward)>=.5f)
                        Hurt(f,HeroDamage());
                }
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

        class Foe
        {
            public Transform body;
            public Health hp;
            public float wait;
            public readonly List<Vector2> slows=new();
            public Vector3 Pos=>body.position;
        }

        void Spawn()
        {
            int amount=Mathf.Min(match.pending,match.wave==0?1:2);
            for(int i=0;i<amount;i++)
            {
                var lane=routes[match.wave<2?match.wave:2+match.pending%2];
                var pos=lane*45+Cross(lane,up)*(match.pending%3-1)*1.1f;
                var t=Instantiate(goblin,pos,Quaternion.LookRotation(-lane)).transform;
                foes.Add(new Foe{body=t,hp=new Health(rules.goblinHP*(1+rules.healthScale*match.wave))});
                match.pending--;
            }
            match.timer=rules.spawnDelay;
        }

        void Hurt(Foe foe,float damage)
        {
            if(!foe.hp.Hit(damage)) return;
            match.kills++;
            loot.Add(Instantiate(coin,foe.Pos+up*.5f,Quaternion.identity).transform);
        }

        void TickEnemies(float dt)
        {
            for(int i=foes.Count-1;i>=0;i--)
            {
                var f=foes[i];
                if(!f.hp.Alive){Destroy(f.body.gameObject); foes.RemoveAt(i); continue;}
                float slow=0;
                for(int j=f.slows.Count-1;j>=0;j--)
                {
                    var s=f.slows[j];
                    if(s.y<=Time.time) f.slows.RemoveAt(j);
                    else slow=Mathf.Max(slow,s.x);
                }
                bool target=hp.Alive && Distance(f.Pos,hero.position)<3;
                var point=target?hero.position:zero;
                var diff=point-f.Pos;
                if(diff.sqrMagnitude>.001f) f.body.rotation=Quaternion.LookRotation(diff);
                f.wait-=dt;
                if(diff.magnitude>(target?1.5f:3))
                    f.body.position+=diff.normalized*(dt*rules.pace*Mathf.Max(.4f,1-slow));
                else if(f.wait<=0)
                {
                    f.wait=rules.hitDelay;
                    Beam(f.Pos+up,point+up,0);
                    var damage=rules.damage*(1+rules.damageScale*match.wave);
                    if(!target) match.core.Hit(damage);
                    else if(immune<=0)
                    {
                        flash=.18f;
                        if(hp.Hit(damage*(1-.05f*Rank(2))))
                        {
                            revive=rules.respawn;
                            hero.gameObject.SetActive(false);
                            nearby=null; Close();
                        }
                    }
                }
            }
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
                float damage=tier.damage*(1+.1f*Rank(8));
                Beam(p.position+up*3,aim.Pos+up,p.kind);
                if(p.kind==0)
                {
                    foreach(var f in foes)
                        if(Distance(aim.Pos,f.Pos)<=tier.effect) Hurt(f,damage);
                }
                else if(p.kind==1)
                {
                    Hurt(aim,damage);
                    aim.slows.Add(new Vector2(tier.effect,Time.time+rules.freeze));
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

        void Beam(Vector3 a,Vector3 b,int kind)=>Trail(new[]{a,b},kind);
        void Trail(Vector3[] points,int kind)
        {
            var line=new GameObject("Spell").AddComponent<LineRenderer>();
            line.sharedMaterial=elements[kind];
            line.startWidth=.16f; line.endWidth=.07f;
            line.positionCount=points.Length;
            line.SetPositions(points);
            Destroy(line.gameObject,.16f);
        }
    }
}

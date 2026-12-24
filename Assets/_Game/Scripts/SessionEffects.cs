using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        readonly Dictionary<Plot,Transform> spires=new();
        readonly List<(Transform tower,Transform stone,int order)> satellites=new();
        void AnimateSpires()
        {
            foreach(var pair in spires)
            {
                var plot=pair.Key;
                var crystal=pair.Value;
                float t=Time.time*2+plot.position.x;
                crystal.localPosition=up*(3.46f+.13f*Mathf.Sin(t));
                crystal.localRotation=Quaternion.Euler(0,t*24,0)*
                    (plot.kind==0?Quaternion.Euler(35,0,45):Quaternion.Euler(0,0,plot.kind==1?8:33));
            }
            foreach(var item in satellites)
            {
                float angle=Time.time*85+item.order*90;
                item.stone.localPosition=up*(3.1f+.24f*Mathf.Sin(angle*Mathf.Deg2Rad*2))+
                    Quaternion.Euler(0,angle,0)*forward*1.1f;
            }
        }

        Material hazard;
        Material danger
        {
            get
            {
                if(!hazard)
                {
                    hazard=new Material(elements[0]);
                    hazard.color=new Color(.9f,.025f,.06f);
                    hazard.SetColor("_EmissionColor",new Color(2,.012f,.02f));
                }
                return hazard;
            }
        }
        sealed class OrbShot
        {
            public Transform body;
            public Foe target;
            public int serial;
            public Vector3 last;
            public float damage,radius;
            public bool heroTarget;
        }
        readonly List<OrbShot> shots=new();
        readonly Stack<OrbShot> idleShots=new();
        readonly List<(LineRenderer ring,float until,float span,float size)> pulses=new();

        void DisposeEffects(){if(hazard) Destroy(hazard);}

        void Beam(Vector3 a,Vector3 b,int kind)
        {
            if(kind!=2){Trail(new[]{a,b},kind);return;}
            var points=new Vector3[10];
            for(int i=0;i<points.Length;i++)
                points[i]=Lerp(a,b,i/9f)+(i==0||i==9?zero:Random.insideUnitSphere*.45f);
            Trail(points,kind);
        }

        void Trail(Vector3[] points,int kind)
        {
            var line=new GameObject("Spell").AddComponent<LineRenderer>();
            line.sharedMaterial=elements[kind];
            line.startWidth=.16f; line.endWidth=.07f;
            line.positionCount=points.Length;
            line.SetPositions(points);
            Destroy(line.gameObject,.16f);
        }

        LineRenderer Ring(Vector3 center,float radius,Material material,float width)
        {
            var line=new GameObject("Rune").AddComponent<LineRenderer>();
            line.sharedMaterial=material;
            line.useWorldSpace=false;
            line.transform.position=center+up*.16f;
            line.loop=true; line.positionCount=48;
            line.widthMultiplier=width;
            for(int i=0;i<48;i++) line.SetPosition(i,Quaternion.Euler(0,7.5f*i,0)*forward*radius);
            return line;
        }

        void Shock(Vector3 center,float radius,Material mat)
        {
            var ring=Ring(center,radius,mat,.2f);
            ring.transform.localScale=one*.18f;
            pulses.Add((ring,Time.time+.37f,.37f,.24f));
        }

        void Frost(Vector3 p)
        {
            Shock(p,1.15f,elements[1]);
            for(int i=0;i<5;i++)
            {
                var off=Quaternion.Euler(0,72*i,0)*forward*.5f;
                Trail(new[]{p+off,p+off*1.6f+up*(i%2==0?1.5f:1)},1);
            }
        }

        OrbShot NewShot(Vector3 start,Material mat,float diameter)
        {
            var s=idleShots.Count==0?new OrbShot{body=Instantiate(coin).transform}:idleShots.Pop();
            s.body.position=start;
            s.body.localScale=one*diameter;
            s.body.GetComponent<Renderer>().sharedMaterial=mat;
            s.body.gameObject.SetActive(true);
            shots.Add(s);
            return s;
        }

        void Fireball(Vector3 start,Foe target,float damage,float radius)
        {
            var s=NewShot(start,elements[0],.65f);
            s.target=target;
            s.serial=target.serial;
            s.last=target.Pos+up;
            s.damage=damage;
            s.radius=radius;
        }

        void EnemyShot(Vector3 start,Vector3 point,float damage,bool heroTarget)
        {
            var s=NewShot(start,danger,.43f);
            s.target=null;
            s.last=point;
            s.damage=damage;
            s.heroTarget=heroTarget;
        }

        void ReturnShot(int i)
        {
            var shot=shots[i];
            shot.body.gameObject.SetActive(false);
            idleShots.Push(shot);
            shots.RemoveAt(i);
        }

        void ClearShots()
        {
            ResetActiveSkills();
            for(int i=shots.Count-1;i>=0;i--) ReturnShot(i);
            foreach(var bolt in bolts) Destroy(bolt.body.gameObject);
            bolts.Clear();
        }

        void TickEffects(float dt)
        {
            Recycle();
            for(int i=pulses.Count-1;i>=0;i--)
            {
                var pulse=pulses[i];
                float t=Mathf.Clamp01((pulse.until-Time.time)/pulse.span);
                pulse.ring.widthMultiplier=pulse.size*t;
                pulse.ring.transform.localScale=one*(1-.82f*t*t);
                if(t<=0){Destroy(pulse.ring.gameObject);pulses.RemoveAt(i);}
            }
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i];
                if(s.target!=null && s.target.serial==s.serial && s.target.hp.Alive) s.last=s.target.Pos+up;
                s.body.position=MoveTowards(s.body.position,s.last,dt*(s.target!=null?21:13));
                if(s.body.position!=s.last) continue;
                if(s.target!=null)
                {
                    Shock(s.last-up,s.radius,elements[0]);
                    foreach(var f in foes)
                        if(Distance(s.last-up,f.Pos)<=s.radius) Hurt(f,s.damage);
                }
                else if(s.heroTarget)
                {
                    if(Distance(hero.position,s.last-up)<=1.25f) HitHero(s.damage);
                }
                else match.core.Hit(s.damage);
                ReturnShot(i);
            }
        }
    }
}

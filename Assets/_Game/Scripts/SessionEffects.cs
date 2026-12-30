using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        sealed class TowerVisual
        {
            public Transform crystal,aura,finial,latest;
            public float builtAt,shotAt=-10;
        }
        readonly Dictionary<Plot,TowerVisual> spires=new();

        void RaiseTower(Plot plot)
        {
            if(plot.level==1)
            {
                var gem=forge.Tower(plot);
                var aura=Symbol(gem.parent,gem.position,1.56f,plot.kind,9+plot.kind);
                spires.Add(plot,new TowerVisual{crystal=gem,aura=aura,latest=gem.parent});
            }
            var tower=spires[plot];
            if(plot.level>1)
            {
                // A second purchase can arrive before the first part finishes unfolding.
                tower.latest.localScale=one;
                tower.latest=forge.Upgrade(tower.crystal,plot.kind,plot.level);
                if(plot.level==5) tower.finial=tower.latest;
            }
            tower.builtAt=Time.time;
            TrackTower(tower.crystal.parent);
            Shock(plot.position,.95f+plot.level*.3f,elements[plot.kind]);
            Sparks(plot.position+up*(plot.level==5?4.7f:2.9f),plot.kind,6+plot.level*2,2);
        }

        void AnimateSpires()
        {
            foreach(var pair in spires)
            {
                var plot=pair.Key;
                var tower=pair.Value;
                var crystal=tower.crystal;
                float age=Mathf.Clamp01((Time.time-tower.builtAt)/.39f);
                if(age<1 || tower.latest.localScale!=one)
                {
                    float lift=Mathf.SmoothStep(.35f,1,age)+.11f*Mathf.Sin(age*Mathf.PI);
                    tower.latest.localScale=age<1?new Vector3(lift,lift,lift):one;
                }
                float flash=Mathf.Clamp01(1-(Time.time-tower.shotAt)*4);
                float t=Time.time*2+plot.position.x;
                crystal.localPosition=up*(3.46f+(plot.kind==0?.045f:.13f)*Mathf.Sin(t));
                crystal.localRotation=Quaternion.Euler(0,t*(plot.kind==2?72:24),0);
                float grow=1+.048f*(plot.level-1)+.09f*flash;
                crystal.localScale=plot.kind==0?new Vector3(grow,grow+.13f*Mathf.Sin(6*t),grow):one*grow;
                if(tower.finial)
                    tower.finial.localRotation=Quaternion.Euler(0,t*(plot.kind==2?38:plot.kind==1?-12:8),0);
                tower.aura.localPosition=crystal.localPosition;
                tower.aura.rotation=view.transform.rotation;
                tower.aura.localScale=one*(1.56f+.21f*(plot.level-1)+.06f*Mathf.Sin(t*3)+.55f*flash);
            }
        }

        Vector3 Discharge(Plot plot)
        {
            var tower=spires[plot];
            tower.shotAt=Time.time;
            var muzzle=tower.crystal.position;
            if(!planning && (muzzle-view.transform.position).sqrMagnitude<26*26)
                Sparks(muzzle,plot.kind,2*plot.level,1.15f+.26f*plot.level);
            return muzzle;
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
        const float ArcherImpactRadius=1.25f;
        sealed class OrbShot
        {
            public Transform body;
            public Foe target;
            public int serial;
            public Vector3 last;
            public float damage,radius;
            public bool heroTarget;
            public Vector3 origin;
            public Transform impact,closing;
            public float distance;
        }
        readonly List<OrbShot> shots=new();
        readonly Stack<OrbShot> idleShots=new();
        readonly List<(LineRenderer ring,float until,float span,float size)> pulses=new();
        readonly Stack<LineRenderer> idleLines=new();
        readonly List<(LineRenderer line,float end,float duration)> activeLines=new();
        const int LineBudget=72;
        const int ImpactBudget=24;
        readonly Stack<MeshRenderer> idleMarks=new();
        readonly List<(MeshRenderer mark,float start,float radius,float span)> marks=new(ImpactBudget);
        MaterialPropertyBlock markTint;
        static readonly int MarkLife=Shader.PropertyToID("_Life");

        void ElementMark(Vector3 point,float radius,int kind)
        {
            if(marks.Count>=ImpactBudget || (!planning && (point-hero.position).sqrMagnitude>32*32)) return;
            if(markTint==null) markTint=new MaterialPropertyBlock();
            MeshRenderer mark;
            if(idleMarks.Count>0) mark=idleMarks.Pop();
            else
            {
                var obj=new GameObject("Element impact",typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(transform,false);
                obj.GetComponent<MeshFilter>().sharedMesh=glyph;
                mark=obj.GetComponent<MeshRenderer>();
                mark.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                mark.receiveShadows=false;
            }
            mark.sharedMaterial=fieldSkins[kind+2];
            mark.transform.SetPositionAndRotation(point+up*.22f,Quaternion.Euler(90,Time.time*117,0));
            mark.transform.localScale=one*(radius*.26f);
            mark.SetPropertyBlock(null);
            mark.enabled=true;
            marks.Add((mark,Time.time,radius,kind==1?.68f:kind==2?.46f:.52f));
        }

        void AnimateMarks()
        {
            for(int i=marks.Count-1;i>=0;i--)
            {
                var m=marks[i];
                float life=1-(Time.time-m.start)/m.span;
                if(life<=0)
                {
                    m.mark.enabled=false;
                    idleMarks.Push(m.mark);
                    marks.RemoveAt(i);
                    continue;
                }
                m.mark.transform.localScale=one*(m.radius*(1-.74f*life*life*life));
                markTint.SetFloat(MarkLife,life);
                m.mark.SetPropertyBlock(markTint);
            }
        }

        void DisposeEffects()
        {
            CloseRewardPreview();
            if(lootAtlas){lootAtlas.Release();Destroy(lootAtlas);}
            if(cacheAtlas){cacheAtlas.Release();Destroy(cacheAtlas);}
            if(towerAtlas){towerAtlas.Release();Destroy(towerAtlas);}
            ReleaseFinds();
            DisposeReactions();
            DisposeRunes();
            if(hazard) Destroy(hazard);
            if(compass) Destroy(compass);
            if(sweep) Destroy(sweep);
            if(vesselSkin) Destroy(vesselSkin);
            if(riftSkin) Destroy(riftSkin);
            if(meridianSkin) Destroy(meridianSkin);
            if(fractureSkin) Destroy(fractureSkin);
            if(prismSkin) Destroy(prismSkin);
            if(baseSkin) Destroy(baseSkin);
        }

        Material lightningSkin;
        void Beam(Vector3 a,Vector3 b,int kind,int level=1)
        {
            float width=1+.14f*(level-1);
            if(kind!=2){Trail(new[]{a,b},kind,width:width);return;}
            var points=new Vector3[10];
            for(int i=0;i<points.Length;i++)
                points[i]=Lerp(a,b,i/9f)+(i==0||i==9?zero:Random.insideUnitSphere*.45f);
            if(!lightningSkin) lightningSkin=RuneMaterial(2,-1);
            Trail(points,kind,.165f,width*.76f,lightningSkin);
            for(int i=3;i<8;i+=4)
            {
                var fork=Cross(b-a,up).normalized*(i==3?.74f:-.74f);
                Trail(new[]{points[i],points[i]+fork*.45f+up*.25f,points[i+1]+fork},kind,.115f,width*.34f,lightningSkin);
            }
            Sparks(b,2,6,2.1f);
            ElementMark(b-up,.9f*width,2);
        }

        void Trail(Vector3[] points,int kind,float duration=.18f,float width=1,Material skin=null)
        {
            if(activeLines.Count>=LineBudget) return;
            LineRenderer line;
            if(idleLines.Count>0)
            {
                line=idleLines.Pop();
                line.gameObject.SetActive(true);
            }
            else
            {
                line=new GameObject("Spell").AddComponent<LineRenderer>();
                line.transform.SetParent(transform,false);
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                line.numCornerVertices=2;
            }
            line.sharedMaterial=skin?skin:RuneMaterial(kind,0);
            line.widthMultiplier=1;
            line.startWidth=.31f*width; line.endWidth=.12f*width;
            line.positionCount=points.Length;
            line.SetPositions(points);
            activeLines.Add((line,Time.time+duration,duration));
        }

        LineRenderer Ring(Vector3 center,float radius,Material material,float width)
        {
            var line=new GameObject("Rune").AddComponent<LineRenderer>();
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            int kind=material==elements[0]?0:material==elements[1]?1:material==elements[2]?2:3;
            line.sharedMaterial=RuneMaterial(kind,0);
            line.useWorldSpace=false;
            line.transform.position=center+up*.25f;
            line.loop=true; line.positionCount=48;
            line.widthMultiplier=width;
            for(int i=0;i<48;i++) line.SetPosition(i,Quaternion.Euler(0,7.5f*i,0)*forward*radius);
            return line;
        }

        void Shock(Vector3 center,float radius,Material mat)
        {
            int kind=mat==elements[0]?0:mat==elements[1]?1:mat==elements[2]?2:3;
            Sparks(center,kind,kind==3?28:12,Mathf.Clamp(radius*1.66f,2,6));
            if(kind<3)
            {
                ElementMark(center,radius,kind);
                return;
            }
            // Red warning rings retain the exact gameplay radius even in a dense fight.
            var ring=Ring(center,radius,mat,.28f);
            ring.transform.localScale=one*.18f;
            pulses.Add((ring,Time.time+.37f,.37f,.43f));
        }

        void Frost(Vector3 p)
        {
            Shock(p,1.15f,elements[1]);
            IceBurst(p);
        }

        OrbShot NewShot(Vector3 start,Material mat,float diameter)
        {
            var s=idleShots.Count==0?new OrbShot{body=Instantiate(coin).transform}:idleShots.Pop();
            s.body.position=start;
            s.body.localScale=one*diameter;
            ShapeElement(s.body,mat==danger?3:0);
            if(!s.body.TryGetComponent<TrailRenderer>(out var tail))
            {
                tail=s.body.gameObject.AddComponent<TrailRenderer>();
                tail.time=.18f; tail.endWidth=0;
                tail.minVertexDistance=.05f;
                tail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            tail.sharedMaterial=RuneMaterial(mat==danger?3:0,0);
            tail.startWidth=diameter*.54f;
            s.body.gameObject.SetActive(true);
            tail.Clear();
            shots.Add(s);
            return s;
        }

        void Fireball(Vector3 start,Foe target,float damage,float radius,int level)
        {
            var s=NewShot(start,elements[0],.74f+.10f*level);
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
            s.origin=start;
            if(!heroTarget) return;
            // Keep the marker at the position locked in by the archer. The hero can dodge out.
            if(!s.impact)
            {
                s.impact=Symbol(transform,point,ArcherImpactRadius/.977f,3,2);
                s.impact.name="Archer impact";
                s.closing=Symbol(s.impact,point,1,3,4);
                s.closing.localRotation=Quaternion.identity;
                s.closing.localPosition=back*.01f;
            }
            s.impact.position=point-up*.83f;
            s.impact.gameObject.SetActive(true);
            s.closing.localScale=one;
            s.distance=Mathf.Max(.01f,Distance(start,point));
        }

        void ReturnShot(int i)
        {
            var shot=shots[i];
            if(shot.heroTarget) shot.impact.gameObject.SetActive(false);
            shot.heroTarget=false;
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
            TickRift();
            AnimateMarks();
            AnimateReactions();
            for(int i=activeLines.Count-1;i>=0;i--)
            {
                var effect=activeLines[i];
                float fade=(effect.end-Time.time)/effect.duration;
                if(fade>0){effect.line.widthMultiplier=fade;continue;}
                effect.line.gameObject.SetActive(false);
                idleLines.Push(effect.line);
                activeLines.RemoveAt(i);
            }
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
                if((s.last-s.body.position).sqrMagnitude>.0001f) s.body.forward=s.last-s.body.position;
                s.body.position=MoveTowards(s.body.position,s.last,dt*(s.target!=null?21:ArrowSpeed));
                if(s.heroTarget) s.closing.localScale=one*(Distance(s.body.position,s.last)/s.distance);
                if(s.body.position!=s.last) continue;
                if(s.target!=null)
                {
                    Shock(s.last-up,s.radius,elements[0]);
                    Embers(s.last-up);
                    foreach(var f in foes)
                        if(f.hp.Alive && Distance(s.last-up,f.Pos)<=s.radius)
                        {
                            TowerHit(f,s.damage,0);
                            Infuse(f,ElementType.Fire,ElementSource.Tower,s.damage);
                        }
                }
                else if(s.heroTarget)
                {
                    Sparks(s.last-up,3,5,1.8f);
                    if(Distance(hero.position,s.last-up)<=ArcherImpactRadius) HitHero(s.damage);
                }
                else StrikeKeep(s.damage,s.origin);
                ReturnShot(i);
            }
        }
    }
}

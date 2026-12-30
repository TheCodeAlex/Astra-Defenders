using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        readonly HeroProfile[] profiles=new HeroProfile[HeroNames.Length];
        HeroProfile profile;
        int owner,workshop=-1;
        float ultimateLeft,shieldLeft;
        Transform ward;
        Material wardSkin;
        float AttackPeriod=>BaseDelay(owner)/(1+talents.Bonus(Talent.Haste)+profile.Haste);
        float UltimatePeriod=>profile.Ultimate.delay;
        int spins;
        float spinDelay;

        void InitProfiles()
        {
            SyncPet();
            owner=choice;
            profile=profiles[owner];
        }

        bool ActivateUltimate()
        {
            if(Free || !hp.Alive || !UltimateAvailable || match.phase!=Phase.Fighting ||
               ultimateLeft>0 || dodgeLeft>0 || Configuring) return false;
            var center=hero.position;
            var skill=profile.Ultimate;
            if(owner==2)
            {
                windingUp=false;
                stride=null;
                float span=skill.hits==4?1.09f:.8f;
                actionEnd=Time.time+span;
                swing=Mathf.Max(swing,span);
                animator.CrossFadeInFixedTime("Spin",.04f,0,0);
                spins=skill.hits;
                spinDelay=0;
                TickUltimate(0);
            }
            else if(owner==3)
            {
                sound.Play(Cue.Bolt);
                stride=null;
                actionEnd=Time.time+.39f;
                bowStart=Time.time;
                animator.CrossFadeInFixedTime("Shoot",.04f,0,0);
                var start=center+up;
                int half=5+skill.rank;
                for(int i=-half;i<=half;i++)
                {
                    var end=start+Quaternion.Euler(0,skill.angle*.5f*i/half,0)*hero.forward*skill.radius;
                    Trail(new[]{start,end},i%2==0?4:5,.38f,skill.Mastered && Mathf.Abs(i)<=2?1.7f:1);
                }
                foreach(var f in foes)
                {
                    var delta=f.Pos-center;
                    float degrees=Angle(delta,hero.forward);
                    if(!f.hp.Alive || delta.sqrMagnitude>skill.radius*skill.radius || degrees>skill.angle*.5f) continue;
                    Sparks(f.Pos+up,ElementColor(),8,2);
                    ApplyHit(f,HeroDamage()*skill.ArrowPower(degrees));
                }
            }
            else if(owner==1)
            {
                Foe aim=null;
                float best=float.MaxValue;
                foreach(var f in foes)
                {
                    if(!f.hp.Alive) continue;
                    var offset=f.Pos-hero.position;
                    if(offset.sqrMagnitude>22*22) continue;
                    float score=offset.magnitude+12*(1-Dot(offset.normalized,hero.forward));
                    if(score<best){aim=f;best=score;}
                }
                if(aim==null) return false;
                center=aim.Pos;
                sound.Play(Cue.Bolt);
                for(int i=0;i<6;i++)
                {
                    var p=center+Quaternion.Euler(0,60*i,0)*forward*(3.1f+skill.rank*.45f);
                    Beam(p+up*11,center+up,2);
                }
                Burst(center,skill.radius,HeroDamage()*skill.power,null,2,ElementType.Lightning);
                foreach(var f in foes)
                    if(f.hp.Alive && (f.Pos-center).sqrMagnitude<=skill.radius*skill.radius)
                        f.status.SlowByMagic(skill.duration,skill.Slow(false));
            }
            else
            {
                sound.Play(Cue.Heal);
                shieldLeft=skill.duration;
                hp.Heal(skill.heal,MaxHp);
                if(!ward)
                {
                    ward=Symbol(transform,center,1.58f,4,4);
                    var shell=new GameObject("Dawn shield",typeof(MeshFilter),typeof(MeshRenderer));
                    shell.transform.SetParent(ward,false);
                    shell.transform.localPosition=back*.45f;
                    shell.transform.localScale=one*1.98f;
                    shell.GetComponent<MeshFilter>().sharedMesh=roundCore;
                    var renderer=shell.GetComponent<Renderer>();
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    wardSkin=new Material(Resources.Load<Shader>("Ward"));
                    renderer.sharedMaterial=wardSkin;
                }
                TickUltimate(0);
                Burst(center,skill.radius,HeroDamage()*skill.power,null,1);
            }
            if(skill.rank>0) SignatureFlash(center,skill);
            ultimateLeft=skill.delay;
            CameraImpulse(owner==3?.35f:.66f);
            return true;
        }

        // Draw the trained spell at its gameplay radius, leaving a clear centre for targets.
        void SignatureFlash(Vector3 center,Signature skill)
        {
            int kind=owner switch {0=>4,1=>2,2=>0,_=>5};
            int segments=owner==3?24:48;
            float start=owner==3?-skill.angle*.5f:0;
            float span=owner==3?skill.angle:360;
            var arc=new Vector3[segments+1];
            var axis=owner==3?hero.forward:forward;
            for(int i=0;i<=segments;i++)
            {
                var radial=Quaternion.Euler(0,start+span*i/segments,0)*axis;
                var point=center+up*.18f+radial*skill.radius;
                arc[i]=point;
                if(i==segments || i%6!=0) continue;
                var tangent=Cross(up,radial)*.33f;
                Trail(new[]{point-tangent,point-radial*.53f+up*.22f,point+tangent},kind,.44f,.56f);
                if(skill.Mastered) Sparks(point,owner switch {0=>1,1=>0,2=>2,_=>3},5,2.4f);
            }
            Trail(arc,kind,.45f,.34f+.12f*skill.rank);
        }

        void TickUltimate(float dt)
        {
            if(ultimateLeft>0 && ultimateLeft<=dt) ultimateReadyAt=Time.time;
            ultimateLeft=Mathf.Max(0,ultimateLeft-dt);
            shieldLeft=hp.Alive?Mathf.Max(0,shieldLeft-dt):0;
            if(!hp.Alive || match.phase!=Phase.Fighting) spins=0;
            if(spins>0 && (spinDelay-=dt)<=0)
            {
                spins--;
                spinDelay+=.29f;
                sound.Play(Cue.Slash);
                var skill=profile.Ultimate;
                Burst(hero.position,skill.radius,HeroDamage()*skill.power,null,0);
                hp.Heal(skill.heal,MaxHp);
                var arc=new Vector3[27];
                for(int i=0;i<arc.Length;i++)
                    arc[i]=hero.position+up*(.32f+spins*.53f)+Quaternion.Euler(0,i*12+spins*120,0)*forward*((3+i*.11f)*skill.radius/6);
                Trail(arc,4,.34f);
            }
            if(ward)
            {
                ward.gameObject.SetActive(shieldLeft>0);
                ward.position=hero.position+up*.29f;
                ward.rotation=Quaternion.Euler(90,Time.time*80,0);
            }
        }

        void AbilityHUD()
        {
            Color accent=owner switch {0=>Gold,1=>Lilac,2=>Amber,_=>new Color(.62f,1,.54f)};
            Ability(1134,0,"Shift",dash,rules.dashDelay,Mint,dashReadyAt,false,hp.Alive);
            Ability(1220,owner+1,"ПКМ",ultimateLeft,UltimatePeriod,accent,ultimateReadyAt,
                !UltimateAvailable,hp.Alive && match.phase==Phase.Fighting);
            for(int i=0;i<profile.Ultimate.rank;i++) Diamond(1191,612+14*i,7,accent);
            if(shieldLeft>0)
            {
                Panel(1186,570,68,23,HudGlass);
                Text(1186,569,68,$"Щит {shieldLeft:0.0}",12,Gold,true);
                Meter(1186,592,68,shieldLeft/profile.Ultimate.duration,Gold,2);
            }
        }

        void Ability(int x,int tile,string binding,float left,float period,Color tint,float readyAt,bool locked,bool active)
        {
            if(Event.current.type!=EventType.Repaint) return;
            const int y=632, size=72;
            bool available=active && !locked;
            float pulse=available && left<=0?Mathf.Clamp01(1-(Time.time-readyAt)/.42f):0;
            GUI.color=available?Color.white:new Color(.55f,.61f,.7f,1);
            Emblem(tile,x,y,size);
            GUI.color=Color.white;
            if(left>0 || pulse>0)
            {
                sweep.SetFloat("_Remaining",Mathf.Clamp01(left/period));
                sweep.SetFloat("_Flash",pulse);
                sweep.SetColor("_Tint",tint);
                Graphics.DrawTexture(new Rect(x-size/2,y-size/2,size,size),Texture2D.whiteTexture,sweep);
            }
            if(locked)
            {
                Panel(x-13,y-13,26,26,Ink);
                Emblem(7,x,y,21);
            }
            Panel(x-24,y+24,48,20,Ink);
            Text(x-24,y+22,48,binding,12,available && left<=0?tint:Muted,true);
            if(locked || left>0)
            {
                Panel(x-31,y+46,62,22,HudGlass);
                Text(x-31,y+44,62,locked?"С ур. 3":$"{Mathf.Ceil(left*10)/10:0.0} с",13,Paper,true);
            }
        }
    }
}

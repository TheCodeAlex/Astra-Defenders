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
        float UltimatePeriod=>Cooldowns[owner]*profile.Recovery;
        int spins;
        float spinDelay;

        void InitProfiles()
        {
            for(int i=0;i<profiles.Length;i++)
                profiles[i]=isolated?new HeroProfile(i):HeroProfile.Read(HeroProfile.Key(i));
            foreach(var p in profiles) p.favorite=wallet.favorite;
            owner=choice;
            profile=profiles[owner];
        }

        bool ActivateUltimate()
        {
            if(Free || !hp.Alive || !UltimateAvailable || match.phase!=Phase.Fighting ||
               ultimateLeft>0 || dodgeLeft>0 || Configuring) return false;
            var center=hero.position;
            if(owner==2)
            {
                windingUp=false;
                stride=null;
                actionEnd=Time.time+.8f;
                swing=Mathf.Max(swing,.8f);
                animator.CrossFadeInFixedTime("Spin",.04f,0,0);
                spins=3;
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
                for(int i=-5;i<=5;i++)
                {
                    var end=start+Quaternion.Euler(0,8*i,0)*hero.forward*24;
                    Trail(new[]{start,end},i%2==0?4:5,.38f);
                }
                foreach(var f in foes)
                {
                    var delta=f.Pos-center;
                    if(!f.hp.Alive || delta.sqrMagnitude>24*24 || Angle(delta,hero.forward)>40) continue;
                    Sparks(f.Pos+up,ElementColor(),8,2);
                    ApplyHit(f,HeroDamage()*6);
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
                    var p=center+Quaternion.Euler(0,60*i,0)*forward*3.1f;
                    Beam(p+up*11,center+up,2);
                }
                Burst(center,6,HeroDamage()*5.5f,null,2);
                foreach(var f in foes)
                    if(f.hp.Alive && (f.Pos-center).sqrMagnitude<=36)
                        f.slows.Add(new Vector2(f.Boss?.25f:.5f,Time.time+3));
            }
            else
            {
                sound.Play(Cue.Heal);
                shieldLeft=5;
                hp.Heal(30,MaxHp);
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
                Burst(center,5.5f,HeroDamage()*3.5f,null,1);
            }
            ultimateLeft=UltimatePeriod;
            return true;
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
                Burst(hero.position,6,HeroDamage()*1.45f,null,0);
                hp.Heal(8,MaxHp);
                var arc=new Vector3[27];
                for(int i=0;i<arc.Length;i++)
                    arc[i]=hero.position+up*(.32f+spins*.53f)+Quaternion.Euler(0,i*12+spins*120,0)*forward*(3+i*.11f);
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
            if(shieldLeft>0)
            {
                Panel(1186,570,68,23,HudGlass);
                Text(1186,569,68,$"Щит {shieldLeft:0.0}",12,Gold,true);
                Meter(1186,592,68,shieldLeft/5,Gold,2);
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

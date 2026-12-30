using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        Progression talents;
        float MaxHp=>BaseHealth(owner)+talents.Bonus(Talent.Vitality)+profile.ExtraHP;
        DamageRoll HeroDamage()=>talents.RollAttack(rules,Random.value)*profile.Damage*Power(owner)*(Time.time<rageUntil?1.25f:1);
        static readonly string[] Cards={
            "Жизненная сила","Регенерация","Целитель","Усиленное лечение","Каменная кожа",
            "Мощь","Быстрые удары","Точность","Сокрушение","Длинная рука",
            "Магнит душ","Искатель золота","Поглощение душ","Лёгкие шаги","Инженер"
        };
        static readonly string[] Units={
            " здоровья"," здоровья в секунду"," п. п. к шансу сферы","% лечения от сфер","% входящего урона",
            "% урона героя","% скорости атак"," п. п. шанса крита"," к множителю крита","% дальности атаки",
            "% радиуса сбора","% золота с врагов","% душ с врагов","% скорости бега","% урона башен"
        };

        string Describe(Talent t)
        {
            float gain=rules.growth.Gain(t);
            if(t!=Talent.Vitality && t!=Talent.Regeneration && t!=Talent.Crushing) gain*=100;
            return (t==Talent.StoneSkin?"−":"+")+
                gain.ToString("0.##",CultureInfo.InvariantCulture).Replace('.',',')+Units[(int)t];
        }

        void CheckLevel()
        {
            talents.Check(match);
            if(!talents.Choosing) return;
            sound.Play(Cue.Level);
            Time.timeScale=0; Close();
        }

        void Pick(int i)
        {
            var id=talents.Choose(i,match);
            if(id>=0) sound.Play(talents.Choosing?Cue.Level:Cue.Tap);
            if(id==(int)Talent.Vitality) hp.Heal(rules.growth.vitality,MaxHp);
            if(!talents.Choosing) {Time.timeScale=paused?0:1; CursorState();}
        }

        class Bolt
        {
            public Transform body;
            public Vector3 origin;
            public float traveled,crystalDistance;
            public bool frozen;
            public float remaining;
            public DamageRoll damage;
        }
        readonly List<Bolt> bolts=new();
        void Cast()
        {
            sound.Play(Cue.Cast);
            int rank=Rank(Talent.Volley);
            float offset=rank>0?.23f:0;
            Shoot(-offset,1);
            if(rank>0) Shoot(offset,mods.Extra(rank));
        }

        void Shoot(float offset,float power)
        {
            var position=hero.position+up+hero.right*offset;
            var muzzle=owner==3?forge.Crossbow.position+hero.forward*.92f+up*.13f+hero.right*offset:position;
            var orb=MagicOrb(muzzle,hero.rotation,ElementColor(),.65f);
            if(owner==3) grove.Quarrel(orb);
            bool frost=Rank(Talent.Ice)>0;
            if(frost) CrownBolt(orb,owner==3);
            bolts.Add(new Bolt{body=orb,frozen=frost,origin=position-up,remaining=talents.Range(rules.spellReach),damage=HeroDamage()*power});
        }
        void MoveBolts(float dt)
        {
            for(int i=bolts.Count-1;i>=0;i--)
            {
                var b=bolts[i];
                var dir=b.body.forward;
                var from=b.origin+dir*b.traveled;
                float lead=owner==3 && b.traveled==0?Mathf.Max(0,Dot(b.body.position-from,dir)):0;
                float length=Mathf.Min(b.remaining,lead+dt*rules.spellSpeed*(owner==3?1.5f:1));
                Foe aim=null;
                float nearest=float.MaxValue;
                foreach(var f in foes)
                {
                    if(!f.hp.Alive) continue;
                    float t=Mathf.Clamp(Dot(f.Pos-from,dir),0,length);
                    if(t<nearest && Distance(f.Pos,from+dir*t)<.85f) {aim=f;nearest=t;}
                }
                // Sweep the full distance from the hero so point-blank enemies cannot be skipped.
                b.traveled+=length;
                var tip=b.origin+up+dir*b.traveled;
                if(b.frozen) IceWake(b,tip);
                b.body.position=tip;
                b.remaining-=length;
                if(aim!=null)
                {
                    float piercing=IsCampaign && owner==3 && aim.breed==Breed.Armored?rules.campaign.rangerVsArmor:1;
                    if(piercing>1) ArmorFlash(aim,dir);
                    HeroImpact(aim,b.damage*piercing);
                    // The mage's basic shot splinters on contact. Secondary hits cannot proc modifiers.
                    if(owner==1)
                    {
                        foreach(var neighbour in foes)
                        {
                            if(neighbour==aim || !neighbour.hp.Alive ||
                               (neighbour.Pos-aim.Pos).sqrMagnitude>2.2f*2.2f) continue;
                            ApplyHit(neighbour,b.damage*(IsCampaign?rules.campaign.splinter:.4f));
                            PrismShard(aim.Pos,neighbour.Pos);
                        }
                    }
                    Sparks(aim.Pos+up*.62f,ElementColor(),8,2.4f);
                }
                if(aim==null && b.remaining>0) continue;
                Destroy(b.body.gameObject);
                bolts.RemoveAt(i);
            }
        }
    }
}

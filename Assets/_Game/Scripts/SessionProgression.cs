using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        Progression talents;
        float MaxHp=>rules.heroHP+talents.Bonus(Talent.Vitality);
        float HeroDamage()=>talents.Attack(rules,Random.value);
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
            Time.timeScale=0; nearby=null; Close();
        }

        void Pick(int i)
        {
            var id=talents.Choose(i,match);
            if(id==(int)Talent.Vitality) hp.Heal(rules.growth.vitality,MaxHp);
            if(!talents.Choosing) {Time.timeScale=1; CursorState();}
        }

        void ShowCards()
        {
            Frame(65,180,1150,335,Brass);
            Text(65,202,1150,"УРОВЕНЬ  "+talents.Level+"    /    Выберите улучшение",28,Gold,true);
            for(int i=0;i<3;i++)
            {
                int id=talents.options[i];
                float x=90+375*i;
                var color=id<5?Mint:id<10?Coral:Lilac; Frame(x,268,350,215,color); Diamond(x+175,268,14,color);
                Text(x,286,350,Cards[id],23,color,true);
                Text(x,338,350,Describe((Talent)id),17,Color.white,true);
                if(Button(x+20,407,310,$"[{i+1}]    Ранг   {talents.ranks[id]} → {1+talents.ranks[id]}"))
                { Pick(i); return; }
            }
        }

        class Bolt
        {
            public Transform body;
            public float remaining;
            public float damage;
        }
        readonly List<Bolt> bolts=new();
        void Cast()
        {
            var orb=Instantiate(coin,hero.position+up,hero.rotation);
            orb.GetComponent<Renderer>().sharedMaterial=elements[1];
            var wake=orb.AddComponent<TrailRenderer>();
            wake.sharedMaterial=elements[1];
            wake.time=.12f;
            wake.startWidth=.23f;
            wake.endWidth=0;
            wake.minVertexDistance=.05f;
            bolts.Add(new Bolt{body=orb.transform,remaining=talents.Range(rules.spellReach),damage=HeroDamage()});
        }

        void MoveBolts(float dt)
        {
            for(int i=bolts.Count-1;i>=0;i--)
            {
                var b=bolts[i];
                float length=Mathf.Min(b.remaining,dt*rules.spellSpeed);
                var from=b.body.position-up;
                var dir=b.body.forward;
                Foe aim=null;
                float nearest=float.MaxValue;
                foreach(var f in foes)
                {
                    if(!f.hp.Alive) continue;
                    float t=Mathf.Clamp(Dot(f.Pos-from,dir),0,length);
                    if(t<nearest && Distance(f.Pos,from+dir*t)<.85f) {aim=f;nearest=t;}
                }
                b.body.position+=dir*length;
                b.remaining-=length;
                if(aim!=null) Hurt(aim,b.damage);
                if(aim==null && b.remaining>0) continue;
                Destroy(b.body.gameObject);
                bolts.RemoveAt(i);
            }
        }
    }
}

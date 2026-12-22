using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Vector3;

namespace Astra
{
    public sealed class Progression
    {
        public int Level {get; private set;}=1;
        public int Cost=>Mathf.CeilToInt(20*Mathf.Pow(1.18f,Level-1));
        public int[] ranks=new int[9];
        public int[] options;
        public bool Choosing=>options!=null;
        public void Check(Match m)
        {
            if(Choosing || m.Finished || m.xp<Cost || Level>=25) return;
            m.xp-=Cost;
            Level++;
            var pool=new List<int>();
            for(int i=0;i<ranks.Length;i++) if(ranks[i]<4) pool.Add(i);
            options=new int[3];
            for(int category=0;category<3;category++)
            {
                var eligible=pool.FindAll(i=>i/3==category);
                if(eligible.Count==0) eligible=pool;
                int id=eligible[Random.Range(0,eligible.Count)];
                options[category]=id;
                pool.Remove(id);
            }
        }
        public int Choose(int index,Match m)
        {
            if(!Choosing || index<0 || index>2) return -1;
            var id=options[index];
            options=null;
            ranks[id]++;
            Check(m);
            return id;
        }
    }

    public partial class Session
    {
        readonly Progression talents=new();
        int Rank(int i)=>talents.ranks[i];
        float MaxHp=>rules.heroHP+25*Rank(0);
        float HeroDamage()=>rules.strike*(1+.15f*Rank(3))*
            (Random.value<rules.crit+.05f*Rank(5)?rules.multiplier:1);
        static readonly string[] Cards={"Жизненная сила","Регенерация","Каменная кожа","Мощь","Быстрые удары","Точность","Магнит душ","Лёгкие шаги","Инженер"};
        static readonly string[] Gains={"+25 здоровья","+0,5 здоровья в секунду","−5% входящего урона","+15% урона героя","+10% скорости атак","+5 п. п. шанса крита","+25% радиуса сбора","+5% скорости бега","+10% урона башен"};

        void CheckLevel()
        {
            talents.Check(match);
            if(!talents.Choosing) return;
            Time.timeScale=0; nearby=null; Close();
        }

        void Pick(int i)
        {
            var id=talents.Choose(i,match);
            if(id==0 && hp.Alive) hp.Heal(25,MaxHp);
            if(!talents.Choosing) {Time.timeScale=1; CursorState();}
        }

        void ShowCards()
        {
            Panel(65,180,1150,335,Ink);
            Text(65,202,1150,"УРОВЕНЬ  "+talents.Level+"    /    Выберите улучшение",28,Gold,true);
            for(int i=0;i<3;i++)
            {
                int id=talents.options[i];
                float x=90+375*i;
                Panel(x,268,350,215,new Color(.09f,.18f,.25f));
                Text(x,286,350,Cards[id],24,Mint,true);
                Text(x,338,350,Gains[id],19,Color.white,true);
                if(Button(x+20,407,310,$"[{i+1}]    Ранг   {Rank(id)} → {1+Rank(id)}"))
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
            bolts.Add(new Bolt{body=orb.transform,remaining=rules.spellReach,damage=HeroDamage()});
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

using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] categoryNames={"ЗДОРОВЬЕ","АТАКА","МОДИФИКАТОР АТАКИ","ПРОЧЕЕ"};
        Color Accent(Category c)=>c switch
        {
            Category.Health=>Mint,Category.Attack=>new Color(1,.52f,.42f),
            Category.Modifier=>Gold,_=>Lilac
        };

        string Title(Talent t)=>t switch
        {
            Talent.Volley=>RangedHero?"Двойной выстрел":"Эхо клинка",
            Talent.Blast=>"Ударная волна",
            Talent.Orbit=>RangedHero?"Звёздные сферы":"Вихрь клинков",
            Talent.Fire=>owner==3?"Огненный болт":RangedHero?"Огненный шар":"Огненный клинок",
            Talent.Ice=>owner==3?"Ледяной болт":RangedHero?"Ледяной шар":"Ледяной клинок",
            Talent.Spark=>owner==3?"Грозовой болт":RangedHero?"Грозовой шар":"Клинок грозы",
            Talent.Meteor=>"Огненный дождь",
            _=>Cards[(int)t]
        };

        string Details(Talent t,int rank)
        {
            switch(t)
            {
                case Talent.Volley:
                    return (RangedHero?"Второй снаряд за выстрел":"Повторный взмах через 0,18 с")+
                        $"\n{mods.Extra(rank)*100:0}% от урона атаки";
                case Talent.Blast:
                    return $"Взрыв в радиусе {mods.splashRadius:0.#} м\n{rank*mods.splashPower*100:0}% урона соседям";
                case Talent.Orbit:
                    return $"На орбите героя — {rank}\nУрон при касании {mods.orbitPower*100:0}%";
                case Talent.Fire:
                    return $"Поджог на {mods.burnSeconds} с\n{mods.burnPower*rank*100:0}% урона в секунду";
                case Talent.Ice:
                    return $"+{mods.icePower*rank*100:0}% урона при ударе\n−{mods.iceSlow*rank*100:0}% скорости на {mods.iceDuration:0.#} с";
                case Talent.Spark:
                    return $"Соседних целей — {rank}\n{mods.lightningPower*100:0}% урона в радиусе {mods.lightningRange:0.#} м";
                case Talent.Meteor:
                    return $"{rank+1} × {mods.rainPower*100:0}% урона по площади\nАвтоматически раз в {mods.rainCooldown:0.#} с";
                default: return Describe(t);
            }
        }

        // Category crests frame the larger upgrade cards.
        void Crest(float x,float y,Talent talent,Color color)
        {
            var c=Progression.Group(talent);
            Diamond(x,y,51,new Color(color.r,color.g,color.b,.34f));
            Diamond(x,y,47,Ink);
            if(c==Category.Health)
            {
                Panel(x-15,y-4,30,8,color);Panel(x-4,y-15,8,30,color);
            }
            else if(c==Category.Attack)
            {
                var old=GUI.matrix;
                RotateUI(x,y,37);
                Diamond(x,y-15,6,color);Panel(x-4,y-15,8,22,color);
                Panel(x-12,y+5,24,4,color);Panel(x-2,y+7,4,11,color);
                GUI.matrix=old;
            }
            else if(c==Category.Modifier)
            {
                Emblem(ModifierTile(talent),x,y,38);
            }
            else
            {
                Diamond(x,y,20,color);Diamond(x,y,13,Ink);
                Diamond(x,y,6,color);
            }
        }

        void ShowCards()
        {
            Panel(-1500,-1200,4300,3100,new Color(.012f,.02f,.06f,.61f));
            Frame(31,157,1218,421,Brass);
            Text(31,170,1218,"УРОВЕНЬ В МАТЧЕ   "+talents.Level,19,Gold,true);
            Text(31,201,1218,"Выберите одно улучшение",27,Paper,true);
            for(int i=0;i<Progression.Slots;i++)
            {
                Talent t=(Talent)talents.options[i];
                var group=Progression.Group(t);
                int rank=Rank(t);
                float x=53+297*i;
                var area=new Rect(x,260,282,290);
                bool hover=area.Contains(Event.current.mousePosition);
                var color=Accent(group);
                Frame(x,260,282,290,color);
                Panel(x+2,262,278,286,new Color(color.r,color.g,color.b,hover?.16f:.045f));
                Text(x,271,282,categoryNames[(int)group],14,color,true);
                Crest(x+141,335,t,color);
                Text(x,372,282,Title(t),21,Paper,true);
                string[] info=Details(t,rank+1).Split('\n');
                Text(x,410,282,info[0],16,Color.white,true);
                if(info.Length>1) Text(x,434,282,info[1],16,Color.white,true);
                for(int j=0;j<4;j++) Diamond(x+108+22*j,479,9,j<=rank?color:Ocean);
                Panel(x+12,500,258,37,hover?color:Ocean);
                Text(x,502,282,$"[ {i+1} ]     Ранг {rank} → {rank+1}",16,hover?Ink:Paper,true);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)) {Pick(i);return;}
            }
        }

        static int ModifierTile(Talent talent)=>8+(int)talent-(int)Talent.Volley;

        void PauseSkills()
        {
            int count=0;
            for(int i=(int)Talent.Volley;i<talents.ranks.Length;i++)
                if(talents.ranks[i]>0) count++;
            Frame(70,185,284,(IsCampaign?203:134)+35*count,Brass);
            Emblem(0,104,219,44);
            Text(134,204,205,"Shift   •   Рывок",15,Mint);
            Emblem(1+owner,104,269,44);
            Text(134,245,206,"ПКМ   •   "+UltimateName(owner)+(profile.Ultimate.rank>0?" +"+profile.Ultimate.rank:""),15,Gold);
            Text(134,267,206,UltimateAvailable?$"Перезарядка {UltimatePeriod:0.#} с":"С уровня героя 3",13,Muted);
            int y=309;
            for(int i=(int)Talent.Volley;i<talents.ranks.Length;i++)
            {
                var t=(Talent)i;
                if(Rank(t)==0) continue;
                Emblem(ModifierTile(t),104,y+13,24);
                Text(134,y,167,Title(t),14,Paper);
                Text(302,y,45,"×"+Rank(t),14,Gold,true);
                y+=35;
            }
            if(IsCampaign)
            {
                var tuning=rules.campaign;
                Panel(85,y+4,254,1,Brass);
                Text(85,y+10,254,"КАМПАНИЯ   •   "+HeroNames[owner],13,Gold,true);
                string perk=owner switch
                {
                    0=>$"−{100*(1-tuning.knightGuard):0}% урона от ближних атак",
                    1=>$"Осколки наносят {tuning.splinter*100:0}% урона",
                    2=>$"−{100*(1-tuning.barbarianHeavyGuard):0}% в ближнем бою с элитой и боссом",
                    _=>$"+{100*(tuning.rangerVsArmor-1):0}% урона болта по големам"
                };
                Text(80,y+36,264,perk,14,Mint,true);
            }
        }

        void SkillStatus(int y)
        {
            int x=20;
            for(int i=(int)Talent.Volley;i<talents.ranks.Length;i++)
            {
                var t=(Talent)i;
                if(Rank(t)==0) continue;
                bool rain=t==Talent.Meteor;
                int width=rain?39:28;
                Panel(x,y,width,37,HudGlass);
                Emblem(ModifierTile(t),x+width/2,y+12,19);
                if(rain && rainTimer>0)
                    Text(x,y+15,width,$"{rainTimer:0.0}",11,Paper,true);
                else
                    for(int n=0;n<Rank(t);n++) Diamond(x+width/2+(n-(Rank(t)-1)*.5f)*6,y+29,3.8f,Gold);
                x+=width+2;
            }
        }
    }
}

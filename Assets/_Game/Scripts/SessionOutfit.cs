using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        Quaternion fittingPose;
        bool turning;
        float dragX;
        void SetWorkshop(int id)
        {
            if(workshop>=0) champions[workshop].transform.rotation=fittingPose;
            turning=false;
            PreviewPose(-1);
            if(inVillage)
            {
                if(id>=0) StageCamera();
                else if(choosingHero) PortalCamera();
                else {RefreshTraveller();talking=false;VillageCamera();}
            }
            workshop=id;
            skillsTab=false;
            if(id>=0)
            {
                ShowHero(id);
                fittingPose=champions[id].transform.rotation;
            }
        }

        void TurnHero(float degrees)
        {
            champions[workshop].transform.Rotate(Vector3.up,degrees,Space.World);
        }

        void InspectHero(float x)
        {
            var ev=Event.current;
            if(ev.button!=0) return;
            var area=new Rect(x-197,147,394,365);
            if(ev.type==EventType.MouseDown && area.Contains(ev.mousePosition))
            {
                turning=true;
                dragX=ev.mousePosition.x;
                ev.Use();
            }
            if(!turning) return;
            if(ev.type==EventType.MouseDrag)
            {
                TurnHero((dragX-ev.mousePosition.x)*.8f);
                dragX=ev.mousePosition.x;
                ev.Use();
            }
            if(ev.rawType==EventType.MouseUp || ev.type==EventType.MouseLeaveWindow) turning=false;
        }

        static readonly string[,] items={
            {"Клинок зари","Шпага ветра","Латы бастиона","Панцирь стража","Перо сокола","Печать солнца"},
            {"Посох кометы","Жезл бури","Мантия жизни","Плащ сумерек","Крыло феи","Звёздные часы"},
            {"Клык горы","Секира бури","Шкура медведя","Кираса предков","Коготь рыси","Руна ярости"},
            {"Глаз ястреба","Тетива ветра","Жилет охотника","Плащ разведки","След волка","Клык дракона"}
        };
        static readonly string[] traits={"+12% урона","+15% к темпу атак","+20 здоровья","−14% урона врага","+8% бега","−20% отката ПКМ",
            "+18% урона","+10% урона\n+10% к темпу атак","+35 здоровья","+15 здоровья\n−10% урона врага","+12% бега","−25% отката ПКМ\n+6% к темпу атак"};
        static readonly string[] newSkills={"Натиск","Темп битвы","Живучесть","Стойкость","Лёгкий шаг","Второе дыхание"};
        static readonly string[] slots={"ОРУЖИЕ","ДОСПЕХ","ТАЛИСМАН"};

        bool Equip(int id,int item)
        {
            if(!menu || !profiles[id].Toggle(item)) return false;
            forge.Refresh(id,profiles[id]);
            if(!isolated) profiles[id].Save(HeroProfile.Key(id));
            sound.Play(Cue.Gold);
            return true;
        }

        bool skillsTab;
        static readonly string[] rareNames={"Обычное","Редкое","Эпическое"};
        static readonly Color[] rareColors={new(.81f,.86f,.91f),new(.39f,.8f,1),new(.87f,.62f,1)};
        static readonly string[,] lootNames={
            {"Клинок рассвета","Латы дозора","Знак льва"},
            {"Посох затмения","Оплечье мага","Сердце звезды"},
            {"Секира предков","Броня клана","Зуб медведя"},
            {"Лесной арбалет","Доспех ветра","Знак сокола"}
        };

        bool WearLoot(Spoil item)
        {
            if(!menu || workshop<0 || !profiles[workshop].Wear(item)) return false;
            forge.Refresh(workshop,profiles[workshop]);
            if(!isolated) profiles[workshop].Save(HeroProfile.Key(workshop));
            sound.Play(Cue.Gold);
            return true;
        }

        void SkillGrid(float x,HeroProfile p)
        {
            Text(x,98,642,"В каждой группе можно выбрать одно умение",15,Muted,true);
            for(int s=0;s<3;s++)
            {
                float y=135+s*126;
                Text(x+28,y,558,slots[s],14,Gold);
                for(int j=0;j<4;j++)
                {
                    int id=2*s+j%2+(j/2)*6,required=HeroProfile.Required(id);
                    bool active=p.Has(id),locked=p.Level<required;
                    float a=x+23+150*j,b=y+29;
                    var box=new Rect(a,b,144,90);
                    bool over=!locked && box.Contains(Event.current.mousePosition);
                    Color tone=locked?Muted:active?Mint:Gold;
                    Frame(a,b,144,90,over?Paper:active?Mint:Brass);
                    if(active || over) Panel(a+1,b+1,142,88,new Color(.17f,.51f,.53f,active?.23f:.14f));
                    Text(a,b+5,144,id<6?items[workshop,id]:newSkills[id-6],14,locked?Muted:Paper,true);
                    if(id==7 || id==9 || id==11)
                    {
                        label.fontSize=13;
                        label.normal.textColor=tone;
                        GUI.Label(new Rect(a,b+24,144,42),traits[id],label);
                    }
                    else Text(a,b+31,144,traits[id],13,tone,true);
                    Text(a,b+61,144,locked?$"С уровня {required}":active?(over?"Снять":"Выбрано"):"Выбрать",13,tone,true);
                    if(!locked && GUI.Button(box,GUIContent.none,GUIStyle.none)) Equip(workshop,id);
                }
            }
        }

        void GearGrid(float x,HeroProfile p)
        {
            for(int q=0;q<3;q++)
                Text(x+24+200*q,99,194,rareNames[q],16,rareColors[q],true);
            for(int s=0;s<3;s++)
            {
                float y=134+s*126;
                Text(x+26,y,540,slots[s]+"    /    "+lootNames[workshop,s],14,Paper);
                for(int q=0;q<3;q++)
                {
                    var item=new Spoil(workshop,s,q);
                    int copies=p.Copies(item);
                    bool active=p.Worn(s)==q;
                    float a=x+24+200*q,b=y+30;
                    var rect=new Rect(a,b,193,89);
                    var hover=rect.Contains(Event.current.mousePosition);
                    Color c=rareColors[q];
                    Frame(a,b,193,89,active?Mint:hover?Paper:Brass);
                    if(active) Panel(a+2,b+2,189,85,new Color(.11f,.41f,.39f,.26f));
                    if(copies==0) GUI.color=new Color(.65f,.7f,.76f,.58f);
                    LootIcon(item,a+3,b+9,68);
                    GUI.color=Color.white;
                    Text(a+65,b+5,125,copies==0?"Не найдено":"Всего  ×"+copies,13,copies>0?Paper:Muted,true);
                    Text(a+57,b+31,136,s==2?$"+{item.Bonus}% к темпу атак":item.Trait,13,c,true);
                    Text(a+65,b+58,125,copies==0?"За победу":active?(hover?"Снять":"Надето"):"Надеть",14,active?Mint:copies>0?Gold:Muted,true);
                    if(copies>0 && GUI.Button(rect,GUIContent.none,GUIStyle.none)) WearLoot(item);
                }
            }
        }

        void OutfitArt()
        {
            var p=profiles[workshop];
            bool leftSide=workshop%2==0;
            float x=leftSide?607:31,l=leftSide?408:872;
            InspectHero(l);
            var c=leftSide?Gold:Mint;
            Frame(x,26,642,668,Brass);
            for(int t=0;t<2;t++)
            {
                bool on=skillsTab==(t==1);
                float a=x+24+t*301;
                var area=new Rect(a,44,292,46);
                Panel(a,44,292,46,on||area.Contains(Event.current.mousePosition)?Ocean:Ink);
                Panel(a,87,292,3,on?Gold:Brass);
                Text(a,50,292,t==0?"Снаряжение":"Умения",19,on?Gold:Paper,true);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)) {skillsTab=t==1;sound.Play(Cue.Tap);}
            }
            if(skillsTab) SkillGrid(x,p); else GearGrid(x,p);
            Panel(x+26,516,590,1,Brass);
            Text(x+26,526,590,"ПКМ   /   "+UltimateName(workshop)+"     •     "+(p.Unlocked?"Открыто":"С уровня героя 3"),18,c);
            Text(x+26,557,590,UltimateInfo[workshop],15,Paper);
            Text(x+26,584,590,$"Перезарядка   {Cooldowns[workshop]*p.Recovery:0.#} с",14,Muted);
            Text(x+26,620,590,skillsTab?"За победы герой получает опыт. На уровень нужно 500 очков.":"За победу выпадает один предмет для случайного героя.",15,Gold);
            Text(x+26,650,590,skillsTab?"Уровни за души действуют только до конца боя.":"Повторы хранятся в запасе. Бонус даёт только надетая вещь.",14,Muted);
            Frame(l-181,41,362,105,c);
            Text(l-181,50,362,HeroNames[workshop]+"   •   УРОВЕНЬ "+p.Level,21,c,true);
            Meter(l-148,95,296,p.Max?1:(p.experience%HeroProfile.Step)/(float)HeroProfile.Step,c);
            Text(l-171,106,342,$"Побед   {p.victories}    •    "+p.Progress,14,Paper,true);
            Frame(l-182,514,364,101,Brass);
            Text(l-178,519,356,$"Здоровье  {BaseHealth(workshop)+p.ExtraHP}    •    Урон  {rules.strike*Power(workshop)*p.Damage:0.#}",16,Paper,true);
            Text(l-178,549,356,$"Атак в секунду  {(1+p.Haste)/BaseDelay(workshop):0.00}    •    Бег  {rules.speed*(1+p.Speed):0.#} м/с",14,Paper,true);
            Text(l-178,578,356,$"Защита  {p.Guard*100:0}%    •    Вращение мышью с ЛКМ",14,turning?Gold:Muted,true);
            if(Primary(l-120,631,240,"Готово")) SetWorkshop(-1);
        }
    }
}

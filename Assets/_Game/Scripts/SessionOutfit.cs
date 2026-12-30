using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        Quaternion fittingPose;
        Vector3 fittingCamera;
        bool turning;
        float dragX;
        void SetWorkshop(int id)
        {
            if(workshop>=0)
            {
                champions[workshop].transform.rotation=fittingPose;
                view.transform.position=fittingCamera;
            }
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
                fittingCamera=view.transform.position;
                // Leave space between the staff or crossbow and the left inventory panel.
                if(id%2==1)
                {
                    var screen=view.WorldToScreenPoint(champions[id].transform.position);
                    float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                    float target=Screen.width*.5f+(RightHeroCenter-640)*scale;
                    view.transform.position+=view.ScreenToWorldPoint(screen)-
                        view.ScreenToWorldPoint(new Vector3(target,screen.y,screen.z));
                }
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
        static string SkillName(int heroId,int id)=>id==Studies.Ultimate?UltimateName(heroId):id<6?items[heroId,id]:newSkills[id-6];
        static readonly string[] newSkills={"Натиск","Темп битвы","Живучесть","Стойкость","Лёгкий шаг","Второе дыхание"};
        static readonly string[] slots={"ОРУЖИЕ","ДОСПЕХ","ТАЛИСМАН"};

        bool Equip(int id,int item)
        {
            if(!menu || !profiles[id].Toggle(item)) return false;
            forge.Refresh(id,profiles[id]);
            SaveAccount();
            sound.Play(Cue.Gold);
            return true;
        }

        bool skillsTab;
        static readonly string[] rareNames={"Обычное","Редкое","Эпическое","Легендарное"};
        static readonly Color[] rareColors={new(.77f,.8f,.84f),new(.31f,1,.48f),new(.83f,.48f,1),new(1,.76f,.19f)};
        static readonly string[,] lootNames={
            {"Клинок рассвета","Латы дозора","Знак льва"},
            {"Посох затмения","Оплечье мага","Сердце звезды"},
            {"Секира предков","Броня клана","Зуб медведя"},
            {"Лесной арбалет","Доспех ветра","Знак сокола"}
        };

        bool WearLoot(Spoil item)
        {
            if(!menu || workshop<0 || item.hero!=workshop || !item.Valid) return false;
            var p=profiles[workshop];
            // Support direct legacy gains from imported profiles and isolated editor fixtures.
            int missing=p.Copies(item)-Vault.items.FindAll(a=>a.InBag(workshop) && a.Matches(item)).Count;
            while(missing-- > 0)
            {
                if(!p.RemoveSpare(item)) return false;
                var entry=new LootAward{run="legacy",level="legacy",source=LootSource.Legacy};
                entry.SetGear(item);
                if(!Vault.Collect(entry,p)) return false;
            }
            if(!Vault.Toggle(Vault.items.Find(a=>a.InBag(workshop) && a.Matches(item)),p)) return false;
            forge.Refresh(workshop,profiles[workshop]);
            SaveAccount();
            sound.Play(Cue.Gold);
            return true;
        }

        void SkillGrid(float x,HeroProfile p)
        {
            Text(x,98,642,"В каждой группе можно выбрать одно умение",15,Muted,true);
            for(int s=0;s<3;s++)
            {
                float y=135+s*126;
                Text(x+28,y,558,schools[s]+"    •    "+slots[s],14,Gold);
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
                    int rank=p.study.Rank(id);
                    string trait=new SkillBonus(id,rank).Description;
                    Text(a+7,b+5,130,SkillName(workshop,id)+(rank>0?" +"+rank:""),14,locked?Muted:Paper,true);
                    if(id==7 || id==9 || id==11)
                    {
                        FitText(label,trait,128,13);
                        label.normal.textColor=tone;
                        GUI.Label(new Rect(a,b+24,144,42),trait,label);
                    }
                    else Text(a+8,b+31,128,trait,13,tone,true);
                    Text(a,b+61,144,locked?$"С уровня {required}":active?(over?"Снять":"Выбрано"):"Выбрать",13,tone,true);
                    if(!locked && GUI.Button(box,GUIContent.none,GUIStyle.none)) Equip(workshop,id);
                }
            }
        }

        void GearGrid(float x,HeroProfile p)
        {
            for(int s=0;s<3;s++)
            {
                int y=114+s*105;
                var a=p.equippedItems[s];
                var tone=a==null?Muted:rareColors[a.rarity];
                Frame(x+25,y,592,95,a==null?Ocean:tone);
                Panel(x+30,y+4,87,87,Ocean);
                if(a!=null) LootIcon(a.Gear,x+30,y+4,87);
                else Text(x+30,y+25,87,"+",28,Muted,true);
                Text(x+135,y+6,310,slots[s],13,Muted);
                Text(x+135,y+29,310,a==null?"Слот свободен":lootNames[workshop,s]+(a.upgrade>0?"   +"+a.upgrade:""),19,tone);
                if(a!=null) Text(x+135,y+57,307,$"+{a.Power}{a.Unit}   {a.Stat}",15,Mint);
                if(Button(x+458,y+23,141,a==null?"Выбрать":"Сменить"))
                {
                    OpenBags(workshop,0);
                    bagCategory=s;
                    RefreshBag(a);
                }
            }
            if(Primary(x+26,441,590,"Открыть рюкзак")) OpenBags(workshop,0);
        }

        const float RightHeroCenter=1000;
        void OutfitArt()
        {
            var p=profiles[workshop];
            bool leftSide=workshop%2==0;
            float x=leftSide?607:31,l=leftSide?408:RightHeroCenter;
            InspectHero(l);
            var c=leftSide?Gold:Mint;
            Frame(x,26,642,668,Brass);
            for(int t=0;t<3;t++)
            {
                bool on=t==(skillsTab?1:0);
                float a=x+24+t*201;
                var area=new Rect(a,44,192,46);
                Panel(a,44,192,46,on||area.Contains(Event.current.mousePosition)?Ocean:Ink);
                Panel(a,87,192,3,on?Gold:Brass);
                Text(a,50,192,t==0?"Снаряжение":t==1?"Умения":"Склад",19,on?Gold:Paper,true);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)) {if(t==2) OpenBags(workshop,1);else skillsTab=t==1;sound.Play(Cue.Tap);}
            }
            if(skillsTab) SkillGrid(x,p); else GearGrid(x,p);
            Panel(x+26,516,590,1,Brass);
            Text(x+26,526,590,"ПКМ   /   "+UltimateName(workshop)+"     •     "+(p.Unlocked?"Открыто":"С уровня героя 3"),18,c);
            Text(x+26,557,590,SignatureInfo(workshop,p.Ultimate),15,Paper);
            Text(x+26,584,590,$"Перезарядка   {p.Ultimate.delay:0.##} с     •     Ранг +{p.Ultimate.rank}",14,Muted);
            Text(x+26,620,590,skillsTab?"За победы герой получает опыт. На уровень нужно 500 очков.":
                $"В рюкзаке {Vault.Used(false,workshop)} / {CampaignProgress.Capacity}     •     На складе для героя {account.progress.StoredFor(workshop)}",15,Gold);
            Text(x+26,650,590,skillsTab?"Улучшайте выбранные умения у Афелии в деревне.":"Откройте рюкзак для сравнения и смены предметов",14,Muted);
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

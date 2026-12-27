using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] Difficulty={"Обычная","Высокая","Суровая"};
        static readonly string[] Animals={"Без питомца","Кот Кит","Сова Луна","Медведь Бор"};
        static readonly string[] Gifts={"Бонус отключён","+10% к скорости движения и атак","+10% к урону героя","+25 к максимальному здоровью"};
        static readonly string[] Lessons={"Мастерство атаки","Быстрые удары","Сосредоточение","Закалка доспехов","Заточка оружия","Огранка талисмана"};
        static readonly string[] Gains={"% урона","% к темпу атаки","% времени отката ПКМ"," здоровья","% урона","% скорости бега"};
        static readonly int[] Amounts={5,4,4,10,4,3};
        static Color TownTint(int i)=>i switch {1=>Lilac,2=>Amber,3=>Gold,_=>Mint};

        void Treasury(float x,float y)
        {
            Frame(x,y,177,49,Brass);
            Emblem(5,x+28,y+24,33);
            Text(x+52,y+8,119,wallet.gold.ToString("N0"),20,Gold);
        }

        void VillageUI(float scale)
        {
            if(choosingHero){PortalUI();return;}
            if(visiting>0){ServiceUI();return;}
            if(visiting==0)
            {
                Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.07f,.56f));
                Frame(445,195,390,330,Brass);
                Text(445,224,390,"ЗВЁЗДНЫЙ ДОЛ",26,Gold,true);
                if(Primary(476,286,328,"Вернуться")) visiting=-1;
                if(Button(476,355,328,"Настройки")) OpenOptions();
                if(Button(476,416,328,"Главное меню")) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                return;
            }

            int near=NearStop();
            for(int i=0;i<Stops.Length;i++)
            {
                var screen=view.WorldToScreenPoint(Centre+Stops[i]+up*(i==0?5.8f:3.36f));
                float x=(screen.x-Screen.width*.5f)/scale+640;
                float y=(Screen.height*.5f-screen.y)/scale+360;
                if(screen.z<1 || y>585 || y<0 || x<73 || x>1207 || (i==0 && !gateLight.gameObject.activeSelf)) continue;
                if((x<336 || x>1002) && y<125) continue;
                var tint=TownTint(i);
                Frame(x-68,y,136,32,i==near?Gold:tint);
                Text(x-68,y+2,136,Services[i],15,tint,true);
                Diamond(x,y+34,7,tint);
            }
            Frame(24,22,248,67,Brass);
            Text(44,26,220,"ЗВЁЗДНЫЙ ДОЛ",19,Gold);
            Text(44,54,220,HeroNames[wallet.lastHero]+"   •   УР. "+profiles[wallet.lastHero].Level,13,Paper);
            Treasury(1078,22);
            if(wallet.contract || wallet.favorite!=Favorite.None)
            {
                Panel(1078,78,177,50,Ink);
                Text(1078,77,177,wallet.contract?"Ива в отряде":"Без компаньона",13,Paper,true);
                Text(1078,99,177,Animals[(int)wallet.favorite],13,Mint,true);
            }
            if(near>=0)
            {
                if(Button(462,612,356,"[ E ]    "+(near==0?"Выбрать поход":"Поговорить  •  "+TownNames[near]))) Interact();
            }
            Panel(148,676,984,34,HudGlass);
            Text(148,679,984,"WASD   Движение       E   Взаимодействие       ПКМ или Q / R   Камера       Колесо   Масштаб       Home   Сброс       Esc   Меню",14,Paper,true);
        }

        void ServiceUI()
        {
            var accent=TownTint(visiting);
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.07f,.11f));
            Frame(561,60,662,594,accent);
            Text(599,85,365,Services[visiting].ToUpperInvariant(),14,accent);
            Text(597,110,365,TownNames[visiting],33,Paper);
            Treasury(1004,99);
            Panel(598,173,587,1,Brass);
            if(visiting==4) AnimalList();
            else if(visiting==3) ContractUI();
            else LessonUI(accent);
            if(Button(598,575,176,"Назад")) visiting=-1;
            if(visiting<0) return;
            bool paid=Time.unscaledTime-celebrated<1.6f;
            string note=visiting==4?"Бонус действует для всех героев":"Золото дают за победы на картах";
            Text(791,584,403,paid?(visiting==4?"Выбор сохранён":visiting==3?"Ива вступила в отряд":"Улучшение применено"):note,15,paid?Mint:Muted,true);
        }

        void LessonUI(Color tint)
        {
            bool smith=visiting==2;
            for(int i=0;i<4;i++)
            {
                int x=597+149*i;
                Frame(x,196,141,46,i==client?tint:Brass);
                Text(x,205,141,HeroNames[i],15,i==client?tint:Muted,true);
                if(GUI.Button(new Rect(x,196,141,46),GUIContent.none,GUIStyle.none))
                {client=i;celebrated=-10;sound.Play(Cue.Tap);}
            }

            var p=profiles[client];
            for(int n=0;n<3;n++)
            {
                var item=(Lesson)(n+(smith?3:0));
                int y=261+70*n,k=(int)item;
                int rank=VillageLedger.Rank(p,item);
                bool selected=item==lesson,full=rank==VillageLedger.Limit;
                var area=new Rect(598,y,588,64);
                Frame(598,y,588,64,selected?tint:Ocean);
                if(selected || area.Contains(Event.current.mousePosition)) Panel(600,y+2,584,60,Ocean);
                for(int j=0;j<3;j++) Diamond(625+j*16,y+32,9,j<rank?tint:Muted*.47f);
                Text(685,y+2,330,Lessons[k],17,selected?tint:Paper);
                string sign=item==Lesson.Focus?"−":"+";
                Text(685,y+30,363,(rank>0?sign:"")+rank*Amounts[k]+(full?"":$"  →  {sign}{(rank+1)*Amounts[k]}")+Gains[k],14,Muted);
                Text(1036,y+17,143,item==Lesson.Focus && !p.Unlocked?"С уровня 3":full?"Максимум":VillageLedger.Price(rank)+" зол.",15,Gold,true);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none)){lesson=item;celebrated=-10;sound.Play(Cue.Tap);}
            }
            int level=VillageLedger.Rank(p,lesson),price=VillageLedger.Price(level);
            if(Button(598,493,263,smith?"Снаряжение":"Выбрать умения"))
            {SetWorkshop(client);skillsTab=!smith;return;}
            string why=lesson==Lesson.Focus && !p.Unlocked?"Нужен уровень героя 3":level>=VillageLedger.Limit?"Высший ранг":
                price>wallet.gold?$"Не хватает {price-wallet.gold} зол.":null;
            if(why!=null) Text(876,500,304,why,17,Gold,true);
            else if(Primary(878,490,308,"Улучшить   •   "+price)) Purchase();
        }

        void ContractUI()
        {
            Frame(597,209,589,196,Brass);
            Emblem(4,674,300,99);
            Text(755,236,415,"Ива   •   Арбалетчица",24,Gold);
            Text(755,287,421,"Следует за героем и атакует ближайшего врага.",15,Paper);
            Text(755,331,410,$"Урон {AllyHit}    •    Дальность {AllyRange} м    •    Раз в {AllyPeriod:0.0} с",15,Mint);
            Text(598,430,588,"Контракт действует один бой на любой карте.",17,Paper,true);
            if(wallet.contract) Text(598,494,588,"Ива уже в отряде",20,Mint,true);
            else if(wallet.gold<VillageLedger.HireFee) Text(598,494,588,$"Цена {VillageLedger.HireFee}   •   Не хватает {VillageLedger.HireFee-wallet.gold} зол.",18,Gold,true);
            else if(Primary(711,484,360,"Нанять   •   "+VillageLedger.HireFee+" золота")) Purchase();
        }

        void AnimalIcon(int i,float x,float h,Color color)
        {
            Diamond(x,h,30,color);
            if(i==3) Panel(x-15,h-12,30,25,color);
            for(int side=-1;side<=1;side+=2)
            {
                Diamond(x+side*13,h-11,i==3?15:11,color);
                if(i==2) Diamond(x+side*8,h-1,12,Paper);
                if(i==1){Panel(x+side*16-6,h+4,12,2,Paper);Panel(x+side*15-5,h+8,10,1,Paper);}
                Diamond(x+side*8,h-1,5,Ink);
            }
            Diamond(x,h+7,6,Ink);
        }

        void AnimalList()
        {
            Text(598,188,590,"Выберите питомца. Он будет рядом в деревне и в бою.",17,Paper);
            for(int i=1;i<=3;i++)
            {
                int y=241+(i-1)*90;
                bool active=(int)wallet.favorite==i;
                var rect=new Rect(598,y,588,80);
                Frame(598,y,588,80,active?Mint:Brass);
                if(active || rect.Contains(Event.current.mousePosition)) Panel(600,y+2,584,76,Ocean);
                var color=i==1?Gold:i==2?Lilac:Amber;
                float x=648,h=y+41;
                AnimalIcon(i,x,h,color);
                Text(701,y+7,305,Animals[i],20,active?Mint:Paper);
                Text(701,y+39,382,Gifts[i],15,Muted);
                Text(1030,y+23,154,active?"Выбрано":"Выбрать",16,active?Mint:Gold,true);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none)) ChooseFavorite((Favorite)i);
            }
            if(wallet.favorite!=Favorite.None && Button(598,511,220,"Отпустить питомца")) ChooseFavorite(Favorite.None);
        }

        void PortalUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.08f,.18f));
            Frame(35,42,357,535,Brass);
            Text(62,68,295,"ЗАЩИТНИК",23,Gold);
            for(int id=0;id<4;id++)
            {
                int y=124+93*id;
                bool active=id==choice;
                Rect box=new Rect(56,y,315,82);
                Frame(56,y,315,82,active?Gold:Ocean);
                if(active || box.Contains(Event.current.mousePosition)) Panel(59,y+2,309,78,Ocean);
                Emblem(id+1,95,y+41,54);
                Text(135,y+10,233,HeroNames[id],17,active?Gold:Paper);
                Text(135,y+39,230,$"Ур. {profiles[id].Level}   •   {profiles[id].Progress}",14,Muted);
                if(GUI.Button(box,GUIContent.none,GUIStyle.none)) SelectHero(id);
            }
            if(Button(56,508,315,"Снаряжение и умения")) {SetWorkshop(choice);return;}
            if(Event.current.type==EventType.Repaint)
                PreviewPose(new Rect(425,96,411,424).Contains(Event.current.mousePosition)?choice:-1);
            Text(404,51,444,"ВРАТА АСТРЫ",32,Ink,true);
            Text(404,48,444,"ВРАТА АСТРЫ",32,Paper,true);
            Frame(436,528,390,76,Gold);
            Text(436,534,390,HeroNames[choice],20,Gold,true);
            Text(436,567,390,WeaponLabels[choice],15,Paper,true);
            Panel(436,610,390,67,Ink);
            Text(436,643,390,Animals[(int)wallet.favorite],14,Gold,true);
            Text(417,613,427,wallet.contract?"Ива отправится с вами":"Без компаньона",17,wallet.contract?Mint:Muted,true);
            Frame(863,42,382,535,Brass);
            Text(890,68,330,"КАРТА   /   20 ВОЛН",23,Gold);
            for(int i=0;i<3;i++)
            {
                int y=124+i*82;
                var tint=i==0?Mint:i==1?school[1]:Amber;
                var rect=new Rect(884,y,340,71);
                bool active=(int)map==i;
                Frame(884,y,340,71,active?tint:Ocean);
                if(active || rect.Contains(Event.current.mousePosition)) Panel(887,y+2,334,67,Ocean);
                for(int j=0;j<3;j++) Diamond(904+j*13,y+35,7,j<=i?tint:Muted*.4f);
                Text(961,y+6,258,MapNames[i],18,active?tint:Paper);
                Text(961,y+35,260,Difficulty[i]+"   •   "+Paths[i],13,Muted);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none)) {map=(Battlefield)i;sound.Play(Cue.Tap);}
            }
            Text(879,373,350,map==Battlefield.Forest?"Базовые характеристики врагов":
                $"Враги   •   +{VillageLedger.HealthPercent(map)}% здоровья    +{VillageLedger.DamagePercent(map)}% урона",15,Paper,true);
            Panel(887,416,334,1,Brass);
            Text(882,423,344,"ЗА ПОБЕДУ",15,Gold,true);
            var p=profiles[choice];
            int xp=Mathf.Min(HeroProfile.MaxXP-p.experience,VillageLedger.Experience(map,.75f,10));
            Emblem(5,923,476,34);
            Text(948,459,129,"+"+VillageLedger.Reward(map),21,Gold);
            Text(1011,461,210,p.Max?"Макс. уровень":"≈ "+xp+" опыта",18,Mint,true);
            Text(882,503,344,"Опыт зависит от здоровья Ядра",14,Muted,true);
            Text(882,525,344,"и числа построенных башен",14,Muted,true);
            if(Button(35,610,231,"В деревню")) {LeavePortal();return;}
            if(Primary(863,607,382,"Начать")) StartSelected();
        }
    }
}

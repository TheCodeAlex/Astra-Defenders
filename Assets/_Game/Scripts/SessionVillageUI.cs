using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] Difficulty={"Обычная","Высокая","Суровая"};

        void Treasury(float x,float y)
        {
            Frame(x,y,177,49,Brass);
            Emblem(5,x+28,y+24,33);
            Text(x+52,y+8,119,wallet.gold.ToString("N0"),20,Gold);
        }

        void VillageUI(float scale)
        {
            if(choosingHero){PortalUI();return;}
            if(visiting>=0)
            {
                Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.07f,.56f));
                if(visiting==0)
                {
                    Frame(445,195,390,330,Brass);
                    Text(445,224,390,"ЗВЁЗДНЫЙ ДОЛ",26,Gold,true);
                    if(Primary(476,286,328,"Вернуться")) visiting=-1;
                    if(Button(476,355,328,"Настройки")) OpenOptions();
                    if(Button(476,416,328,"Главное меню")) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                }
                else ServiceUI();
                return;
            }

            int near=NearStop();
            for(int i=0;i<Stops.Length;i++)
            {
                var screen=view.WorldToScreenPoint(Centre+Stops[i]+up*(i==0?5.72f:3.24f));
                float x=(screen.x-Screen.width*.5f)/scale+640;
                float y=(Screen.height*.5f-screen.y)/scale+360;
                if(i==3) x+=22;
                if(screen.z<1 || y>592 || x<75 || x>1205 || (i==0 && !gateLight.gameObject.activeSelf)) continue;
                y=Mathf.Max(22,y);
                var color=i==0?Mint:i==1?Lilac:i==2?Amber:Gold;
                Frame(x-73,y,146,34,i==near?Gold:color);
                Text(x-73,y+3,146,Services[i],15,color,true);
                Diamond(x,y+36,7,color);
            }
            Frame(24,22,248,67,Brass);
            Text(44,26,220,"ЗВЁЗДНЫЙ ДОЛ",19,Gold);
            Text(44,54,220,HeroNames[wallet.lastHero]+"   •   УР. "+profiles[wallet.lastHero].Level,13,Paper);
            Treasury(1078,22);
            if(wallet.contract)
            {
                Panel(1078,78,177,30,Ink);
                Text(1078,80,177,"Ива в отряде",15,Mint,true);
            }
            if(near>=0)
            {
                if(Button(472,624,336,"[ E ]    "+(near==0?"Выбрать поход":"Поговорить"))) Interact();
            }
            else
            {
                Panel(433,635,414,39,Ink);
                Text(433,639,414,"Подойдите к порталу или жителю",16,Paper,true);
            }
            Text(26,660,375,"WASD   •   Движение       Esc   •   Меню",16,Paper);
        }

        static readonly string[] Lessons={"Мастерство атаки","Быстрые удары","Сосредоточение","Закалка доспехов"};
        static readonly string[] Gains={"% урона","% к темпу атаки","% времени отката ПКМ"," здоровья"};

        void ServiceUI()
        {
            bool hire=visiting==3,armor=visiting==2;
            Color tint=hire?Mint:armor?Amber:Lilac;
            Frame(290,116,700,488,tint);
            Text(326,145,410,hire?"Ива   /   Наёмница":armor?"Бран   /   Кузнец":"Элира   /   Наставница",26,Paper);
            Treasury(778,138);
            if(hire) Text(322,216,635,"Контракт действует до конца следующего боя на любой карте.",17,Paper,true);
            else
            {
                for(int i=0;i<4;i++)
                {
                    int x=322+160*i;
                    Frame(x,212,155,48,i==client?tint:Brass);
                    Text(x,222,155,HeroNames[i],15,i==client?tint:Muted,true);
                    if(GUI.Button(new Rect(x,212,155,48),GUIContent.none,GUIStyle.none))
                    {client=i;sound.Play(Cue.Tap);}
                }
            }

            var p=profiles[client];
            int rank=VillageLedger.Rank(p,lesson);
            bool locked=!hire && lesson==Lesson.Focus && !p.Unlocked;
            bool full=hire?wallet.contract:rank>=VillageLedger.Limit;
            int price=hire?VillageLedger.HireFee:VillageLedger.Price(rank);
            Panel(322,282,635,141,Ocean);
            Emblem(hire?4:armor?1:client+1,388,350,84);
            Text(451,294,496,hire?"Арбалетчица на один поход":Lessons[(int)lesson],22,tint);
            if(hire)
            {
                Text(451,337,492,"Ива следует за героем и стреляет по ближайшим врагам.",15,Paper);
                Text(451,369,492,$"Урон {AllyHit}    •    Дальность {AllyRange} м    •    Интервал {AllyPeriod:0.0} с",16,Paper);
            }
            else
            {
                int boost=armor?10:lesson==Lesson.Power?5:4;
                string sign=lesson==Lesson.Focus?"−":"+";
                Text(451,335,492,$"Ранг {rank} / {VillageLedger.Limit}     •     {sign}{rank*boost}"+
                    (full?"":$"  →  {sign}{(rank+1)*boost}")+Gains[(int)lesson],17,Paper);
                Text(451,369,492,"Постоянный бонус для выбранного героя",15,Muted);
                if(!armor)
                {
                    if(Button(792,291,67,"‹")) lesson=(Lesson)(((int)lesson+2)%3);
                    if(Button(875,291,67,"›")) lesson=(Lesson)(((int)lesson+1)%3);
                    for(int i=0;i<3;i++) Diamond(847+i*18,395,7,i==(int)lesson?tint:Muted);
                }
            }
            if(!hire && Button(322,442,270,armor?"Снаряжение":"Выбрать умения"))
            {SetWorkshop(client);skillsTab=!armor;return;}
            if(locked) Text(607,449,353,"Откроется на уровне героя 3",17,Muted,true);
            else if(full) Text(607,449,353,hire?"Ива в отряде":"Высший ранг",19,Mint,true);
            else if(wallet.gold<price) Text(607,449,353,$"Цена {price}   •   Не хватает {price-wallet.gold}",17,Gold,true);
            else if(Primary(608,439,349,(hire?"Нанять":"Улучшить")+"   •   "+price+" золота")) Purchase();
            if(Button(322,524,184,"Назад")) visiting=-1;
            Text(539,533,420,"Золото дают за победы на картах",15,Muted,true);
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
            Panel(436,610,390,39,Ink);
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

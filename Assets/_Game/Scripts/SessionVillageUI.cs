using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] Difficulty={"Обычная","Высокая","Суровая"};
        static readonly string[] Animals={"Без питомца","Кот Кит","Сова Луна","Медведь Бор","Лиса Искра","Заяц Снежок"};
        static readonly string[] Lessons={"Мастерство атаки","Быстрые удары","Сосредоточение","Закалка доспехов","Владение оружием","Огранка талисмана"};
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
            if(gardenOpen){GardenUI();return;}
            if(yardOpen){YardUI();return;}
            if(choosingHero){PortalUI();return;}
            if(visiting>0){ServiceUI();return;}
            if(visiting==0)
            {
                Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.07f,.56f));
                Frame(445,195,390,330,Brass);
                Text(445,224,390,"ЗВЁЗДНЫЙ ДОЛ",26,Gold,true);
                if(Primary(476,286,328,"Вернуться")) visiting=-1;
                if(Button(476,355,328,"Настройки")) OpenOptions();
                if(Button(476,416,328,"Главное меню")){SaveAccount();UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");}
                return;
            }

            int near=NearStop();
            System.Span<Rect> badges=stackalloc Rect[Stops.Length+1];
            int shown=0;
            for(int i=0;i<=Stops.Length;i++)
            {
                bool depot=i==Stops.Length;
                if(depot && account.village.lots[0].Original && (view.transform.position.z<Centre.z+DepotDoor.z || view.transform.forward.z>0)) continue;
                var screen=view.WorldToScreenPoint(Centre+(depot?DepotDoor:Stops[i])+up*(i==0?5.8f:depot && account.village.lots[0].Original?7.2f:3.36f));
                float x=(screen.x-Screen.width*.5f)/scale+640;
                float y=(Screen.height*.5f-screen.y)/scale+360;
                if(screen.z<1 || y>585 || y<0 || x<73 || x>1207 || (i==0 && !gateLight.gameObject.activeSelf)) continue;
                // Looking straight down a street can align a distant shop with the portal.
                // Raise the second label just enough to retain a clear view of both.
                var area=new Rect(x-72,y,144,44);
                for(int j=0;j<shown;j++)
                {
                    if(!area.Overlaps(badges[j])) continue;
                    area.y=badges[j].y-area.height-2;
                    j=-1;
                }
                if(area.y<4 || y-area.y>96 || x<285 && area.y<(gardenBed?260:150) || x>1002 && area.y<125) continue;
                badges[shown++]=area;
                y=area.y;
                var tint=TownTint(i);
                Frame(x-68,y,136,32,i==near?Gold:tint);
                Text(x-68,y+2,136,depot?"Склад":Services[i],15,tint,true);
                Diamond(x,y+34,7,tint);
            }
            Frame(24,22,248,67,Brass);
            Text(44,26,220,"ЗВЁЗДНЫЙ ДОЛ",19,Gold);
            Text(44,54,220,HeroNames[wallet.lastHero]+"   •   УР. "+profiles[wallet.lastHero].Level,13,Paper);
            Treasury(1078,22);
            VillageClockUI();
            if(gardenBed && Button(24,151,248,"[ G ]   Сад   •   "+Farm.Ready(gardenBook)+" / "+Farm.slots.Length)) OpenGarden();
            if(wallet.contract || wallet.favorite!=Favorite.None)
            {
                Panel(1078,78,177,50,Ink);
                Text(1078,77,177,wallet.contract?HiredName+" в отряде":"Без компаньона",13,Paper,true);
                Text(1078,99,177,PetName(wallet.favorite),13,Mint,true);
            }
            if(near>=0)
            {
                if(Button(462,612,356,"[ E ]    "+(near==Architect?"Торен  •  Строить":near==0?"Выбрать поход":near==Stops.Length?"Открыть склад":near==Stops.Length+2?"Магический сад":near>Stops.Length?"Мастерская":"Поговорить  •  "+TownNames[near]))) Interact();
            }
        }

        void ServiceUI()
        {
            if(visiting==5){NurseryUI();return;}
            if(visiting==3){RecruitmentUI();return;}
            if(visiting==4){SanctuaryUI();return;}
            if(SmithOpen){SmithUI();return;}
            if(AcademyOpen){AcademyUI();return;}
            var accent=TownTint(visiting);
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.07f,.11f));
            Frame(561,60,662,594,accent);
            Text(599,85,365,visiting==2?"КУЗНЕЦ    •    МАСТЕРСТВО":Services[visiting].ToUpperInvariant(),14,accent);
            Text(597,110,365,TownNames[visiting],33,Paper);
            Treasury(1004,99);
            Panel(598,173,587,1,Brass);
            LessonUI(accent);
            if(Button(598,575,176,"Назад")) visiting=-1;
            if(visiting<0) return;
            if(visiting==1)
            {
                if(Button(802,575,382,"К развитию умений")) OpenAcademy(client);
                return;
            }
            if(visiting==2)
            {
                if(Button(802,575,382,"К заточке предметов"))
                {
                    smithMastery=false;
                    RebuildSmith(smithItem);
                }
                return;
            }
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



        void AnimalIcon(int i,float x,float h,Color color)
        {
            Diamond(x,h,30,color);
            if(i==3) Panel(x-15,h-12,30,25,color);
            for(int side=-1;side<=1;side+=2)
            {
                Diamond(x+side*13,h-11,i==3?15:11,color);
                if(i==2) Diamond(x+side*8,h-1,12,Paper);
                if(i==4){Diamond(x+side*11,h+6,10,Paper);Diamond(x+side*13,h-16,8,color);}
                if(i==5){Panel(x+side*12-4,h-29,9,20,color);Panel(x+side*12-2,h-27,5,13,Lilac);}
                if(i==1){Panel(x+side*16-6,h+4,12,2,Paper);Panel(x+side*15-5,h+8,10,1,Paper);}
                Diamond(x+side*8,h-1,5,Ink);
            }
            Diamond(x,h+7,6,Ink);
        }

        void PortalUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.08f,.18f));
            Frame(35,42,357,568,Brass);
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
            StorageButton();
            if(!portraitCheck && Event.current.type==EventType.Repaint)
                PreviewPose(new Rect(425,96,411,424).Contains(Event.current.mousePosition)?choice:-1);
            Text(404,51,444,"ВРАТА АСТРЫ",32,Ink,true);
            Text(404,48,444,"ВРАТА АСТРЫ",32,Paper,true);
            Frame(436,528,390,76,Gold);
            Text(436,534,390,HeroNames[choice],20,Gold,true);
            Text(436,567,390,WeaponLabels[choice],15,Paper,true);
            Panel(436,610,390,67,Ink);
            Text(436,643,390,PetName(wallet.favorite),14,Gold,true);
            Text(417,613,427,wallet.contract?HiredName+" отправится с вами":"Без компаньона",17,wallet.contract?Mint:Muted,true);
            Frame(863,42,382,535,Brass);
            if(Button(879,55,111,"Кампания")) classicTab=endlessTab=false;
            if(Button(997,55,111,"Классика")) {classicTab=true;endlessTab=false;}
            if(Button(1115,55,114,"Выживание")) {classicTab=false;endlessTab=true;}
            Panel(endlessTab?1115:classicTab?997:879,104,111,3,Gold);
            if(endlessTab) EndlessPanel();
            else if(classicTab) ClassicPanel();
            else ChapterPanel();
            if(Button(35,623,151,"В деревню")) {LeavePortal();return;}
            if(Button(196,623,196,"Добыча  •  "+Vault.chests.Count)) OpenTreasury();
            if(Primary(863,607,382,"Начать"))
            {
                if(endlessTab) StartEndless();
                else if(classicTab) StartSelected();
                else StartCampaign();
            }
        }

        void ClassicPanel()
        {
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
            Text(882,499,344,"Классический режим   •   20 волн",14,Muted,true);
            string archive=account.archive[choice];
            var old=string.IsNullOrEmpty(archive)?null:JsonUtility.FromJson<BestRun>(archive);
            Text(882,530,344,old==null?(records[choice]==null?"Рекордов пока нет":BestLabel(choice)):
                $"Архив   •   Волн {old.waves}   •   Врагов {old.kills}",14,Gold,true);
        }
    }
}

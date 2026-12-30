using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] categories={"Оружие","Броня","Талисманы","Ресурсы","Растения","Расходники","Трофеи"};
        static readonly string[] bagOrders={"Вручную","По редкости","По цене","По названию"};
        static readonly string[] itemOrigins={"Противник","Элита","Босс","Уровень","Первая победа","Глава","Повтор","Кузница","Классика","Наследие","Выживание","Сад"};
        readonly List<LootAward> bagRows=new();
        int bagHero,bagZone,bagPage,bagPages,bagCategory,bagGrade,bagSort,bagSize,bagUsed,bagReserve;
        int bagAmount;
        bool bagsOpen,bagDrag,bagMine;
        LootAward grabbed;
        Vector2 bagStart;
        string bagMessage,bagDialog;
        float bagNoticeUntil;
        HeroProfile BagProfile=>profiles[bagHero];
        bool ManualBag=>bagZone!=2 && bagCategory<0 && bagGrade<0 && bagSort==0 && !bagMine;
        string ItemName(LootAward a)=>a.IsGear?lootNames[a.hero,a.slot]:book.Get(a.kind).title;
        string PowerText(LootAward a)=>$"+{a.Power}{a.Unit}   {a.Stat}";

        void OpenBags(int id,int zone)
        {
            if(!menu) return;
            bagsOpen=true;
            bagHero=id;
            bagNoticeUntil=0;
            bagDialog=null;
            SelectZone(zone);
            sound.Play(Cue.Tap);
        }

        void CloseBags()
        {
            bagsOpen=false;
            bagDialog=null;
            grabbed=null;
            bagDrag=false;
            selectedReward=null;
            if(SmithOpen) RebuildSmith(smithItem);
            if(inVillage && workshop<0 && !choosingHero && visiting<0) RefreshTraveller();
        }

        void SelectZone(int zone)
        {
            bagZone=zone;
            bagGrade=bagCategory=-1;
            bagSort=bagPage=0;
            bagMine=false;
            grabbed=null;
            bagDrag=false;
            RefreshBag(null);
        }

        void RefreshBag(LootAward select)
        {
            bagRows.Clear();
            bagSize=bagZone==0?CampaignProgress.Capacity:Vault.StorageLimit;
            bagUsed=0;
            bagReserve=0;
            foreach(var a in Vault.items)
            {
                if(a.pending) bagReserve++;
                if(!(bagZone==2?a.pending:bagZone==1?a.stored && !a.pending:a.InBag(bagHero))) continue;
                bagUsed++;
                if(bagCategory>=0 && a.Category!=bagCategory || bagGrade>=0 && a.Grade(book)!=bagGrade ||
                    bagMine && a.IsGear && a.hero!=bagHero) continue;
                bagRows.Add(a);
            }
            bagRows.Sort((a,b)=>{
                int result=bagSort switch {
                    1=>b.Grade(book).CompareTo(a.Grade(book)),
                    2=>b.Price(book).CompareTo(a.Price(book)),
                    3=>string.Compare(ItemName(a),ItemName(b),System.StringComparison.Ordinal),
                    _=>0};
                return result!=0?result:a.cell.CompareTo(b.cell);
            });
            bagPages=Mathf.Max(1,((ManualBag?bagSize:bagRows.Count)+23)/24);
            int index=select==null?-1:bagRows.IndexOf(select);
            if(index>=0) bagPage=(ManualBag?select.cell:index)/24;
            bagPage=Mathf.Clamp(bagPage,0,bagPages-1);
            selectedReward=index>=0?select:null;
            if(selectedReward==null)
                for(int i=0;i<24;i++) if(BagCell(i)!=null){selectedReward=BagCell(i);break;}
        }

        LootAward BagCell(int i)
        {
            int k=bagPage*24+i;
            if(!ManualBag) return k<bagRows.Count?bagRows[k]:null;
            foreach(var a in bagRows) if(a.cell==k) return a;
            return null;
        }

        void BagNotice(string text)
        {
            bagMessage=text;
            bagNoticeUntil=Time.unscaledTime+2.6f;
        }
        void BagChanged(string message,LootAward focus=null)
        {
            forge.Refresh(bagHero,BagProfile);
            if(visiting==2 && bagHero==wallet.lastHero) outfitChanged=true;
            SaveAccount();
            sound.Play(Cue.Gold);
            RefreshBag(focus);
            BagNotice(message);
        }
        void TakeItem(LootAward a,bool store)
        {
            if(saveError) return;
            if(a.worn){BagNotice("Сначала снимите предмет");return;}
            if(!store && a.IsGear && a.hero!=bagHero){BagNotice("Выберите героя   •   "+HeroNames[a.hero]);return;}
            if(!Vault.Transfer(a,BagProfile,store)){BagNotice(store?"Склад заполнен":"В рюкзаке нет места");return;}
            BagChanged(store?"Перенесено на склад":"В рюкзаке   •   "+HeroNames[bagHero]);
        }
        void EquipCopy(LootAward a)
        {
            if(saveError || !Vault.Toggle(a,BagProfile)) return;
            BagChanged(a.worn?"Надето   •   "+ItemName(a):"Предмет снят",a);
        }

        void AskBag(string action)
        {
            if(saveError) return;
            bagDialog=action;
            bagAmount=action=="Разделить"?selectedReward.quantity/2:1;
        }
        void ApplyBagAction()
        {
            var a=selectedReward;
            var action=bagDialog;
            bagDialog=null;
            if(saveError || action==null) return;
            if(action=="Расширить")
            {
                if(Vault.Expand(wallet)) BagChanged("Вместимость склада увеличена на 24",a);
                else BagNotice("Недостаточно золота или достигнут предел");
                return;
            }
            if(a==null) return;
            if(action=="Продать")
            {
                int value=a.Price(book)*bagAmount;
                if(Vault.Sell(a,BagProfile,wallet,bagAmount)) BagChanged($"Продано   •   +{value} золота",a);
                else BagNotice("Снимите предмет или проверьте казну");
            }
            if(action=="Усилить")
            {
                if(Vault.ImproveCharm(a,BagProfile,wallet)) BagChanged("Усилено   •   "+PowerText(a),a);
                else BagNotice("Недостаточно золота");
            }
            if(action=="Разделить")
            {
                var copy=Vault.Split(a,bagAmount);
                if(copy==null){BagNotice("Нужна свободная ячейка");return;}
                BagChanged("Стопка разделена",copy);
            }
        }

        void BagModal()
        {
            Panel(-1500,-1200,4300,3100,new Color(.012f,.02f,.045f,.84f));
            var a=selectedReward;
            bool expand=bagDialog=="Расширить",sell=bagDialog=="Продать",split=bagDialog=="Разделить";
            Frame(388,193,504,336,Gold);
            Text(402,215,476,expand?"Расширить склад":split?"Разделить стопку":bagDialog+" предмет",25,Gold,true);
            Text(407,263,466,expand?$"{Vault.StorageLimit}  →  {Vault.StorageLimit+24} ячеек":ItemName(a),20,Paper,true);
            int max=expand?1:split?a.quantity-1:sell?a.quantity:1;
            if(max>1)
            {
                if(Button(440,313,62,"−")) bagAmount=Mathf.Max(1,bagAmount-1);
                Text(507,319,141,$"{bagAmount} / {max}",20,Mint,true);
                if(Button(652,313,62,"+")) bagAmount=Mathf.Min(max,bagAmount+1);
                if(Button(724,313,114,"Макс.")) bagAmount=max;
            }
            else Text(418,314,444,expand?"Доступно всем героям":a.IsGear?HeroNames[a.hero]+"   •   "+PowerText(a):"Количество   1",15,Mint,true);
            string price=expand?$"Стоимость   {Vault.ExpansionCost} золота":sell?$"В казну   +{a.Price(book)*bagAmount} золота":
                split?$"Две стопки   {a.quantity-bagAmount}   и   {bagAmount}":$"Ранг +{a.upgrade+1}   •   Стоимость {a.ForgeCost} золота";
            Text(414,381,452,price,17,Paper,true);
            if(Button(423,445,207,"Отмена")) bagDialog=null;
            if(Primary(650,442,207,bagDialog??"Готово")) ApplyBagAction();
        }

        void BagIcon(LootAward a,float x,float y,float size)
        {
            if(a.IsGear) LootIcon(a.Gear,x,y,size);
            else ResourceIcon(a.kind,x,y,size);
        }

        static Rect TileAt(int n)=>new(222+n%6*106,177+n/6*98,97,90);
        static Rect ZoneTab(int index)=>new(232+index*204,45,190,53);

        void BagPointer(Event ev)
        {
            int cell=-1;
            for(int i=0;i<24;i++) if(TileAt(i).Contains(ev.mousePosition)) cell=i;
            if(ev.type==EventType.MouseDown && cell>=0)
            {
                var a=BagCell(cell);
                if(a==null) return;
                selectedReward=a;
                if(ev.button==1) TakeItem(a,bagZone==0);
                else if(ev.button==0)
                {
                    if(ev.clickCount>1 && a.IsGear && bagZone==0) EquipCopy(a);
                    else {grabbed=a;bagStart=ev.mousePosition;}
                }
                ev.Use();
            }
            if(grabbed==null) return;
            if(ev.type==EventType.MouseDrag)
            {
                bagDrag|=(ev.mousePosition-bagStart).sqrMagnitude>25;
                ev.Use();
            }
            if(ev.type==EventType.MouseLeaveWindow){grabbed=null;bagDrag=false;return;}
            if(ev.rawType!=EventType.MouseUp) return;
            var source=grabbed;
            grabbed=null;
            if(bagDrag && !saveError)
            {
                bagDrag=false;
                if(ZoneTab(1).Contains(ev.mousePosition)) TakeItem(source,true);
                else if(ZoneTab(0).Contains(ev.mousePosition)) TakeItem(source,false);
                else if(new Rect(888,477,331,60).Contains(ev.mousePosition) && source.IsGear && bagZone==0) EquipCopy(source);
                else if(cell>=0)
                {
                    var dest=BagCell(cell);
                    if(!ManualBag && (dest==null || dest.kind!=source.kind || source.IsGear)) BagNotice("Для перемещения выберите «Вручную» без фильтров");
                    else if(Vault.Place(source,dest?.cell??(bagPage*24+cell)))
                        BagChanged("Размещение сохранено",source.quantity>0?source:dest);
                }
            }
            bagDrag=false;
            ev.Use();
        }

        void DrawBagTile(int i)
        {
            var a=BagCell(i);
            var r=TileAt(i);
            float x=r.x,y=r.y;
            bool hover=r.Contains(Event.current.mousePosition);
            Panel(x,y,97,90,hover?Ocean:new Color(.055f,.104f,.176f));
            if(a==null)
            {
                Panel(x+9,y+87,79,1,Ocean);
                Diamond(x+48,y+44,6,new Color(.19f,.3f,.4f,.42f));
                return;
            }
            Color c=rareColors[a.Grade(book)];
            bool selected=a==selectedReward;
            Panel(x,y,97,90,new Color(c.r,c.g,c.b,selected?.19f:hover?.15f:.07f));
            float glow=.16f+.065f*Mathf.Sin(3*Time.unscaledTime+i);
            for(int j=1;j<=3;j++)
            {
                var shade=new Color(c.r,c.g,c.b,glow/j);
                Panel(x+j,y+j,97-2*j,2,shade);Panel(x+j,y+88-j,97-2*j,2,shade);
                Panel(x+j,y+j,2,90-2*j,shade);Panel(x+95-j,y+j,2,90-2*j,shade);
            }
            for(int j=0;j<2;j++)
            {
                Panel(x,y+88*j,97,2,c);
                Panel(x+96*j,y,1,90,c);
            }
            if(selected) Diamond(x+49,y,8,Gold);
            BagIcon(a,x+9,y+4,79);
            if(a.IsGear)
            {
                Emblem(a.hero+1,x+15,y+16,24);
                if(a.upgrade>0) Text(x+60,y+2,33,"+"+a.upgrade,14,Gold,true);
                if(a.worn)
                {
                    Panel(x+14,y+66,69,20,Ink);
                    Text(x+14,y+64,69,"Надето",12,Mint,true);
                }
            }
            else
            {
                Panel(x+51,y+64,44,22,Ink);
                Text(x+51,y+62,44,"×"+a.quantity,14,Paper,true);
            }
            for(int n=0;n<=a.Grade(book);n++) Diamond(x+9+n*9,y+83,5,c);
        }

        void InspectBagItem()
        {
            var a=selectedReward;
            Frame(872,117,374,552,Brass);
            if(a==null)
            {
                CacheIcon(FirstChest,954,169,208);
                Text(890,398,338,"Нет выбранного предмета",19,Gold,true);
                Text(890,444,338,bagZone==2?"Все награды размещены":"Выберите вещь или смените фильтр",15,Muted,true);
                return;
            }
            int grade=a.Grade(book);
            var tone=rareColors[grade];
            Text(896,131,326,rareNames[grade]+"    •    "+categories[a.Category],15,tone,true);
            for(int i=0;i<32;i++)
            {
                float t=i*Mathf.PI/16;
                Diamond(1059+Mathf.Cos(t)*106,249+Mathf.Sin(t)*68,i%8==0?7:3,i%8==0?tone:tone*.55f);
            }
            if(rewardTarget && displayedReward==a) GUI.DrawTexture(new Rect(971,158,176,176),rewardTarget);
            else BagIcon(a,984,166,150);
            Text(889,332,340,ItemName(a)+(a.IsGear && a.upgrade>0?"  +"+a.upgrade:""),22,Paper,true);
            Text(891,367,336,(a.IsGear?HeroNames[a.hero]:"Стопка "+a.quantity+" / "+a.StackSize(book))+
                "   •   "+itemOrigins[(int)a.source],15,Muted,true);
            Panel(906,402,306,1,Brass);
            if(a.IsGear)
            {
                var old=BagProfile.equippedItems[a.slot];
                int diff=a.Power-(old?.Power??0);
                Text(891,409,336,PowerText(a),18,tone,true);
                string delta=a.hero!=bagHero?"Для другого героя":a.worn?"Сейчас надето":
                    old==null?"Слот свободен":$"Надето +{old.Power}{a.Unit}   •   Разница {diff:+0;-0;0}{a.Unit}";
                Text(892,441,334,delta,15,a.hero!=bagHero || diff<0?Coral:Mint,true);
            }
            else
            {
                Text(893,409,332,book.Get(a.kind).description,15,Paper,true);
                Text(893,441,332,"Можно передать любому герою",14,Mint,true);
            }
            if(bagZone==2)
            {
                if(Primary(897,483,325,"В рюкзак")) TakeItem(a,false);
                if(Button(897,552,325,"На склад")) TakeItem(a,true);
                Text(894,620,330,"Освободите место для получения",14,Muted,true);
                return;
            }
            if(bagZone==0 && a.IsGear)
            {
                if(Primary(897,483,325,a.worn?"Снять":"Надеть")) EquipCopy(a);
                if(a.slot!=2)
                {
                    if(visiting==2 && workshop<0)
                    {
                        if(Button(897,549,158,"К Брайну"))
                        {
                            client=bagHero;
                            smithMastery=false;
                            smithItem=a;
                            CloseBags();
                        }
                    }
                    else Text(893,557,166,a.upgrade==SmithBook.Limit?"Макс. ранг":"Заточка у Брайна",13,Gold,true);
                }
                else if(a.upgrade<3)
                {
                    if(Button(897,549,158,"Усилить  "+a.ForgeCost+" зол.")) AskBag("Усилить");
                }
                else Text(897,557,158,"Макс. ранг",15,Gold,true);
                if(!a.worn && Button(1065,549,157,"На склад")) TakeItem(a,true);
                if(a.worn) Text(1065,557,157,"Экипировано",14,Mint,true);
            }
            else
            {
                if(Primary(897,483,325,bagZone==0?"На склад":"В рюкзак")) TakeItem(a,bagZone==0);
                if(!a.IsGear && a.quantity>1)
                {
                    if(Button(897,549,325,"Разделить стопку")) AskBag("Разделить");
                }
                else Text(890,558,338,a.IsGear?"Для усиления заберите в рюкзак":"Для деления нужно 2 предмета",14,Muted,true);
            }
            if(a.worn) Text(894,618,330,"Снимите для продажи или переноса",14,Muted,true);
            else if(Button(897,608,325,$"Продать   •   {a.Price(book)} зол. за 1")) AskBag("Продать");
        }

        void BagsArt()
        {
            Panel(-1500,-1200,4300,3100,new Color(.009f,.023f,.047f,.87f));
            Frame(16,18,1248,684,Brass);
            bool blocked=bagDialog!=null;
            GUI.enabled=!blocked;
            if(!blocked) BagPointer(Event.current);
            Text(40,47,181,"ИНВЕНТАРЬ",23,Gold,true);
            for(int i=0;i<3;i++)
            {
                var r=ZoneTab(i);
                bool on=i==bagZone;
                var c=on?Gold:Muted;
                if(on || r.Contains(Event.current.mousePosition)) Panel(r.x,r.y,r.width,51,Ocean);
                string title=i==0?"Рюкзак":i==1?"Склад":"Резерв  "+bagReserve;
                if(bagDrag && i<2 && i!=bagZone)
                {
                    c=Mint;
                    title=i==1?"На склад":"В рюкзак";
                }
                Text(r.x,r.y+10,r.width,title,19,c,true);
                Panel(r.x,r.y+51,r.width,on?3:1,c);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){SelectZone(i);sound.Play(Cue.Tap);}
            }
            Treasury(887,44);
            if(Button(1087,44,156,"Назад  Esc")) CloseBags();

            Frame(37,117,167,464,Ocean);
            Text(43,131,155,"КАТЕГОРИИ",15,Gold,true);
            for(int i=-1;i<categories.Length;i++)
            {
                float y=170+(i+1)*50;
                var rect=new Rect(43,y,154,43);
                bool on=bagCategory==i;
                if(on || rect.Contains(Event.current.mousePosition)) Panel(rect.x,y,154,43,Ocean);
                Diamond(58,y+21,on?8:4,on?Gold:Muted);
                Text(73,y+7,120,i<0?"Все":categories[i],15,on?Paper:Muted);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    bagCategory=i;
                    bagPage=0;
                    RefreshBag(null);
                }
            }
            if(Button(222,117,194,bagGrade<0?"Редкость   •   Все":rareNames[bagGrade]))
            {bagGrade=bagGrade==rareNames.Length-1?-1:bagGrade+1;bagPage=0;RefreshBag(null);}
            if(Button(427,117,204,bagOrders[bagSort]))
            {bagSort=(bagSort+1)%bagOrders.Length;bagPage=0;RefreshBag(null);}
            if(bagZone==0) Text(639,125,211,$"Мест   {bagUsed} / {bagSize}",17,bagUsed>=bagSize?Coral:Mint,true);
            else if(Button(641,117,208,bagMine?"Для героя":"Все герои"))
            {bagMine=!bagMine;bagPage=0;RefreshBag(null);}
            for(int i=0;i<24;i++) DrawBagTile(i);
            if(bagRows.Count==0)
            {
                Panel(312,335,447,52,Ink);
                Text(312,344,447,bagUsed==0?"Здесь пока пусто":"Нет вещей по этому фильтру",19,Muted,true);
            }
            if(bagZone==1)
            {
                Text(222,580,172,$"{bagUsed} / {bagSize} мест",15,bagUsed>=bagSize?Coral:Mint,true);
                if(Button(403,571,219,$"+24   •   {Vault.ExpansionCost} зол.")) AskBag("Расширить");
            }
            else Text(222,580,395,bagZone==2?"Ожидают получения   •   "+bagUsed:"Двойной клик   •   Надеть или снять",15,Muted);
            if(bagPages>1)
            {
                if(Button(650,571,52,"‹")){bagPage=(bagPage+bagPages-1)%bagPages;RefreshBag(null);}
                Text(704,579,89,$"{bagPage+1} / {bagPages}",16,Gold,true);
                if(Button(796,571,52,"›")){bagPage=(bagPage+1)%bagPages;RefreshBag(null);}
            }
            Panel(38,631,810,1,Brass);
            if(Button(40,643,47,"‹")){bagHero=(bagHero+3)%4;SelectZone(bagZone);}
            Emblem(bagHero+1,120,664,40);
            Text(151,649,128,HeroNames[bagHero],16,Gold);
            if(Button(285,643,47,"›")){bagHero=(bagHero+1)%4;SelectZone(bagZone);}
            bool feedback=Time.unscaledTime<bagNoticeUntil;
            Text(350,651,498,feedback?bagMessage:"Перетащите на вкладку или нажмите ПКМ для переноса",14,feedback?Gold:Paper,true);
            InspectBagItem();
            GUI.enabled=true;
            if(bagDrag && grabbed!=null)
            {
                var m=Event.current.mousePosition;
                BagIcon(grabbed,m.x-37,m.y-37,74);
            }
            if(blocked && bagDialog!=null) BagModal();
        }
    }
}

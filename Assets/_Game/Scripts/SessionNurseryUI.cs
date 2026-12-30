using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        void NurseryUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.006f,.03f,.06f,.11f));
            Frame(24,25,507,79,Mint);
            Text(46,34,205,"Садовник",14,Mint);
            Text(46,54,205,"Мирон",25,Paper);
            Treasury(335,40);
            Frame(548,25,706,137,Mint);
            Text(570,42,428,"САДОВАЯ ЛАВКА",25,Mint);
            if(Button(1057,39,177,"Назад   Esc")){visiting=-1;return;}
            for(int i=0;i<4;i++)
            {
                float x=564+170*i;
                var box=new Rect(x,103,163,43);
                bool on=i==nurseryPage;
                Panel(x,103,163,43,on?new Color(.095f,.28f,.27f):Ocean);
                if(on) Panel(x,143,163,3,Mint);
                Text(x+4,109,155,NurseryTabs[i],16,on?Mint:Paper,true);
                if(!on && GUI.Button(box,GUIContent.none,GUIStyle.none))
                {
                    nurseryPage=i;bundle=1;swapping=false;saleNote=null;
                    if(displayStage!=4) ShowCrop(plantId);
                    sound.Play(Cue.Tap);
                    return;
                }
            }

            var crop=gardenBook.crops[plantId];
            var tint=Petals[plantId];
            int ownerId=wallet.lastHero;
            int stock=Vault.Count(crop.resource,ownerId);
            Frame(24,581,507,113,tint);
            Text(44,592,464,CropNames[plantId],21,tint,true);
            Text(39,630,476,Time.unscaledTime-dealAt<2.1f && saleNote!=null?saleNote:
                $"В запасе   {stock}     •     До сбора   {HarvestTime(crop.seconds)}",15,Paper,true);
            Text(41,659,471,"Сумка героя ("+HeroNames[ownerId]+") и общий склад",13,Muted,true);

            if(nurseryPage==3){ExpansionUI();return;}
            Frame(548,179,706,515,tint);
            Text(571,190,492,nurseryPage==1?"Выберите урожай":"Культуры сада",16,Gold);
            Text(1026,190,204,"В наличии",14,Muted,true);
            for(int i=0;i<6;i++)
            {
                int x=567+i*112;
                var area=new Rect(x,224,105,107);
                if(i==plantId || area.Contains(Event.current.mousePosition)) Panel(x,224,105,107,Ocean);
                if(i==plantId) Panel(x,328,105,3,tint);
                FloraIcon(i,4,x+52,259,63);
                Text(x+3,292,99,"× "+Vault.Count(gardenBook.crops[i].resource,ownerId),14,Petals[i],true);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none) && (i!=plantId || displayStage!=4))
                {
                    ShowCrop(i);bundle=1;saleNote=null;sound.Play(Cue.Tap);
                    return;
                }
            }
            Panel(570,344,660,1,Brass);
            if(nurseryPage==2)
            {
                Text(575,355,649,CropNames[plantId]+"    •    "+crop.use,20,tint,true);
                for(int j=0;j<5;j++)
                {
                    int x=637+131*j;
                    if(j!=4) Panel(x+35,444,62,1,Brass);
                    var stageBox=new Rect(x-61,400,122,118);
                    if(j==displayStage || stageBox.Contains(Event.current.mousePosition))
                        Panel(x-60,400,120,117,Ocean);
                    if(j==displayStage) Panel(x-60,514,120,3,tint);
                    FloraHalo(x,443,42,tint,j==displayStage);
                    FloraIcon(plantId,j,x,443,79);
                    Text(x-61,487,122,GrowthNames[j],13,j==displayStage?tint:Paper,true);
                    if(GUI.Button(stageBox,GUIContent.none,GUIStyle.none) && displayStage!=j)
                    {ShowCrop(plantId,j);sound.Play(Cue.Tap);return;}
                }
                Text(565,533,674,$"Рост   {HarvestTime(crop.seconds)}     •     Урожай   ×{crop.amount}     •     Возврат семени   {crop.seedChance}%",16,Mint,true);
                Text(565,566,674,"Выберите стадию роста, чтобы увидеть растение в горшке",14,Muted,true);
                if(Primary(698,617,407,gardenBed?"К грядкам":"Построить сад")) VisitBeds();
                return;
            }
            bool seeds=nurseryPage==0;
            if(seeds)
            {
                ResourceIcon(LootKind.Seed,585,366,69);
                Text(675,361,551,"Универсальные семена",21,Gold);
                Text(675,404,546,"Одно семя подходит для любой из шести культур",15,Paper);
                Text(570,456,660,$"В запасе   {Vault.Count(LootKind.Seed,ownerId)}     •     Цена за семя   {gardenBook.seedPrice} зол.",17,Mint,true);
            }
            else
            {
                for(int i=0;i<2;i++)
                {
                    int x=570+334*i;
                    bool on=swapping==(i==1);
                    Panel(x,359,325,42,Ocean);
                    if(on) Panel(x,399,325,2,Mint);
                    Text(x,365,325,i==0?"Продажа":"Обмен   2 к 1",16,on?Mint:Paper,true);
                    if(!on && GUI.Button(new Rect(x,359,325,42),GUIContent.none,GUIStyle.none))
                    {swapping=!swapping;bundle=1;sound.Play(Cue.Tap);return;}
                }
                if(swapping)
                {
                    if(Button(574,426,76,"‹")) CycleReceive(-1);
                    if(Button(1153,426,76,"›")) CycleReceive(1);
                    FloraIcon(receiveId,4,702,452,56);
                    Text(756,430,366,"Получить   •   "+CropNames[receiveId],17,Petals[receiveId],true);
                }
                else Text(570,431,660,CropNames[plantId]+"    •    "+gardenBook.SellPrice(plantId,book)+" зол. за штуку",18,Gold,true);
            }
            Panel(570,496,660,1,Brass);
            if(Button(572,513,81,"−")) bundle=Mathf.Max(1,bundle-1);
            Text(654,519,147,bundle.ToString(),20,Paper,true);
            if(Button(802,513,81,"+")) bundle=Mathf.Min(10,bundle+1);
            if(Button(908,513,95,"×1")) bundle=1;
            if(Button(1019,513,95,"×5")) bundle=5;
            if(Button(1130,513,95,"×10")) bundle=10;
            var offer=new GardenTrade(seeds?GardenDeal.Seeds:swapping?GardenDeal.Swap:GardenDeal.Sell,bundle,plantId,receiveId);
            string warning=saveError?"Запись отключена":offer.Check(gardenBook,wallet,Vault,profiles[ownerId]);
            string summary=seeds?"Семена   ×"+bundle+"     •     Всего   "+(bundle*gardenBook.seedPrice)+" зол.":swapping?
                $"{CropNames[plantId]}   ×{2*bundle}     →     {CropNames[receiveId]}   ×{bundle}":
                CropNames[plantId]+"   ×"+bundle+"     •     Из ваших запасов";
            Text(570,571,660,summary,15,Paper,true);
            string action=seeds?$"Купить за {bundle*gardenBook.seedPrice} зол.":swapping?"Обменять":
                $"Продать за {bundle*gardenBook.SellPrice(plantId,book)} зол.";
            if(warning==null && Time.unscaledTime-dealAt>=.45f)
            {
                if(Primary(591,618,618,action)) Trade(offer);
            }
            else
            {
                Panel(591,618,618,54,Ocean);
                Text(591,629,618,warning??"Готово",18,warning==null?Mint:Gold,true);
            }
        }

        void CycleReceive(int direction)
        {
            do receiveId=(receiveId+direction+6)%6;while(receiveId==plantId);
        }

        void ExpansionUI()
        {
            Frame(548,179,706,515,Mint);
            int size=Farm.slots.Length;
            bool full=size==FarmSaveData.MaxCapacity;
            Text(572,202,651,"Ярусы магического сада",23,Gold,true);
            Text(570,246,660,"Новые грядки займут тот же участок. Посевы сохранятся.",15,Paper,true);
            for(int i=0;i<12;i++)
            {
                int x=640+i%6*104,y=318+i/6*86;
                bool owned=i<size,soon=i<size+3;
                var tone=owned?Mint:soon?Gold:Muted;
                Frame(x-40,y-35,80,73,tone);
                if(owned && !Farm.slots[i].Empty)
                    FloraIcon(Farm.slots[i].species,Farm.slots[i].Stage(gardenBook),x,y,60);
                else if(owned) Text(x-37,y-15,74,(i+1).ToString("00"),17,tone,true);
                else if(soon) Text(x-35,y-18,70,"+",23,Gold,true);
                else Emblem(7,x,y,32);
            }
            if(!gardenBed || full)
            {
                Text(570,485,660,full?"Открыты все 12 грядок":"Сначала постройте магический сад",20,Mint,true);
                Text(575,535,652,!gardenBed?"Перейдите в строительство и выберите свободное место":"Грядки доступны по клавише G в деревне",16,Muted,true);
                if(Primary(650,610,502,gardenBed?"К грядкам":"К строительству")) VisitBeds();
                return;
            }
            var cost=gardenBook.Upgrade(size);
            Text(571,454,658,$"Грядок сейчас   {size}     •     После расширения   {size+3}",17,Mint,true);
            void Price(int i,LootKind kind,int have,int need)
            {
                int x=571+223*i;
                Frame(x,502,210,76,have<need?Coral:Ocean);
                if(i==0) Emblem(5,x+31,540,41);else ResourceIcon(kind,x+7,517,46);
                Text(x+57,511,148,i==0?"Золото":book.Get(kind).title,14,Paper);
                Text(x+57,541,148,have+" / "+need,15,have<need?Coral:Mint);
            }
            Price(0,LootKind.Gear,wallet.gold,cost.gold);
            Price(1,LootKind.Wood,Vault.Count(LootKind.Wood,wallet.lastHero),cost.wood);
            Price(2,LootKind.Stone,Vault.Count(LootKind.Stone,wallet.lastHero),cost.stone);
            if(!saveError && cost.CanPay(wallet,Vault) && Time.unscaledTime-dealAt>=.45f)
            {
                if(Primary(591,609,618,"Добавить 3 грядки")) ExtendGarden(size);
            }
            else Text(570,621,660,saveError?"Запись отключена":Time.unscaledTime-dealAt<.45f?"Ярус построен":"Не хватает ресурсов",18,Gold,true);
        }
    }
}
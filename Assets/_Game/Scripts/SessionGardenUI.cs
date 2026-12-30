using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        static string HarvestTime(float seconds)
        {
            int sec=Mathf.CeilToInt(Mathf.Max(0,seconds));
            return $"{sec/60:00}:{sec%60:00}";
        }

        // All sprites in the herbarium are rendered from the actual garden meshes.
        void FloraHalo(float x,float y,float radius,Color tint,bool ripe)
        {
            float t=Time.unscaledTime;
            for(int j=0;j<7;j++)
            {
                float r=radius*(1-j*.096f);
                var c=new Color(tint.r,tint.g,tint.b,ripe?.058f:.028f);
                Diamond(x,y,r*1.41f,c);
            }
            for(int i=0;i<14;i++)
            {
                float angle=i*2.4f+t*(ripe?.42f:.17f);
                float life=.5f+.5f*Mathf.Sin(3.12f*i+2.6f*t);
                float r=radius*(.75f+life*.35f);
                Color c=tint;c.a=life*(ripe?.94f:.46f);
                Diamond(x+Mathf.Cos(angle)*r,y+Mathf.Sin(angle)*r*.76f,2+life*(ripe?4:1),c);
            }
        }

        void GardenTile(int i)
        {
            float x=26+i%3*261,y=115+i/3*236;
            var p=Farm.slots[i];
            int stage=p.Stage(gardenBook);
            bool ripe=stage==4,selected=i==bedIndex;
            var area=new Rect(x,y,250,224);
            bool hot=area.Contains(Event.current.mousePosition);
            var tint=p.Empty?Muted:Petals[p.species];
            Frame(x,y,250,224,selected?Gold:hot?Paper:ripe?Mint:Ocean);
            if(selected || hot)
            {
                Panel(x+2,y+2,246,220,new Color(.18f,.42f,.51f,selected?.14f:.08f));
                if(selected) Panel(x+3,y+1,244,3,Gold);
            }
            Text(x+13,y+8,118,"Грядка  "+(i+1).ToString("00"),14,selected?Gold:Muted);
            if(p.Empty)
            {
                Diamond(x+125,y+97,45,Ocean);
                Panel(x+114,y+96,22,3,selected?Gold:Mint);
                Panel(x+124,y+86,3,22,selected?Gold:Mint);
                Text(x,y+143,250,"Свободно",18,Paper,true);
                Text(x,y+177,250,"Выбрать культуру",13,Muted,true);
            }
            else
            {
                var crop=gardenBook.crops[p.species];
                Text(x+139,y+8,103,ripe?"Готово":HarvestTime(crop.seconds-p.elapsed),15,ripe?Mint:Paper,true);
                float h=y+94+Mathf.Sin(i+Time.unscaledTime*1.82f)*2;
                FloraHalo(x+125,h,79,tint,ripe);
                FloraIcon(p.species,stage,x+125,h,68+stage*15);
                Text(x+7,y+148,236,CropNames[p.species],18,tint,true);
                Text(x+7,y+177,236,GrowthNames[stage]+"   •   ×"+crop.amount,14,ripe?Mint:Paper,true);
                Meter(x+16,y+208,218,p.elapsed/crop.seconds,ripe?Mint:tint,5);
            }
            if(GUI.Button(area,GUIContent.none,GUIStyle.none))
            {
                bedIndex=i;
                sound.Play(Cue.Tap);
            }
            float age=(Time.unscaledTime-burstTime)/.92f;
            if(i==burstSlot && age>=0 && age<1)
            {
                for(int j=0;j<21;j++)
                {
                    float a=j*2.39996f,r=age*(58+9*(j%6));
                    var c=burstColor;c.a=1-age;
                    Diamond(x+125+Mathf.Cos(a)*r,y+112+Mathf.Sin(a)*r-age*51,8-5*age,c);
                }
            }
        }

        void TerraceTile(int i)
        {
            var p=Farm.slots[i];
            int stage=p.Stage(gardenBook),rows=Farm.slots.Length/3;
            float h=472f/rows,x=26+261*(i%3),y=115+i/3*h;
            var area=new Rect(x,y,250,h-9);
            bool selected=i==bedIndex,ready=stage==4;
            var tint=p.Empty?Muted:Petals[p.species];
            Frame(x,y,250,h-9,selected?Gold:ready?Mint:Ocean);
            if(selected || area.Contains(Event.current.mousePosition)) Panel(x+2,y+2,246,h-13,Ocean);
            if(selected) Panel(x,y,250,3,Gold);
            Text(x+12,y+6,117,"Грядка  "+(i+1).ToString("00"),14,selected?Gold:Muted);
            float mid=y+h*.52f;
            if(p.Empty)
            {
                Diamond(x+39,mid+4,29,Ocean);
                Panel(x+31,mid+3,16,2,Mint);Panel(x+38,mid-4,2,16,Mint);
                Text(x+78,mid-10,162,"Посадить",17,Paper);
            }
            else
            {
                var crop=gardenBook.crops[p.species];
                Text(x+139,y+6,104,ready?"Готово":HarvestTime(crop.seconds-p.elapsed),15,ready?Mint:Paper,true);
                FloraHalo(x+42,mid,32,tint,ready);
                FloraIcon(p.species,stage,x+42,mid,59);
                Text(x+79,mid-25,163,CropNames[p.species],16,tint);
                Text(x+79,mid+3,163,GrowthNames[stage]+"   ×"+crop.amount,14,Paper);
                Meter(x+13,y+h-21,224,p.elapsed/crop.seconds,ready?Mint:tint,4);
            }
            if(GUI.Button(area,GUIContent.none,GUIStyle.none)){bedIndex=i;sound.Play(Cue.Tap);}
            float f=(Time.unscaledTime-burstTime)/.72f;
            if(i==burstSlot && f>=0 && f<1)
                for(int j=0;j<14;j++)
                {
                    var c=burstColor;c.a=1-f;
                    Diamond(x+42+Mathf.Sin(j*2.4f)*f*51,mid+Mathf.Cos(j*2.4f)*f*42-f*32,7-5*f,c);
                }
        }

        void GardenUI()
        {
            if(gardenInspect)
            {
                Frame(26,22,387,61,Brass);
                Text(45,36,355,"Магический сад    •    "+Farm.Ready(gardenBook)+" / "+Farm.slots.Length,20,Gold,true);
                if(Button(1001,29,235,"К грядкам   Esc")) InspectGarden(false);
                Frame(420,644,440,48,Brass);
                Text(424,654,432,"Мышь   Вращать    •    Alt   Курсор",16,Paper,true);
                return;
            }
            Panel(-1500,-1200,4300,3100,new Color(.012f,.026f,.063f,.91f));
            var owner=profiles[wallet.lastHero];
            int seeds=Vault.Count(LootKind.Seed,owner.hero);
            int ripe=Farm.Ready(gardenBook);
            Frame(26,22,1209,76,Brass);
            FloraIcon(4,4,70,58,66);
            Text(117,24,316,"МАГИЧЕСКИЙ САД",25,Gold);
            Text(119,62,313,"ЗВЁЗДНЫЙ ДОЛ  •  Готово "+ripe+" / "+Farm.slots.Length,14,Mint);
            if(Button(444,35,130,"Осмотр")){InspectGarden(true);return;}
            FloraIcon(3,0,605,57,51);
            Text(637,43,174,"Семена   "+seeds,16,Paper);
            Treasury(816,35);
            if(Button(1041,35,177,"Назад   Esc")){CloseGarden();return;}
            for(int i=0;i<Farm.slots.Length;i++)
                if(Farm.slots.Length==6) GardenTile(i); else TerraceTile(i);
            Frame(26,593,772,99,Brass);
            Text(46,605,500,Time.unscaledTime<gardenNotice?gardenMessage:"Растения растут в деревне и в бою",16,Paper);
            Text(46,646,494,"Урожай поступит на склад или в резерв",14,Muted);
            if(ripe>0)
            {
                if(Primary(547,615,232,"Собрать всё   "+ripe)){Gather(true);return;}
            }
            else Text(540,628,243,Farm.Planted?"Урожай созревает":"Нет посевов",16,Mint,true);

            Frame(817,115,418,577,Brass);
            Text(838,128,379,"ГРЯДКА  "+(bedIndex+1).ToString("00"),15,Gold);
            var plot=Farm.slots[bedIndex];
            if(plot.Empty)
            {
                Text(958,127,253,"Выбор культуры",16,Paper,true);
                for(int i=0;i<gardenBook.crops.Length;i++)
                {
                    var c=gardenBook.crops[i];
                    int y=167+i*55;
                    var row=new Rect(835,y,383,51);
                    if(cropChoice==i) Frame(835,y,383,51,Petals[i]);
                    if(cropChoice==i || row.Contains(Event.current.mousePosition))
                        Panel(837,y+2,379,47,new Color(.2f,.47f,.52f,.21f));
                    FloraIcon(i,4,865,y+25,47);
                    Text(897,y+9,188,CropNames[i],16,Petals[i]);
                    Text(1080,y+11,80,HarvestTime(c.seconds),14,Paper,true);
                    Text(1162,y+11,46,"×"+c.amount,14,Mint,true);
                    if(GUI.Button(row,GUIContent.none,GUIStyle.none)){cropChoice=i;sound.Play(Cue.Tap);}
                }
                var chosen=gardenBook.crops[cropChoice];
                Text(835,501,384,"Шанс вернуть семя    "+chosen.seedChance+"%",15,Paper,true);
                if(seeds>0)
                {
                    if(Primary(841,543,370,"Посадить    •    1 семя")) PlantCrop();
                }
                else Text(841,553,370,"Нужно одно семя",18,Gold,true);
                if(Button(841,617,370,"Купить семя   •   "+gardenBook.seedPrice+" зол.")) BuySeed();
            }
            else
            {
                var species=plot.species;
                var crop=gardenBook.crops[species];
                int stage=plot.Stage(gardenBook);
                var tint=Petals[species];
                var def=book.Get(crop.resource);
                Text(1015,128,195,rareNames[def.rarity],15,rareColors[def.rarity],true);
                FloraHalo(1026,259,118,tint,stage==4);
                FloraIcon(species,stage,1026,258,169);
                Text(833,347,386,CropNames[species],23,tint,true);
                Text(833,386,386,GrowthNames[stage]+"   •   Этап "+(stage+1)+" / 5",16,Paper,true);
                for(int j=0;j<5;j++)
                {
                    float x=864+j*81;
                    if(j<4) Panel(x,455,81,2,j<stage?tint:Ocean);
                    Diamond(x,455,41,j==stage?Gold:Ocean);
                    FloraIcon(species,j,x,454,44,j<=stage?1:.49f);
                }
                Text(837,494,376,"Урожай   ×"+crop.amount+"     •     Семя   "+crop.seedChance+"%",17,Paper,true);
                Text(837,532,376,"В запасе   "+Vault.Count(crop.resource,owner.hero),15,Mint,true);
                if(stage==4)
                {
                    if(Primary(841,602,370,"Собрать урожай")) Gather(false);
                }
                else
                {
                    Text(835,587,383,"До сбора   "+HarvestTime(crop.seconds-plot.elapsed),20,tint,true);
                    Meter(851,640,350,plot.elapsed/crop.seconds,tint,8);
                }
            }
        }
    }
}

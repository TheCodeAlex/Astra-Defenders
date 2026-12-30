using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        SmithBook smithBook;
        bool smithMastery;
        bool smithImpact,outfitChanged;
        bool SmithOpen=>visiting==2 && !smithMastery && !bagsOpen && workshop<0;
        float smithStrike=-10;
        LootAward smithItem;
        readonly List<LootAward> smithRows=new();
        const int SmithPageSize=5;
        int smithPage;

        void RebuildSmith(LootAward focus)
        {
            if(!smithBook) smithBook=Resources.Load<SmithBook>("SmithBook");
            smithRows.Clear();
            foreach(var item in Vault.items)
                if(item.InBag(client) && item.IsGear && item.slot!=2) smithRows.Add(item);
            smithRows.Sort((a,b)=>a.cell.CompareTo(b.cell));
            if(!smithRows.Contains(focus)) focus=smithRows.Find(a=>a.worn)??(smithRows.Count>0?smithRows[0]:null);
            SelectSmithItem(focus);
        }

        void SelectSmithItem(LootAward item)
        {
            smithItem=selectedReward=item;
            smithPage=item==null?0:smithRows.IndexOf(item)/SmithPageSize;
            smithStrike=-10;
            smithImpact=false;
        }

        bool StrikeItem(LootAward item,int rank)
        {
            if(!SmithOpen || saveError || item!=smithItem || Time.unscaledTime-smithStrike<.95f ||
                !Vault.Temper(item,profiles[client],smithBook,rank)) return false;
            SaveAccount();
            smithStrike=Time.unscaledTime;
            smithImpact=true;
            return true;
        }

        void SmithUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.03f,.012f,.02f,.13f));
            Frame(24,25,358,79,Brass);
            Text(45,34,152,"Кузнец",14,Amber);
            Text(44,55,157,"Брайн",27,Paper);
            Treasury(188,40);
            Frame(400,25,854,124,Brass);
            Text(424,46,242,"ЗАТОЧКА",27,Gold);
            if(Button(662,39,204,"Мастерство")){smithMastery=true;celebrated=-10;return;}
            if(Button(880,39,163,"Рюкзак")){OpenBags(client,0);return;}
            if(Button(1057,39,177,"Назад   Esc")){visiting=-1;return;}
            for(int i=0;i<4;i++)
            {
                float x=419+i*206;
                var area=new Rect(x,97,197,40);
                bool selected=client==i;
                Panel(x,97,197,40,selected?new Color(.39f,.23f,.13f):Ocean);
                if(selected) Panel(x,135,197,2,Gold);
                Emblem(i+1,x+25,117,30);
                Text(x+43,102,150,HeroNames[i],16,selected?Gold:Paper);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none))
                {
                    client=i;
                    RebuildSmith(null);
                    sound.Play(Cue.Tap);
                }
            }

            var heroProfile=profiles[client];
            Frame(24,553,358,141,Brass);
            Text(44,566,321,"НАДЕТО    •    "+HeroNames[client],16,Gold);
            for(int s=0;s<2;s++)
            {
                var worn=heroProfile.equippedItems[s];
                int y=602+s*41;
                if(worn!=null) LootIcon(worn.Gear,39,y-4,38);
                else Diamond(57,y+14,11,Muted);
                Text(86,y,226,worn!=null?ItemName(worn):slots[s],15,worn!=null?rareColors[worn.rarity]:Muted);
                Text(310,y,54,worn!=null?"+"+worn.upgrade:"—",16,worn!=null?Gold:Muted,true);
            }
            SmithList();
            Frame(735,163,519,531,Brass);
            if(smithItem==null)
            {
                SmithEmbers(995,310,Amber,10);
                Emblem(client+1,995,310,120);
                Text(757,417,475,"Нет оружия или брони",22,Paper,true);
                Text(758,468,474,"Заберите вещь со склада в рюкзак",16,Muted,true);
                Text(758,498,474,"или получите её в походе",16,Muted,true);
                if(Primary(813,570,360,"Открыть склад")) OpenBags(client,1);
                return;
            }
            SmithDetail(smithItem);
        }

        void SmithList()
        {
            Frame(400,163,319,531,Brass);
            Text(419,177,280,"В РЮКЗАКЕ     •     "+smithRows.Count,16,Gold);
            int start=smithPage*SmithPageSize;
            for(int i=0;i<SmithPageSize;i++)
            {
                int y=213+i*81;
                if(start+i>=smithRows.Count)
                {
                    Panel(416,y,287,74,new Color(.12f,.18f,.28f,.22f));
                    Diamond(558,y+37,8,Ocean);
                    continue;
                }
                var item=smithRows[start+i];
                bool chosen=item==smithItem;
                var area=new Rect(416,y,287,74);
                var color=rareColors[item.rarity];
                Frame(416,y,287,74,chosen?Gold:Ocean);
                if(chosen || area.Contains(Event.current.mousePosition)) Panel(418,y+2,283,70,Ocean);
                Panel(416,y+1,4,72,chosen?Gold:color);
                LootIcon(item.Gear,426,y+6,61);
                Text(492,y+8,173,ItemName(item),16,color);
                Text(658,y+8,39,"+"+item.upgrade,16,Gold,true);
                Text(492,y+40,199,"Ячейка "+(item.cell+1)+(item.worn?"    •    Надето":""),13,item.worn?Mint:Muted);
                if(GUI.Button(area,GUIContent.none,GUIStyle.none))
                {
                    SelectSmithItem(item);
                    sound.Play(Cue.Tap);
                }
            }
            var pages=Mathf.Max(1,(smithRows.Count+SmithPageSize-1)/SmithPageSize);
            Text(487,633,146,$"{smithPage+1}   /   {pages}",16,Muted,true);
            if(pages==1) return;
            if(Button(419,625,66,"<")) SelectSmithItem(smithRows[(smithPage+pages-1)%pages*SmithPageSize]);
            if(Button(633,625,66,">")) SelectSmithItem(smithRows[(smithPage+1)%pages*SmithPageSize]);
        }

        void SmithDetail(LootAward item)
        {
            var step=smithBook.Next(item);
            float age=Time.unscaledTime-smithStrike;
            int rank=item.upgrade;
            var tone=rareColors[item.rarity];
            SmithEmbers(845,263,tone,age);
            if(rewardTarget && displayedReward==item)
                GUI.DrawTexture(new Rect(755,173,180,180),rewardTarget);
            else LootIcon(item.Gear,773,191,144);
            Text(946,184,287,rareNames[item.rarity]+"   •   "+slots[item.slot],14,tone);
            Text(944,217,291,ItemName(item),22,Paper);
            Text(946,258,283,"Ранг    +"+rank+"   /   "+SmithBook.Limit,16,Gold);
            for(int i=0;i<SmithBook.Limit;i++)
            {
                float x=960+i*58;
                if(i<SmithBook.Limit-1) Panel(x,312,58,2,i<rank?Brass:Ocean);
                Diamond(x,313,22,i<rank?Amber:Brass);
                Diamond(x,313,16,i<rank?Gold:Ink);
                if(i<rank) Diamond(x,313,7,Paper);
            }

            Panel(757,355,474,55,Ocean);
            Text(771,368,197,item.slot==0?"Урон оружия":"Здоровье",17,Paper);
            string amount="+"+item.Power+item.Unit;
            string change=step==null?amount:amount+"   →   +"+(item.Power+item.PerRank)+item.Unit;
            Text(966,364,253,change,21,Mint,true);

            bool ready=step!=null && step.Affordable(Vault,item) && !saveError;
            string source=null;
            if(step!=null)
            {
                Text(758,424,473,"МАТЕРИАЛЫ    •    РАНГ  +"+(rank+1),15,Gold);
                int cols=step.trophies>0?3:2;
                void Need(int i,LootKind kind,int n)
                {
                    int have=Vault.Count(kind,client);
                    int w=480/cols,x=755+i*w;
                    Frame(x,456,w-6,119,have>=n?Ocean:Coral);
                    ResourceIcon(kind,x+(w-6)/2-27,458,54);
                    Text(x+6,512,w-18,book.Get(kind).title,14,Paper,true);
                    Text(x+4,540,w-14,have+" / "+n,17,have>=n?Mint:Coral,true);
                    bool hover=new Rect(x,456,w-6,119).Contains(Event.current.mousePosition);
                    if(hover || have<n && source==null)
                    {
                        string place=kind switch
                        {
                            LootKind.Ore=>"Добыча в походах",
                            LootKind.Chitin=>"Босс леса",
                            LootKind.FrostHeart=>"Босс перевала",
                            LootKind.EmberHeart=>"Босс кальдеры",
                            _=>"Магический сад"
                        };
                        source=book.Get(kind).title+"   •   "+place;
                    }
                }
                Need(0,LootKind.Ore,step.ore);
                Need(1,step.Plant(item.slot),step.plants);
                if(step.trophies>0) Need(2,step.trophy,step.trophies);
            }
            else
            {
                for(int i=-2;i<=2;i++) Diamond(994+i*38,469,18-4*Mathf.Abs(i),Gold);
                Text(762,502,466,"Высший ранг заточки",23,Gold,true);
            }
            bool struck=age>=.23f && age<2.1f;
            Text(762,583,466,struck?"Заточка завершена    •    +"+rank:
                source??(item.worn?"Бонус действует в бою":"Для получения бонуса наденьте вещь"),15,struck?Gold:Muted,true);
            if(Button(757,625,150,item.worn?"Снять":"Надеть") && !saveError && Vault.Toggle(item,profiles[client]))
            {
                forge.Refresh(client,profiles[client]);
                if(client==wallet.lastHero) outfitChanged=true;
                SaveAccount();
                sound.Play(Cue.Gold);
            }
            if(ready && age>=.95f)
            {
                if(Primary(921,622,311,"Заточить до +"+(rank+1))) StrikeItem(item,rank);
            }
            else
            {
                Panel(921,623,311,52,Ocean);
                Text(924,635,305,age<.95f?"Закалка…":step==null?"Ранг +5":saveError?"Запись отключена":"Не хватает материалов",17,step==null?Gold:Muted,true);
            }
        }

        void SmithEmbers(float x,float y,Color tone,float age)
        {
            float t=Time.unscaledTime;
            float burst=Mathf.Clamp01((age-.23f)/.77f);
            float flash=burst>0?1-burst:0;
            for(int i=0;i<7;i++)
                Diamond(x,y,126-i*14,new Color(tone.r,tone.g,tone.b,.038f+flash*.06f));
            for(int i=0;i<32;i++)
            {
                float a=i*2.39996f+t*.32f;
                float r=76+Mathf.Sin(t*1.6f+i)*6+burst*flash*121;
                var c=i%4==0?Paper:i%3==0?tone:Gold;
                c.a=.43f+.28f*Mathf.Sin(t*3+i)+flash*.4f;
                Diamond(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r*.9f,3+i%3+4*flash,c);
            }
            if(flash<=0) return;
            for(int i=0;i<32;i++)
            {
                float a=i*2.4f, r=burst*(88+9*(i%7));
                var c=i%3==0?Paper:Amber;
                c.a=flash;
                Diamond(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r-burst*26,8*flash,c);
            }
        }
    }
}

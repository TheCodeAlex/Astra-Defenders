using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        void YardPortrait(YardKind kind,float x,float y,float size)
        {
            if(!yardAtlas || !yardAtlas.IsCreated()) return;
            int k=(int)kind;
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),yardAtlas,new Rect((k%4)*.25f,(3-k/4)*.25f,.25f,.25f),true);
        }

        static readonly string[] YardTips={
            "Шесть бесплатных клумб","Низкая зелёная ограда","Даёт тень на площади",
            "Украшает зону отдыха","Светится ночью","Кристалл на пьедестале",
            "Загорается в сумерках","Ограждает участок","Можно ходить поверх",
            "Шесть грядок   •   Уход по G","Новый дом для жителя","Рецепты и сундуки по E","Общий запас всех героев"
        };

        void YardUI()
        {
            YardPointer(Event.current);
            Frame(18,18,280,681,Brass);
            Text(39,35,233,"СТРОИТЕЛЬСТВО",23,Gold);
            Text(39,76,163,"ЗВЁЗДНЫЙ ДОЛ",14,Mint);
            Text(208,76,70,"Золото",13,Gold,true);
            for(int j=0;j<2;j++)
            {
                float x=30+j*131;
                if(yardPage==j) Panel(x,119,124,39,Ocean);
                Text(x,122,124,j==0?"Декор":"Здания",17,j==yardPage?Gold:Paper,true);
                if(yardPage==j) Panel(x,156,124,2,Gold);
                if(!demolish && !confirmExpansion && GUI.Button(new Rect(x,119,124,42),GUIContent.none,GUIStyle.none)) yardPage=j;
            }
            int n=0;
            foreach(var item in blueprints.plans)
            {
                if((item.kind>=YardKind.Garden?1:0)!=yardPage) continue;
                float y=171+n++*56;
                var area=new Rect(30,y,256,52);
                bool selected=hasLot && proposed.kind==item.kind;
                bool hover=area.Contains(Event.current.mousePosition);
                if(selected || hover) Frame(30,y,256,52,selected?Gold:Brass);
                else Panel(30,y,256,52,new Color(.07f,.13f,.20f,.75f));
                YardPortrait(item.kind,34,y+3,46);
                Text(87,y+10,151,item.title,16,selected?Gold:Paper);
                string price=item.gold.ToString();
                Text(232,y+10,48,price,15,Gold,true);
                if(!demolish && !confirmExpansion && GUI.Button(area,GUIContent.none,GUIStyle.none))
                {
                    sound.Play(Cue.Tap);
                    SelectLot(item.kind);
                }
            }
            if(yardPage==1)
            {
                Text(42,435,232,"УЛУЧШЕНИЯ СКЛАДА",16,Gold);
                Text(42,470,232,"Вместимость   "+Vault.StorageLimit,16,Paper);
                Text(42,498,232,"Расширений   "+Vault.expansions,16,Mint);
                if(!confirmExpansion && !demolish && Button(38,548,240,"+24   •   "+Vault.ExpansionCost+" зол."))
                {
                    ClearDraft();
                    confirmExpansion=true;
                }
            }
            Frame(312,18,656,50,Brass);
            Treasury(312,18);
            for(int i=0;i<3;i++)
            {
                int k=i==0?0:i==1?2:1;
                float x=504+i*154;
                CacheIcon(k,x+3,24,36);
                Text(x+43,29,100,Vault.Count((LootKind)k,wallet.lastHero).ToString(),18,Paper);
            }
            Frame(983,18,279,681,Brass);
            if(Button(1000,34,245,"Готово    [ B ]")){CloseYard();return;}
            if(confirmExpansion)
            {
                Text(998,189,249,"РАСШИРИТЬ СКЛАД",20,Gold,true);
                Text(999,252,246,$"{Vault.StorageLimit}  →  {Vault.StorageLimit+24}",24,Paper,true);
                Text(999,323,246,Vault.ExpansionCost+" золота",19,Mint,true);
                if(Primary(1001,460,243,"Расширить"))
                {
                    if(!saveError && Vault.Expand(wallet)){SaveAccount();yardNote="Склад расширен";}
                    else yardNote="Недостаточно золота";
                    confirmExpansion=false;
                }
                if(Button(1001,532,243,"Отмена")) confirmExpansion=false;
                return;
            }
            if(hasLot) LotCard();
            else
            {
                Text(1000,115,246,"ПЛАН ДЕРЕВНИ",20,Gold,true);
                Text(1000,175,246,"Выберите из каталога",16,Paper,true);
                Text(1000,200,246,"или нажмите на объект",16,Paper,true);
                Text(1000,225,246,"на карте для переноса",16,Paper,true);
                Panel(1011,276,220,1,Brass);
                Text(1000,304,246,"На карте    "+Lots.Count+" / 160",16,Mint,true);
                Text(1000,357,246,"Перенос бесплатный",15,Paper,true);
                Text(1000,383,246,"Шаг сетки    0,5 м",15,Muted,true);
                if(yardNote!=null) Text(997,464,252,yardNote,17,Gold,true);
                if(Button(1001,549,243,"Переместить склад")){yardPage=1;SelectLot(YardKind.Store);}
            }
            if(!hasLot || demolish)
            {
                Frame(327,658,625,41,Brass);
                Text(328,663,623,"ЛКМ     Выбор объекта       •       B     Вернуться в деревню",15,Paper,true);
                return;
            }
            if(Event.current.type==EventType.Repaint)
            {
                var thin=new Color(.65f,.92f,1,.16f);
                const int edge=VillageLayout.HalfWidth;
                for(int x=-edge;x<=edge;x++) Panel(640+x*YardUnit,GridToUI(new Vector2(0,17)).y,1,35*YardDepth,thin);
                for(int y=-18;y<=17;y++) Panel(640-edge*YardUnit,GridToUI(new Vector2(0,y)).y,2*edge*YardUnit,1,thin);
                foreach(var dot in yardMarks)
                    Panel(dot.x-1.6f,dot.y-1.6f,3.2f,3.2f,new Color(.42f,1,.81f,.82f));
                var b=proposed.Original?new Rect(-3.1f,-17.35f,6.2f,4.7f):proposed.Bounds(blueprints);
                var r=GridBox(b);
                var tint=yardReason==null?Mint:Coral;
                Panel(r.x,r.y,r.width,r.height,new Color(tint.r,tint.g,tint.b,.28f));
                Panel(r.x,r.y,r.width,2,tint);Panel(r.x,r.yMax-2,r.width,2,tint);
                Panel(r.x,r.y,2,r.height,tint);Panel(r.xMax-2,r.y,2,r.height,tint);
                if(proposed.kind>=YardKind.Garden)
                {
                    var door=GridToUI(proposed.Door);
                    Diamond(door.x,door.y,10,tint);
                }
            }
            Frame(327,658,625,41,Brass);
            Text(328,663,623,"ЛКМ    Место     •     Стрелки    Сдвиг     •     R    Поворот     •     Esc    Отмена",15,Paper,true);
        }

        void LotCard()
        {
            var plan=blueprints.Find(proposed.kind);
            bool moving=editing>=0;
            Text(1001,95,243,demolish?"СНОС":moving?"ПЕРЕНОС":"УСТАНОВКА",15,Mint,true);
            YardPortrait(proposed.kind,1063,127,116);
            Text(996,243,254,plan.title,22,Gold,true);
            Text(993,278,258,YardTips[(int)proposed.kind],14,Paper,true);
            if(demolish)
            {
                Text(994,346,256,"Ресурсы не возвращаются",15,Coral,true);
                if(Primary(1000,442,245,"Подтвердить снос")) CommitYard();
                if(Button(1000,515,245,"Отмена")) demolish=false;
                return;
            }
            if(moving) Text(995,322,254,"Бесплатно",18,Paper,true);
            else
            {
                for(int i=0;i<4;i++)
                {
                    int k=i==1?0:i==2?2:1;
                    float x=994+i*65;
                    if(i==0) Emblem(5,x+31,324,29);else CacheIcon(k,x+16,309,30);
                    int need=i==0?plan.gold:i==1?plan.wood:i==2?plan.stone:plan.ore;
                    int have=i==0?wallet.gold:Vault.Count((LootKind)k,wallet.lastHero);
                    Text(x,339,62,need.ToString(),16,need>have?Coral:Paper,true);
                }
            }
            Text(996,386,254,yardReason??"Можно разместить",16,yardReason==null?Mint:Coral,true);
            if(proposed.Original) Text(1000,439,245,"Выберите участок на карте",15,Muted,true);
            else if(Button(1000,424,245,"Повернуть   R  •  "+(proposed.turn*90))) RotateLot();
            if(yardReason==null)
            {
                if(Primary(1000,486,245,moving?"Переместить":"Построить")){CommitYard();return;}
            }
            else Text(1000,496,245,"Выберите другое место",15,Muted,true);
            if(Button(1000,552,245,"Отмена   Esc")){ClearDraft();return;}
            if(editing>0 && proposed.kind==YardKind.Garden && Farm.Planted)
                Text(996,617,254,"Сначала соберите урожай",15,Gold,true);
            else if(editing>0 && Button(1000,614,245,"Демонтировать")) demolish=true;
            if(editing==0 && !proposed.Original && Button(1000,614,245,"К южным воротам")) ShiftLot(0,-45);
        }
    }
}

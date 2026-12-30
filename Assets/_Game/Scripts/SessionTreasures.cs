using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        LootBook book;
        LootVault Vault=>account.progress.vault;
        readonly System.Random lootRandom=new();
        List<LootAward> nextAwards;
        readonly int[] collected=new int[(int)LootKind.BloodLotus+1];
        bool lootDirty,treasury;
        string treasuryMessage;
        float messageUntil;
        float checkpointAt,rageUntil,foundUntil;
        string foundText;
        int chestIndex;
        RewardChest revealed;
        float openedAt;
        LootKind inspected;
        List<LootAward> RollLoot(LootSource source)=>Vault.Distribute(match.Endless?
            book.RollSurvival(lootRandom,source,stage,runId,owner,match.CurrentWave):
            book.Roll(lootRandom,source,stage,runId,owner),owner,lootRandom);

        void CollectAwards(List<LootAward> awards)
        {
            if(testRun || stage==null || saveError) return;
            foreach(var award in awards)
            {
                int quantity=award.quantity;
                if(!Vault.Collect(award,profile)) continue;
                collected[(int)award.kind]+=quantity;
                foundText=award.pending?"Резерв   •   Получите на складе":award.kind==LootKind.Gear?HeroNames[award.hero]+"  •  "+rareNames[award.rarity]+(award.stored?"  •  Склад":""):
                    book.Get(award.kind).title+"  +"+quantity;
                foundUntil=Time.time+2.6f;
                lootDirty=true;
            }
        }

        void CheckpointLoot()
        {
            if(!lootDirty && !gardenDirty) return;
            SaveAccount();
            checkpointAt=Time.unscaledTime+2;
            lootDirty=false;
        }

        void OnApplicationQuit(){if(inVillage) SaveAccount();else CheckpointLoot();}
        void OnApplicationPause(bool suspended){if(suspended) OnApplicationQuit();}

        void UseSupply(LootKind kind)
        {
            if(kind==LootKind.Potion && hp.Value>=MaxHp || kind==LootKind.Elixir && Time.time<rageUntil) return;
            if(!Vault.Spend(kind,1,owner)) return;
            if(kind==LootKind.Potion)
            {
                float old=hp.Value;
                hp.Heal(MaxHp*.4f,MaxHp);
                lastHeal=hp.Value-old;
                bloomAt=Time.time;healUntil=Time.time+1.4f;
            }
            else rageUntil=Time.time+20;
            sound.Play(Cue.Gold);
            SaveAccount();
        }

        int TreasureNotice(int y)
        {
            if(Time.time<chilledUntil)
            {
                Panel(20,y,220,25,HudGlass);
                Text(20,y,220,"Иней    •    Скорость −40%",14,Mint,true);
                y+=28;
            }
            int potion=Vault.Count(LootKind.Potion,owner),elixir=Vault.Count(LootKind.Elixir,owner);
            if(!testRun && (potion+elixir>0 || rageUntil>Time.time))
            {
                Panel(20,y,220,25,HudGlass);
                string right=Time.time<rageUntil?$"Ярость {Mathf.CeilToInt(rageUntil-Time.time)} с":$"J  Ярость ×{elixir}";
                Text(20,y,220,$"H  Зелье ×{potion}    {right}",13,Mint,true);
                y+=28;
            }
            if(foundUntil>Time.time)
            {
                Panel(20,y,220,26,HudGlass);
                Text(20,y,220,foundText,14,Gold,true);y+=29;
            }
            return y;
        }

        void OpenTreasury()
        {
            selectedReward=null;
            treasury=true;
            messageUntil=0;
            chestIndex=0;
            revealed=null;
        }

        string ChestTitle(RewardChest chest)=>chest.source switch
        {
            LootSource.FirstClear=>"Первая победа",LootSource.Chapter=>"Сокровище главы",
            LootSource.Forge=>"Сундук мастера",_=>"Походный сундук"
        };

        void LootSummary()
        {
            int y=match.phase==Phase.Victory?147:110;
            int kinds=0;
            foreach(int count in collected) if(count>0) kinds++;
            int dx=match.Endless?17:0;
            y=Mathf.Min(y,(match.phase==Phase.Victory?754:694)-156-25*kinds);
            Frame(946+dx,y,301,156+25*kinds,Brass);
            Text(958+dx,y+13,276,"ПОЛЕВАЯ ДОБЫЧА",17,Gold,true);
            Text(958+dx,y+44,276,kinds>0?"Сохранено в деревне":"Ничего не подобрано",14,Mint,true);
            int top=y+78;
            for(int i=0;i<collected.Length;i++)
            {
                if(collected[i]==0) continue;
                var def=book.Get((LootKind)i);
                if(i==FirstChest) Diamond(974+dx,top+12,7,rareColors[def.rarity]);
                else CacheIcon(i,960+dx,top-2,28);
                Text(990+dx,top,180,def.title,14,Paper);
                Text(1170+dx,top,65,"×"+collected[i],14,Gold,true);
                top+=25;
            }
            if(Button(966+dx,top+11,262,"Добыча  •  Сундуки "+Vault.chests.Count)) OpenTreasury();
        }

        void ChestArt(float lift,Color trim,bool available)
        {
            int frame=FirstChest+Mathf.RoundToInt(lift*(CacheRows*CacheCols-1-FirstChest));
            CacheIcon(frame,890,179,184,available?1:.42f);
            if(lift<=0) return;
            for(int i=0;i<11;i++)
            {
                float t=Mathf.Repeat(Time.unscaledTime*.62f+i*.29f,1);
                Diamond(919+i*12,278-78*t*lift,5*(1-t),i%2==0?trim:Mint);
            }
        }

        void TreasuryPanel()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.08f,.75f));
            Frame(56,44,1168,628,Brass);
            Text(88,65,620,"Сокровищница",30,Gold);
            Text(692,75,504,$"{HeroNames[choice]}    •    Золото {wallet.gold}    •    Сундуки {Vault.chests.Count}",17,Mint,true);
            Panel(86,119,1107,1,Brass);
            Text(90,132,624,"ЗАПАСЫ ДЕРЕВНИ",16,Gold);
            for(int i=0;i<book.definitions.Length-1;i++)
            {
                var kind=(LootKind)(i<FirstChest?i:i+1);
                var def=book.Get(kind);
                int x=89+i%3*224,y=167+i/3*55;
                int count=Vault.Count(kind,choice);
                Frame(x,y,215,51,inspected==kind?Gold:Ocean);
                var color=count>0?rareColors[def.rarity]:Muted;
                ResourceIcon(kind,x+2,y+3,44,count>0?1:.51f);
                Text(x+49,y+1,160,def.title,15,color);
                Text(x+49,y+23,160,$"×{count}   •   {(count+def.stack-1)/def.stack} стоп.",12,Muted);
                if(GUI.Button(new Rect(x,y,215,51),GUIContent.none,GUIStyle.none)) inspected=kind;
            }
            var detail=book.Get(inspected);
            bool feedback=Time.unscaledTime<messageUntil;
            ResourceIcon(inspected,651,494,62);
            Text(90,504,476,feedback?treasuryMessage:detail.description,16,feedback?Gold:Paper);
            Text(90,531,476,$"{rareNames[detail.rarity]}   •   До {detail.stack} в стопке   •   Цена {detail.value} зол.",14,Muted);
            if(Button(90,594,152,"Продать 1"))
            {
                if(wallet.gold<=int.MaxValue-detail.value && Vault.Spend(inspected,1,choice))
                {
                    wallet.gold+=detail.value;SaveAccount();sound.Play(Cue.Gold);
                    TreasuryMessage(detail.title+"   •   +"+detail.value+" золота");
                }
                else TreasuryMessage("Нет предмета для продажи или казна заполнена");
            }
            if(Button(253,594,135,"Зелье")) Craft(0);
            if(Button(398,594,140,"Ярость")) Craft(2);
            if(Button(548,594,203,"Сундук мастера")) Craft(1);
            void Ingredient(int x,LootKind kind,int amount)
            {
                CacheIcon((int)kind,x,557,32);
                Text(x+31,560,21,"×"+amount,13,Vault.Count(kind,choice)>=amount?Mint:Coral,true);
            }
            Ingredient(265,LootKind.Herb,2);
            Ingredient(324,LootKind.Root,1);
            Ingredient(413,LootKind.Flower,2);
            Ingredient(473,LootKind.Crystal,1);
            Ingredient(545,LootKind.Wood,4);
            Ingredient(597,LootKind.Stone,3);
            Ingredient(649,LootKind.Ore,2);
            Ingredient(701,LootKind.Crystal,1);
            Frame(772,136,420,438,Ocean);
            DrawChest();
            if(Button(780,594,408,"Вернуться   [Esc]")) treasury=false;
        }

        void TreasuryMessage(string text)
        {
            treasuryMessage=text;messageUntil=Time.unscaledTime+2.3f;
        }

        void Craft(int recipe)
        {
            int[] cost=recipe==0?new[]{0,0,0,0,2,0,1}:recipe==2?new[]{0,0,0,1,0,2}:new[]{4,2,3,1};
            for(int i=0;i<cost.Length;i++) if(Vault.Count((LootKind)i,choice)<cost[i])
            {
                inspected=(LootKind)i;
                TreasuryMessage(book.Get(inspected).title+"   •   Не хватает "+(cost[i]-Vault.Count(inspected)));
                return;
            }
            for(int i=0;i<cost.Length;i++) if(cost[i]>0) Vault.Spend((LootKind)i,cost[i],choice);
            string id=System.Guid.NewGuid().ToString("N");
            if(recipe!=1)
            {
                inspected=recipe==0?LootKind.Potion:LootKind.Elixir;
                TreasuryMessage("Создано   •   "+book.Get(inspected).title);
                Vault.Collect(new LootAward{kind=inspected,quantity=1,source=LootSource.Forge,run=id,level="village"},profiles[choice]);
            }
            else
            {
                var level=chapter.levels[chapter.Frontier(account.progress)];
                Vault.Seal(id,LootSource.Forge,level,Vault.Distribute(book.Roll(lootRandom,LootSource.Forge,level,id,choice),choice,lootRandom));
                chestIndex=Vault.chests.Count-1;revealed=null;
                TreasuryMessage("Создан сундук мастера");
            }
            SaveAccount();sound.Play(Cue.Gold);
        }

        void DrawChest()
        {
            int n=Vault.chests.Count;
            chestIndex=Mathf.Clamp(chestIndex,0,Mathf.Max(0,n-1));
            var chest=revealed??(n==0?null:Vault.chests[chestIndex]);
            Color tone=chest==null?Muted:chest.source==LootSource.Chapter?Lilac:Gold;
            Text(780,151,404,chest==null?"Сундуков пока нет":ChestTitle(chest),22,tone,true);
            float t=revealed!=null?Mathf.SmoothStep(0,1,(Time.unscaledTime-openedAt)*3):0;
            if(revealed!=null && selectedReward!=null && displayedReward==selectedReward && rewardTarget)
                GUI.DrawTexture(new Rect(893,178,178,178),rewardTarget);
            else ChestArt(t,tone,chest!=null);
            if(chest==null)
            {
                Text(790,391,384,"Первая победа на каждом уровне",16,Paper,true);
                Text(790,421,384,"гарантирует сундук с экипировкой.",16,Paper,true);
                return;
            }
            if(revealed!=null)
            {
                int y=359;
                foreach(var a in chest.contents)
                {
                    bool gear=a.kind==LootKind.Gear;
                    var row=new Rect(786,y,392,gear?48:28);
                    bool hover=row.Contains(Event.current.mousePosition);
                    if(a==selectedReward || hover) Panel(row.x,row.y,row.width,row.height,new Color(.25f,.83f,.83f,.14f));
                    if(GUI.Button(row,GUIContent.none,GUIStyle.none))
                    {
                        selectedReward=a==selectedReward?null:a;
                        sound.Play(Cue.Tap);
                    }
                    string title=gear?lootNames[a.hero,a.slot]+"  •  "+HeroNames[a.hero]+"  •  "+(a.stored?"Склад":"Рюкзак"):
                        book.Get(a.kind).title+"  ×"+Mathf.Max(a.quantity,a.issuedQuantity);
                    if(gear) LootIcon(a.Gear,797,y-5,46);
                    else CacheIcon((int)a.kind,805,y-2,31);
                    Text(842,y,339,title,gear?14:16,rareColors[gear?a.rarity:book.Get(a.kind).rarity],true);
                    y+=28;
                    if(gear)
                    {
                        Text(842,y-4,339,rareNames[a.rarity]+"   •   "+PowerText(a),13,Paper,true);
                        y+=20;
                    }
                }
                if(y<=470) Text(785,470,394,selectedReward==null?"Нажмите на награду для осмотра":"Повторный клик вернёт сундук",12,Muted,true);
                if(Button(812,503,340,"Получено")){revealed=null;selectedReward=null;}
                return;
            }
            Text(790,359,384,chest.source==LootSource.Forge?"Звёздный Дол":ChestOrigin(chest.level),15,Mint,true);
            Text(790,389,384,chest.source==LootSource.Chapter?"Эпическая вещь для победителя":
                chest.source==LootSource.Repeat?"Припасы или снаряжение":"Редкая или эпическая вещь",15,Paper,true);
            if(n>1)
            {
                if(Button(804,431,68,"<")) chestIndex=(chestIndex+n-1)%n;
                Text(880,441,204,$"{chestIndex+1} / {n}",17,Paper,true);
                if(Button(1092,431,68,">")) chestIndex=(chestIndex+1)%n;
            }
            if(Button(812,503,340,"Открыть сундук"))
            {
                revealed=Vault.Open(chest.id,profiles[choice]);
                if(revealed==null)
                {
                    TreasuryMessage("Освободите место в рюкзаке или на складе");
                    return;
                }
                openedAt=Time.unscaledTime;
                SaveAccount();sound.Play(Cue.Gold);
            }
        }

        string ChestOrigin(string level)
        {
            foreach(var region in chapters)
            {
                int i=region.IndexOf(level);
                if(i>=0) return region.levels[i].title;
            }
            return level;
        }
    }
}

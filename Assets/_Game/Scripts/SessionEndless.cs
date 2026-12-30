using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        const string Survival="endless";
        EndlessRules survival;
        bool endlessTab,retired;
        EndlessScore attempt;
        int lastPayout;
        int historyPage,historyHero=-1;
        Battlefield historyMap;
        float paidUntil;
        static string Elapsed(int seconds)=>$"{seconds/60:D2}:{seconds%60:D2}";

        void StartEndless()
        {
            if(saveError) return;
            destination=Survival;
            StartSelected();
        }

        void PrepareEndless()
        {
            rules=Instantiate(rules);
            rules.seed=0;
            rules.activeLimit=Mathf.Min(rules.activeLimit,survival.crowdLimit);
            rules.healthScale=survival.healthStep;
            rules.damageScale=survival.damageStep;
            rules.interval=survival.breakTime;
            // Keep arena-specific boss phases and loot filters, without a campaign completion.
            var final=chapters[(int)map].levels[^1];
            stage=new LevelDefinition{id=Survival+"-"+map,chapter=(int)map,order=1,
                bossPhase=final.bossPhase,title=final.title};
            attempt=account.endless.Begin(choice,map);
            runId=attempt.id;
        }

        void PayWave()
        {
            if(testRun || saveError) return;
            int before=attempt.gold;
            if(!account.endless.Pay(runId,match,wallet,survival)) return;
            lastPayout=attempt.gold-before;
            paidUntil=Time.time+3;
            if(match.wave%survival.lootEvery==0)
            {
                var bundle=RollLoot(LootSource.Endless);
                if(bundle!=null) CollectAwards(bundle);
            }
            stage.order=match.wave+1;
            // Both the paid wave index and the wallet share one account snapshot.
            SaveAccount();
            lootDirty=false;
        }

        void LeaveEndless()
        {
            if(!match.Endless || match.Finished) return;
            retired=true;
            paused=false;
            Time.timeScale=1;
            match.phase=Phase.Defeat;
            FinishRun();
            StopCombat();
            Close();
            CursorState();
        }

        void EndlessPanel()
        {
            for(int i=0;i<3;i++)
            {
                int x=883+115*i;
                bool active=i==(int)map;
                var c=active?Gold:Muted;
                Frame(x,125,109,48,active?Gold:Ocean);
                if(active) Panel(x+2,127,105,44,Ocean);
                Text(x,134,109,i==0?"Лес":i==1?"Перевал":"Кальдера",16,c,true);
                if(GUI.Button(new Rect(x,125,109,48),GUIContent.none,GUIStyle.none))
                {map=(Battlefield)i;sound.Play(Cue.Tap);}
            }
            SurvivalPreview();
            Panel(886,334,336,1,Brass);
            if(historyHero!=choice || historyMap!=map)
            {
                historyHero=choice;
                historyMap=map;
                historyPage=0;
            }
            var best=account.endless.Best(choice,map);
            if(best==null)
            {
                Text(882,348,344,"РЕКОРДЫ   •   "+HeroNames[choice],16,Gold,true);
                Emblem(choice+1,1054,433,70);
                Text(881,485,345,"Первый забег на этой арене",16,Muted,true);
                return;
            }
            int count=0;
            var history=account.endless.history;
            for(int i=history.Count-1;i>=0;i--)
            {
                var past=history[i];
                if(past.hero!=choice || past.map!=map || !past.closed) continue;
                if(++count==historyPage) best=past;
            }
            if(count>0)
            {
                if(Button(883,336,47,"‹")) historyPage=(historyPage+count)%(count+1);
                if(Button(1178,336,47,"›")) historyPage=(historyPage+1)%(count+1);
            }
            string title=historyPage==0?"Рекорды   •   "+HeroNames[choice]:
                $"Забег {historyPage} / {count}   •   "+(best.interrupted?"Прерван":best.retired?"Выход":"Ядро пало");
            Text(936,347,236,title,16,Gold,true);
            void Card(int column,int row,string title,string value)
            {
                int x=884+174*column,y=388+57*row;
                Panel(x,y,165,52,Ocean);
                Text(x,y,165,title,12,Muted,true);
                Text(x,y+18,165,value,17,Paper,true);
            }
            Card(0,0,"Волны",best.paid.ToString());
            Card(1,0,"Время",Elapsed(best.seconds));
            Card(0,1,"Враги",best.kills.ToString());
            Card(1,1,"Боссы",best.bosses.ToString());
            Card(0,2,"Урон за бой",best.damage.ToString("0"));
            Card(1,2,"Золото",best.gold.ToString());
        }

        void EndlessResults()
        {
            if(!testRun && !saveError)
            {
                TreasuryReport();
                LootSummary();
            }
            Frame(332,60,616,595,Gold);
            Text(332,81,616,"ВЫЖИВАНИЕ   •   "+MapNames[(int)map],17,Mint,true);
            Text(332,122,616,retired?"Забег завершён":"Ядро разрушено",32,retired?Paper:Coral,true);
            var best=account.endless.Best(owner,map);
            Text(379,193,240,HeroNames[owner],16,Gold);
            Text(623,193,131,"За забег",15,Muted,true);
            Text(759,193,146,"Рекорд",15,Gold,true);
            void Stat(int index,string title,string value,string record)
            {
                int y=230+index*42;
                if(index%2==0) Panel(370,y,540,42,Ocean);
                Text(380,y+5,226,title,16,Paper);
                Text(623,y+5,131,value,18,Mint,true);
                Text(759,y+5,146,record??"—",17,Gold,true);
            }
            Stat(0,"Завершено волн",match.wave.ToString(),best?.paid.ToString());
            Stat(1,"Время в бою",Elapsed((int)match.seconds),best==null?null:Elapsed(best.seconds));
            Stat(2,"Враги",match.kills.ToString(),best?.kills.ToString());
            Stat(3,"Боссы",match.bosses.ToString(),best?.bosses.ToString());
            Stat(4,"Суммарный урон",match.dealt.ToString("0"),best?.damage.ToString("0"));
            Stat(5,"Золото деревни","+"+attempt.gold,best?.gold.ToString());
            Text(370,508,540,saveError?"Не удалось сохранить забег":testRun?"Тестовый бой   •   Награды отключены":
                $"Оплачено волн   {attempt.paid}    •    В казне   {wallet.gold}",16,Gold,true);
            if(Button(375,566,255,"Новый забег")) {destination=Survival;Load("Arena_01");}
            if(Button(650,566,255,"В деревню")) Load("MainMenu");
        }
    }
}

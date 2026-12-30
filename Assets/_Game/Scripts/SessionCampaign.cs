using System;
using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        static CampaignSaveData travellingAccount;
        static string destination;
        CampaignSaveData account;
        CampaignDefinition chapter;
        CampaignDefinition[] chapters;
        int LatestChapter
        {
            get
            {
                int c=0;
                while(c+1<chapters.Length && account.progress.Cleared(chapters[c].levels[^1].id)) c++;
                return c;
            }
        }

        bool SelectChapter(int id)
        {
            if(id<0 || id>LatestChapter) return false;
            chapter=chapters[id];
            selectedStage=chapter.Frontier(account.progress);
            return true;
        }
        LevelDefinition stage;
        bool IsCampaign=>stage!=null && !match.Endless;
        CampaignReceipt receipt;
        string runId;
        bool saveError,classicTab;
        int selectedStage;

        void OpenAccount()
        {
            petBook=Resources.Load<PetBook>("PetBook");
            recruits=Resources.Load<RecruitBook>("RecruitBook");
            book=Resources.Load<LootBook>("TreasureBook");
            gardenBook=Resources.Load<GardenBook>("GardenBook");
            chapters=new[]{Resources.Load<CampaignDefinition>("ForestCampaign"),
                Resources.Load<CampaignDefinition>("PassCampaign"),Resources.Load<CampaignDefinition>("CalderaCampaign")};
            account=travellingAccount;
            travellingAccount=null;
            try
            {
                if(account==null && !isolated) account=CampaignStore.Read()??
                    CampaignStore.Import(recordKeys,profiles,records);
                if(account!=null && !account.Unpack(profiles,records))
                    throw new InvalidOperationException("Invalid profile.");
                if(account!=null && !account.progress.vault.catalog) account.progress.EnableInventory(profiles,book);
            }
            catch(Exception e)
            {
                Debug.LogWarning("Cannot open account. Saves disabled. "+e.Message);
                account=null;
                saveError=true;
            }
            if(account==null)
            {
                account=new CampaignSaveData();
                for(int i=0;i<profiles.Length;i++) profiles[i]=new HeroProfile(i);
                account.progress.EnableInventory(profiles,book);
            }
            wallet=travelWallet??account.wallet;
            account.wallet=wallet;
            survival=Resources.Load<EndlessRules>("EndlessRules");
            travelWallet=null;
            SelectChapter(LatestChapter);
            if(!menu && destination==Survival) PrepareEndless();
            else if(!menu && destination!=null)
            {
                int target=Array.FindIndex(chapters,c=>c.IndexOf(destination)>=0);
                if(!SelectChapter(target)){destination=null;return;}
                int index=chapter.IndexOf(destination);
                if(index>=0 && index<=selectedStage)
                {
                    stage=chapter.levels[index];
                    map=chapter.arena;
                    runId=Guid.NewGuid().ToString("N");
                    rules=stage.CreateRules(rules);
                }
            }
            destination=null;
        }

        void SaveAccount()
        {
            if(saveError) return;
            gardenDirty=false;
            gardenSaveIn=30;
            account.Pack(profiles,records);
            if(isolated) return;
            try {CampaignStore.Write(account);}
            catch(Exception e)
            {
                saveError=true;
                Debug.LogWarning("Account write failed. "+e.Message);
            }
        }

        void StartCampaign()
        {
            if(saveError || (int)chapter.arena>LatestChapter || selectedStage<0 || selectedStage>chapter.Frontier(account.progress)) return;
            destination=chapter.levels[selectedStage].id;
            map=chapter.arena;
            StartSelected();
        }

        LevelDefinition NextStage()
        {
            if(match.phase!=Phase.Victory)
            {
                var latest=chapters[LatestChapter];
                return latest.levels[latest.Frontier(account.progress)];
            }
            if(testRun || receipt==null) return stage;
            int current=chapter.IndexOf(stage.id);
            if(current+1<chapter.levels.Length) return chapter.levels[current+1];
            return stage.chapter<LatestChapter?chapters[stage.chapter+1].levels[0]:stage;
        }

        void ContinueBattle()
        {
            if(stage!=null) destination=NextStage().id;
            Load("Arena_01");
        }

        void ChapterPanel()
        {
            var progress=account.progress;
            int unlocked=chapter.Frontier(progress);
            int complete=unlocked+(progress.Cleared(chapter.levels[unlocked].id)?1:0);
            Text(883,113,342,$"{MapNames[(int)chapter.arena]}    •    {complete} / {chapter.levels.Length}",18,Paper,true);
            Meter(888,154,332,(float)complete/chapter.levels.Length,Mint);
            for(int i=0;i<chapter.levels.Length;i++)
            {
                int x=888+i%5*68,y=180+i/5*57;
                bool selected=selectedStage==i,locked=i>unlocked;
                var color=selected?Gold:locked?Muted:Mint;
                Frame(x,y,60,48,locked?Ocean:color);
                if(selected) Panel(x+3,y+3,54,42,Ocean);
                Text(x,y+7,60,(i+1).ToString("00"),19,color,true);
                if(i<complete) Diamond(x+30,y+43,5,Mint);
                if(!locked && GUI.Button(new Rect(x,y,60,48),GUIContent.none,GUIStyle.none))
                {selectedStage=i;sound.Play(Cue.Tap);}
            }
            var level=chapter.levels[selectedStage];
            bool first=!progress.Cleared(level.id);
            int xp=Math.Min(HeroProfile.MaxXP-profiles[choice].experience,level.Experience(.75f,5));
            Text(883,300,342,level.title,22,Gold,true);
            Text(883,339,342,$"{level.difficulty}   •   Волн {level.waves.Length}   •   Старт {level.startingGold} зол.",15,Paper,true);
            Text(883,372,342,first?(level.boss?"Сундук главы и сундук победы":"Сундук за первое прохождение"):"Шанс походного сундука "+book.repeatChance+"%",14,Mint,true);
            CampaignPurse(level,first,xp);
            for(int i=0;i<chapters.Length;i++)
            {
                bool locked=i>LatestChapter;
                int x=889+112*i;
                Frame(x,531,106,35,chapter==chapters[i]?Gold:Ocean);
                Text(x,535,106,(locked?"×  ":"")+(i==0?"Лес":i==1?"Перевал":"Кальдера"),14,locked?Muted:Paper,true);
                if(!locked && GUI.Button(new Rect(x,531,106,35),GUIContent.none,GUIStyle.none))
                {SelectChapter(i);sound.Play(Cue.Tap);}
            }
        }

        void StorageButton()
        {
            if(Button(56,559,315,$"Рюкзак   •   {Vault.Used(false,choice)} / 24     Склад   •   {Vault.Used(true)}"))
                OpenBags(choice,0);
        }
    }
}

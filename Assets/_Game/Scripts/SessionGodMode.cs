using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra
{
    public partial class Session
    {
        bool godPanel,testRun,heroImmortal,coreImmortal,testUltimate;
        float beforePanel;
        bool UltimateAvailable=>profile.Unlocked || testUltimate;

        bool HandleGodMode(Keyboard key)
        {
            if(key!=null && (key.f1Key.wasPressedThisFrame || (godPanel && key.escapeKey.wasPressedThisFrame)))
            {
                if(godPanel) CloseGodMode();
                else
                {
                    godPanel=true;
                    beforePanel=Time.timeScale;
                    Time.timeScale=0;
                    CursorState();
                }
                return true;
            }
            return godPanel;
        }

        void CloseGodMode()
        {
            godPanel=false;
            Time.timeScale=beforePanel;
            // Spend the granted souls through the usual card queue, including during preparation.
            if(!talents.Choosing && !talents.Capped && match.xp>=talents.Cost) CheckLevel();
            CursorState();
        }

        enum TestAction { Gold,Souls,Restore,HeroShield,CoreShield,Ultimate,Recharge }

        void TestCommand(TestAction action,int amount=0)
        {
            if(!godPanel || match.Finished) return;
            switch(action)
            {
                case TestAction.Gold:
                    if(amount<=0 || match.gold>=1000000) return;
                    match.gold=Mathf.Min(1000000,match.gold+amount);
                    break;
                case TestAction.Souls:
                    if(amount<=0 || talents.Capped) return;
                    int grant=Mathf.Min(amount,1000000-match.xp);
                    if(grant<=0) return;
                    match.xp+=grant;
                    match.souls+=grant;
                    break;
                case TestAction.Restore:
                    if(!hp.Alive) ReviveHero();
                    hp.Heal(MaxHp,MaxHp);
                    match.core.Heal(rules.coreHP,rules.coreHP);
                    for(int i=0;i<4;i++) struckAt[i]=-10;
                    break;
                case TestAction.HeroShield: heroImmortal=!heroImmortal; break;
                case TestAction.CoreShield: coreImmortal=!coreImmortal; break;
                case TestAction.Ultimate: testUltimate=!testUltimate; break;
                case TestAction.Recharge: dash=swing=ultimateLeft=rainTimer=0; break;
            }
            CheckpointLoot();
            testRun=true;
        }

        void HitCore(float damage)
        {
            if(!coreImmortal) match.core.Hit(damage);
        }

        void GodModePanel()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.018f,.05f,.75f));
            Frame(263,38,754,644,Gold);
            Text(263,54,754,"РЕЖИМ БОГА",30,Gold,true);
            Text(263,101,754,testRun?"Тестовый матч   •   Победы и рекорды не сохраняются":
                "Любая команда отключит сохранение победы и рекорда в этом матче",16,Muted,true);
            Panel(297,146,686,1,Brass);

            void Command(float x,float y,float width,string title,TestAction action,int amount=0)
            {
                if(Button(x,y,width,title)) TestCommand(action,amount);
            }
            void Toggle(float x,float y,string title,bool active,TestAction action)
            {
                Command(x,y,333,title+(active?"   ВКЛ":"   ВЫКЛ"),action);
                Panel(x+7,y+6,4,36,active?Mint:Muted);
            }
            Text(299,164,203,$"Золото   {match.gold}",19,Gold);
            Command(510,155,145,"+100",TestAction.Gold,100);
            Command(673,155,145,"+1 000",TestAction.Gold,1000);
            Command(836,155,145,"+10 000",TestAction.Gold,10000);
            Text(299,223,203,"Души   "+match.xp,19,Lilac);
            Text(299,253,203,talents.Capped?"Максимальный уровень":$"Ур. {talents.Level}   •   Нужно {talents.Cost}",14,Muted);
            if(!talents.Capped)
            {
                Command(510,228,145,"+10",TestAction.Souls,10);
                Command(673,228,145,"+100",TestAction.Souls,100);
                if(match.xp<talents.Cost) Command(836,228,145,"+1 уровень",TestAction.Souls,talents.Cost-match.xp);
                else Text(836,237,145,"Карты готовы",16,Mint,true);
            }
            Text(297,287,686,"Выбор карточек откроется после закрытия панели",15,Muted,true);
            Panel(297,329,686,1,Brass);
            Text(297,341,333,$"Герой   {hp.Value:0} / {MaxHp:0}",18,Mint,true);
            Text(650,341,333,$"Ядро   {match.core.Value:0} / {rules.coreHP}",18,Mint,true);
            Toggle(297,382,"Бессмертие героя",heroImmortal,TestAction.HeroShield);
            Toggle(650,382,"Защита Ядра",coreImmortal,TestAction.CoreShield);
            Command(297,447,333,hp.Alive?"Вылечить героя и Ядро":"Воскресить и вылечить",TestAction.Restore);
            Command(650,447,333,"Сбросить перезарядки",TestAction.Recharge);
            if(!profile.Unlocked) Toggle(297,512,"Ульта на ПКМ",testUltimate,TestAction.Ultimate);
            else Text(297,522,333,"Ульта уже открыта",17,Mint,true);
            Text(650,522,333,UltimateName(owner)+"   •   Только в бою",15,Lilac,true);
            Panel(297,582,686,1,Brass);
            if(Button(438,604,404,"Закрыть   [F1 / Esc]")) CloseGodMode();
        }
    }
}

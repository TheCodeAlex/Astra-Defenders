using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        void TreasuryCoin(float x,float y,float size)
        {
            Emblem(5,x,y,size);
            float light=Mathf.Pow(Mathf.Max(0,Mathf.Cos(Time.unscaledTime*3.4f)),6);
            if(light<.03f) return;
            x+=size*.23f;y-=size*.26f;
            float radius=size*.25f*light;
            Panel(x-1,y-radius,2,2*radius,Paper);
            Panel(x-radius*.7f,y-1,radius*1.4f,2,Paper);
            Diamond(x,y,5*light,Gold);
        }

        void CampaignPurse(LevelDefinition level,bool first,int xp)
        {
            for(int i=0;i<2;i++)
            {
                int x=886+172*i;
                bool active=first==(i==0);
                Color color=active?Gold:Muted;
                Frame(x,410,163,74,active?Gold:Ocean);
                if(active) Panel(x+2,412,159,70,new Color(.89f,.56f,.16f,.12f));
                Text(x,412,163,i==0?(first?"Первая победа":"Уже получено"):"Повтор",14,color,true);
                if(active) TreasuryCoin(x+50,460,31);
                else Emblem(5,x+50,460,23);
                Text(x+73,442,86,"+"+level.Reward(i==0),21,color);
            }
            string exp=xp>0?$"≈ {xp} опыта":"Макс. уровень";
            Text(883,489,342,first?$"Включая бонус +{level.firstGold}   •   {exp}":$"За победу   •   {exp}",14,Mint,true);
        }

        void SurvivalPreview()
        {
            int sum=0;
            const int count=5;
            for(int w=1;w<=count;w++)
            {
                int gain=survival.Preview(map,w);
                sum+=gain;
                bool boss=w%survival.bossEvery==0;
                int x=886+(w-1)*68;
                Frame(x,220,61,55,boss?Coral:Ocean);
                Text(x,217,61,boss?"БОСС":"0"+w,12,boss?Coral:Muted,true);
                Text(x,239,61,"+"+gain,17,boss?Gold:Paper,true);
            }
            TreasuryCoin(937,199,31);
            Text(961,182,251,$"Волны 1–{count}   •   +{sum} золота",17,Gold);
            int cap=survival.Reward(map,1+Mathf.RoundToInt(survival.bonusLimit[(int)map])*survival.raiseEvery,0);
            Text(881,274,345,$"Каждые {survival.raiseEvery} волн +1 до {cap}   •   Босс +{survival.bossGold[(int)map]}",14,Paper,true);
            Text(881,298,345,"Золото сохраняется после каждой волны",13,Mint,true);
        }

        void PayoutNotice(bool waiting)
        {
            if(testRun || saveError || match.wave<1) return;
            float left=paidUntil-Time.time;
            if(left<=0)
            {
                if(!waiting) return;
                Panel(506,79,268,31,HudGlass);
                int next=match.wave+1;
                Text(506,79,268,$"Волна {next}   •   +{survival.Preview(map,next)} в казну",14,Gold,true);
                return;
            }
            float t=Mathf.Clamp01((3-left)*1.6f);
            float y=81+7*(1-t)*(1-t);
            bool boss=match.wave%survival.bossEvery==0;
            Frame(491,y,298,35,boss?Coral:Brass);
            TreasuryCoin(515,y+17,28);
            Text(535,y+1,242,$"+{lastPayout} в казну   •   За забег {attempt.gold}",15,Gold,true);
            if(t>=1) return;
            for(int i=0;i<(boss?12:6);i++)
            {
                float angle=i*2.4f;
                Diamond(515+Mathf.Cos(angle)*(13+27*t),y+17+Mathf.Sin(angle)*(12+12*t)-14*t,
                    5*(1-t),i%2==0?Gold:Paper);
            }
        }

        void TowerExpenses(out int built,out int improved)
        {
            built=improved=0;
            foreach(var p in plots)
            {
                if(p.level<=0) continue;
                var levels=rules.Tower(p.kind);
                built+=levels[0].cost;
                for(int i=1;i<p.level;i++) improved+=levels[i].cost;
            }
        }

        void TreasuryReport()
        {
            Frame(25,110,282,464,Brass);
            Text(25,125,282,"КАЗНА ДЕРЕВНИ",17,Gold,true);
            TreasuryCoin(116,187,49);
            Text(151,168,143,"+"+attempt.gold,26,Gold);
            string rate=match.seconds>=60?$"{attempt.gold*60f/match.seconds:F1} золота / мин":"Меньше минуты";
            Text(25,215,282,rate,15,Mint,true);
            int n=attempt.paid;
            int basic=Mathf.Min(attempt.gold,n*survival.Reward(map,1,0));
            int bosses=Mathf.Min(attempt.gold-basic,n/survival.bossEvery*Mathf.RoundToInt(survival.bossGold[(int)map]));
            int extra=attempt.gold-basic-bosses;
            float scale=234f/Mathf.Max(1,attempt.gold);
            Panel(49,258,234,7,Ocean);
            Panel(49,258,basic*scale,7,Gold);
            Panel(49+basic*scale,258,extra*scale,7,Mint);
            Panel(49+(basic+extra)*scale,258,bosses*scale,7,Coral);
            void Line(int y,string label,int amount,Color c)
            {
                Diamond(55,y+15,7,c);
                Text(70,y,153,label,15,Paper);
                Text(222,y,64,amount.ToString(),16,c,true);
            }
            Line(278,"За волны",basic,Gold);
            Line(309,"За серию",extra,Mint);
            Line(340,"За боссов",bosses,Coral);
            Panel(48,388,236,1,Brass);
            Text(25,402,282,"БОЕВОЕ ЗОЛОТО",16,Paper,true);
            TowerExpenses(out int built,out int improved);
            Line(443,"Постройка",built,Lilac);
            Line(474,"Улучшения",improved,Lilac);
            Text(25,524,282,"Действует только в бою",14,Muted,true);
        }
    }
}
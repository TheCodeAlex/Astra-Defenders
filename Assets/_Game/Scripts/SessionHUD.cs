using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color Muted=new(.73f,.81f,.86f), Amber=new(1,.68f,.27f);
        readonly Color[] school={new(1,.46f,.23f),new(.39f,.89f,1),new(.82f,.62f,1)};
        Texture2D compass;
        LineRenderer rangeCircle;
        Transform rangeField;
        int preview;
        Color CoreColor=>match.CoreStage switch{0=>Mint,1=>Gold,2=>Amber,_=>Coral};

        void Compass()
        {
            if(!compass)
            {
                const int size=384;
                compass=new Texture2D(size,size,TextureFormat.RGBA32,false);
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    float a=(x+.5f-size/2)*.5f,b=(y+.5f-size/2)*.5f;
                    float r=Mathf.Sqrt(a*a+b*b);
                    if(r>95) continue;
                    Color c=new(.035f,.09f,.14f,.90f);
                    if(r>78) c=Ink;
                    if(Mathf.Abs(r-94)<.75f || Mathf.Abs(r-78)<.45f) c=Brass;
                    if(Mathf.Abs(r-37)<.42f||Mathf.Abs(r-58)<.45f) c=new(.18f,.31f,.36f,.85f);
                    if(r>71 && r<77 && Mathf.Cos(Mathf.Atan2(a,b)*48)>.944f) c=Brass;
                    pixels[x+y*size]=c;
                }
                compass.SetPixels32(pixels);compass.Apply(false,true);
            }
            const float cx=1156,cy=215;
            var saved=GUI.matrix;
            GUI.matrix*=Matrix4x4.TRS(new Vector3(1177,100),Quaternion.identity,one*.85f)*Matrix4x4.Translate(new Vector3(-cx,-cy));
            GUI.DrawTexture(new Rect(cx-96,cy-96,192,192),compass);
            Vector2 Point(Vector3 pos)
            {
                var v=Quaternion.Euler(0,-yaw,0)*pos;
                return new Vector2(cx,cy)+Vector2.ClampMagnitude(new Vector2(v.x,-v.z)*1.51f,72);
            }
            void Mark(Vector3 pos,Color c,float size)
            {
                var v=Point(pos);
                Panel(v.x-size/2,v.y-size/2,size,size,c);
            }
            var laneColor=new Color(.27f,.4f,.43f,.55f);
            for(int i=0;i<4;i++)
            {
                int stepSize=map==Battlefield.Forest?45:5;
                for(int z=0;z<45;z+=stepSize)
                {
                    var a=Point(ArenaLayout.Road(map,routes[i],z));
                    var d=Point(ArenaLayout.Road(map,routes[i],z+stepSize))-a;
                    var matrix=GUI.matrix;
                    RotateUI(a.x,a.y,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                    Panel(a.x,a.y-4,d.magnitude+.5f,8,laneColor);
                    GUI.matrix=matrix;
                }
                float hit=StrikeGlow(i);
                if(hit>0)
                {
                    var p=Point(routes[i]*(9+8*(1-hit)));
                    Diamond(p.x,p.y,12,new Color(.1f,.02f,.01f,hit));
                    Diamond(p.x,p.y,8,new Color(1,.23f,.13f,hit));
                }
                var pos=Point(routes[i]*45);
                var labelPos=(pos-new Vector2(cx,cy))*1.26f;
                bool active=(match.Plan.mask & (1<<i))!=0;
                Color c=i==match.Plan.bossLane?Coral:active?Gold:Muted;
                Text(cx+labelPos.x-10,cy+labelPos.y-12,20,directions[i].Substring(0,1),12,c,true);
                if(active)
                {
                    float pulse=Mathf.Repeat(Time.time*.74f,1);
                    var soft=c;soft.a=.48f*(1-pulse);
                    Diamond(pos.x,pos.y,10+11*pulse,soft);
                    Diamond(pos.x,pos.y,9,c);
                    var pip=Point(ArenaLayout.Road(map,routes[i],45*(.88f-.63f*pulse)));
                    Diamond(pip.x,pip.y,4,c);
                }
            }
            foreach(var p in plots) Mark(p.position,p.level==0?Muted:school[p.kind],p.level==0?3:6);
            foreach(var orb in orbs) Mark(orb.position,HealthColor,5);
            foreach(var f in foes) Mark(f.Pos,f.Boss?Lilac:Coral,f.Boss?11:5);
            Diamond(cx,cy,9,CoreColor);
            var me=Point(hero.position);
            Diamond(me.x,me.y,10,Ink);Diamond(me.x,me.y,7,Color.white);
            for(int i=0;i<4;i++) Panel(me.x-i,me.y-11+i,1+2*i,1,Color.white);
            GUI.matrix=saved;
        }

        static readonly Color HudGlass=new(.018f,.05f,.105f,.76f);
        Texture2D emblems;
        Material sweep;
        float pickupTime=-1;
        float coreTrail=1,heroTrail=1;
        float dashReadyAt=-1,ultimateReadyAt=-1;

        void UpdateHealthTrails(float dt)
        {
            coreTrail=Mathf.Max(match.core.Value/rules.coreHP,coreTrail-dt*.42f);
            heroTrail=Mathf.Max(hp.Value/MaxHp,heroTrail-dt*.55f);
        }

        void InitCombatHUD()
        {
            emblems=Resources.Load<Texture2D>("BattleEmblems");
            sweep=new Material(Resources.Load<Shader>("AbilitySweep"));
        }

        // Atlas rows start at the upper left. One texel of padding keeps neighbouring tiles out.
        void Emblem(int tile,float cx,float cy,float size)
        {
            const float pad=1f/512;
            var uv=new Rect(tile%4*.25f+pad,(3-tile/4)*.25f+pad,.25f-2*pad,.25f-2*pad);
            GUI.DrawTextureWithTexCoords(new Rect(cx-size/2,cy-size/2,size,size),emblems,uv);
        }

        void VitalityHUD()
        {
            const int x=20, y=18, width=220;
            Panel(x,y,width,94,HudGlass);
            Panel(x,y,width,1,Brass);
            void HealthRow(int top,string title,string value,float fraction,float trail,Color tint)
            {
                Text(x+34,top,105,title,12,tint);
                Text(x+119,top-1,96,value,13,Paper,true);
                Meter(x+38,top+22,170,fraction,tint,4);
                if(trail>fraction) Panel(x+38+170*fraction,top+22,170*(trail-fraction),4,Paper);
            }
            Diamond(x+19,y+18,13,CoreColor);
            Diamond(x+19,y+18,8,Ocean);
            Diamond(x+19,y+18,4,CoreColor);
            HealthRow(y+1,"ЯДРО",$"{Mathf.CeilToInt(match.core.Value)} / {rules.coreHP}",match.core.Value/rules.coreHP,coreTrail,CoreColor);
            for(int i=1;i<4;i++) Panel(x+37+i*42.5f,y+23,2,4,Ink);
            Panel(x+12,y+46,14,4,Coral);Panel(x+17,y+41,4,14,Coral);
            HealthRow(y+31,hp.Alive?HeroNames[owner]:"ВОЗВРАТ",
                hp.Alive?$"{Mathf.CeilToInt(hp.Value)} / {MaxHp}":$"{revive:0.0} с",hp.Value/MaxHp,heroTrail,Coral);
            if(flash>0) Panel(x,y+31,3,26,Coral);

            float pop=Mathf.Clamp01(1-(Time.time-pickupTime)/.35f);
            float size=20+6*Mathf.Sin(Mathf.PI*pop);
            Emblem(5,x+19,y+76,size);
            Text(x+33,y+62,72,match.gold.ToString(),15,Color.Lerp(Gold,Color.white,pop));
            Panel(x+99,y+67,1,18,Brass);
            Emblem(6,x+117,y+75,size);
            Text(x+130,y+62,88,talents.Capped?match.souls.ToString():$"{match.xp} / {talents.Cost}",14,Color.Lerp(Lilac,Color.white,pop));
            Meter(x+134,y+88,74,talents.Capped?1f:(float)match.xp/talents.Cost,Lilac,2);
        }

        void NoticeHUD()
        {
            int y=117;
            if(ally)
            {
                Panel(20,y,220,32,HudGlass);
                Emblem(allyMember.Rig+1,39,y+15,24);
                Text(58,y,113,allyMember.title+(allyRank>0?"  +"+allyRank:""),14,tints[allyMember.Tint]);
                Text(162,y,72,allyDelay>0?$"{allyDelay:0.0} с":"Готов",12,Paper,true);
                Meter(57,y+26,170,1-allyDelay/allyStats.period,tints[allyMember.Tint],2);
                y+=36;
            }
            if(profile.favorite!=Favorite.None){PetStatus(y);y+=47;}
            if(healUntil>Time.time || coreAlarm>Time.time)
            {
                bool alarm=coreAlarm>Time.time;
                Panel(20,y,220,25,HudGlass);
                Text(20,y,220,alarm?$"Ядро под ударом  •  {match.core.Value/rules.coreHP:P0}":$"+{lastHeal:0.#} здоровья",13,alarm?Coral:Mint,true);
                y+=29;
            }
            if(testRun)
            {
                Panel(20,y,220,25,HudGlass);
                Text(20,y,220,"F1   •   ТЕСТ"+(heroImmortal?"   •   Герой ∞":"")+(coreImmortal?"   •   Ядро ∞":""),13,Gold,true);
                y+=29;
            }
            if(gainUntil>Time.time && (gainCoins>0 || gainSouls>0))
            {
                float a=Mathf.Clamp01((gainUntil-Time.time)*4);
                Panel(20,y,220,27,new Color(.02f,.06f,.11f,.86f*a));
                GUI.color=new Color(1,1,1,a);
                Emblem(5,40,y+13,20);
                Emblem(6,137,y+13,20);
                GUI.color=Color.white;
                Text(55,y-1,70,"+"+gainCoins,15,new Color(Gold.r,Gold.g,Gold.b,a));
                Text(151,y-1,83,"+"+gainSouls,15,new Color(Lilac.r,Lilac.g,Lilac.b,a));
                y+=31;
            }
            if(stage!=null) y=TreasureNotice(y);
            SkillStatus(y);
        }

        void Controls()
        {
            if(Free) return;
            NoticeHUD();
            bool opening=match.phase==Phase.Waiting && match.wave==0;
            Panel(20,596,142,106,new Color(.016f,.04f,.09f,.64f));
            void Key(int row,string key,string title,bool highlight=false)
            {
                int y=602+24*row;
                Panel(27,y,48,21,highlight?Gold:new Color(.06f,.13f,.21f,.85f));
                Text(27,y-2,48,key,12,highlight?Ink:Gold,true);
                Text(79,y-2,83,title,13,highlight?Gold:Paper);
            }
            Key(0,"WASD","Движение");
            Key(1,"ЛКМ",RangedHero?"Выстрел":"Взмах");
            if(swing>0) Meter(27,645,48,1-swing/AttackPeriod,RangedHero?school[1]:Gold,2);
            Key(2,"E / B","Стройка",opening);
            Key(3,"Esc","Пауза");
            AbilityHUD();
            if(saveZoomAt>0)
            {
                Panel(1090,200,170,28,HudGlass);
                Text(1090,200,170,$"Камера   {prefs.zoom:0.#} м",14,Paper,true);
                Meter(1090,227,170,Mathf.InverseLerp(Preferences.Near,Preferences.Far,prefs.zoom),Mint,2);
            }
        }

        void PreviewRange()
        {
            if(selected==null || paused || talents.Choosing || match.Finished)
            {
                if(rangeCircle) rangeCircle.gameObject.SetActive(false);
                if(rangeField) rangeField.gameObject.SetActive(false);
                return;
            }
            var kind=selected.level>0?selected.kind:preview;
            var tiers=rules.Tower(kind);
            float reach=tiers[Mathf.Min(selected.level,tiers.Length-1)].range;
            if(!rangeField) rangeField=Symbol(transform,zero,1,kind,3);
            rangeField.gameObject.SetActive(true);
            rangeField.position=selected.position+up*.37f;
            float current=selected.level>0?tiers[selected.level-1].range:reach;
            rangeField.localScale=one*(current/.977f);
            rangeField.GetComponent<Renderer>().sharedMaterial=RuneMaterial(kind,3);
            if(!rangeCircle) rangeCircle=Ring(zero,1,elements[kind],.42f);
            rangeCircle.gameObject.SetActive(true);
            rangeCircle.transform.position=selected.position+up*.36f;
            rangeCircle.transform.localScale=one*reach;
            rangeCircle.sharedMaterial=RuneMaterial(kind,0);
        }

        void Construction()
        {
            var plot=selected;
            int level=plot.level;
            if(level>0){UpgradePanel(plot);return;}
            const int rows=3;
            const float top=164;
            Frame(25,top,350,144+rows*88,Brass);
            Text(25,top+9,350,"Выберите стихию",21,Paper,true);
            Text(25,top+43,350,"Площадка "+(plots.IndexOf(plot)+1)+"   /   "+match.gold+" золота",15,Gold,true);
            for(int i=0;i<rows;i++)
            {
                int k=i;
                var t=rules.Tower(k)[0];
                float y=top+80+i*88;
                var rect=new Rect(40,y,320,78);
                if(rect.Contains(Event.current.mousePosition)) preview=k;
                bool can=match.gold>=t.cost;
                bool active=preview==k;
                Color c=school[k];
                Panel(40,y,320,78,active?Ocean:new Color(.055f,.102f,.16f));
                Panel(40,y,3,78,c);
                Portrait(42,y+1,76,k,1);
                Text(120,y+1,115,names[k],17,c);
                Text(208,y+2,146,can?t.cost+" зол.":"Не хватает "+(t.cost-match.gold),15,can?Gold:Coral,true);
                float damage=t.damage*(1+talents.Bonus(Talent.Engineer));
                Text(120,y+26,236,$"{damage:0.#} урона   •   {t.range} м   •   {t.cooldown:0.##} с",14,Paper);
                string ability=k==0?$"Взрыв {t.effect:0.#} м":k==1?$"Замедление {t.effect*100:0}%":$"Целей {t.effect}";
                Text(120,y+48,231,$"{PrimaryDps(t):0.#} урона/с   •   {ability}",13,c);
                if(can && GUI.Button(rect,GUIContent.none,GUIStyle.none) && Build(plot,k,level)) { PreviewRange(); return; }
            }
            if(Button(40,top+85+rows*88,320,"Снять выбор")) ClearPlot();
        }

        void UpgradePanel(Plot plot)
        {
            int kind=plot.kind, n=plot.level;
            var tiers=rules.Tower(kind);
            bool last=n>=tiers.Length;
            Tier current=tiers[n-1], next=last?current:tiers[n];
            Color c=school[kind];
            Frame(24,156,352,413,c);
            Text(42,160,174,names[kind],20,c);
            for(int i=0;i<tiers.Length;i++)
                Diamond(240+i*25,178,11,i<n?c:Ocean);
            Panel(40,200,320,109,new Color(.055f,.102f,.16f));
            if(last)
            {
                Portrait(39,196,116,kind,n);
                Text(151,218,196,"Уровень 5",21,c,true);
                Text(151,257,196,"Высший ранг",16,Gold,true);
            }
            else
            {
                Portrait(62,194,115,kind,n);
                Portrait(222,194,115,kind,n+1);
                Panel(182,251,33,2,Gold);
                Diamond(214,252,9,Gold);
                Text(42,199,28,n.ToString(),16,Paper,true);
                Text(326,199,28,(n+1).ToString(),16,c,true);
            }
            Text(43,311,147,"Параметры",14,Muted);
            Text(189,311,78,"Сейчас",14,Paper,true);
            Text(272,311,86,last?"Макс.":"Ур. "+(n+1),14,c,true);
            void Pair(int i,string title,float a,float b,string units="")
            {
                float y=336+i*22;
                if(i%2==0) Panel(39,y,322,22,Ocean);
                Text(45,y-1,144,title,15,Paper);
                Text(189,y-1,78,$"{a:0.##}{units}",15,Paper,true);
                Text(272,y-1,86,last?"—":$"{b:0.##}{units}",15,b==a?Muted:c,true);
            }
            float bonus=1+talents.Bonus(Talent.Engineer);
            Pair(0,"Урон",current.damage*bonus,next.damage*bonus);
            Pair(1,"Дальность",current.range,next.range," м");
            Pair(2,"Перезарядка",current.cooldown,next.cooldown," с");
            if(kind==0) Pair(3,"Радиус взрыва",current.effect,next.effect," м");
            if(kind==1) Pair(3,"Замедление",current.effect*100,next.effect*100,"%");
            if(kind==2) Pair(3,"Целей в цепи",current.effect,next.effect);
            Pair(4,"Урон/с по цели",PrimaryDps(current),PrimaryDps(next));
            if(last) Text(24,457,352,"Улучшения завершены",17,Mint,true);
            else if(match.gold<next.cost)
                Text(24,457,352,$"Цена {next.cost}   •   Не хватает {next.cost-match.gold} зол.",16,Coral,true);
            else if(Button(40,450,320,$"Улучшить   •   {next.cost} зол.") && Build(plot,kind,n)){PreviewRange();return;}
            if(Button(40,507,320,"Снять выбор")) ClearPlot();
        }

        void Results()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.015f,.05f,.64f));
            if(match.Endless){EndlessResults();return;}
            bool won=match.phase==Phase.Victory;
            bool rewarded=won && !testRun && !saveError;
            if(rewarded) GUI.matrix*=Matrix4x4.Translate(new Vector3(0,-62,0));
            if(stage!=null && !testRun && !saveError) LootSummary();
            DamageReport(rewarded?147:100);
            Frame(360,92,560,rewarded?650:514,won?Mint:Coral);
            string award=testRun?"Тестовый матч   •   Прогресс не сохранён":"Уровень героя не изменился";
            if(rewarded)
                award=HeroNames[owner]+"   •   Ур. "+previousLevel+(profile.Level>previousLevel?" → "+profile.Level:"")+
                    (awardedXP>0?"   •   +"+awardedXP+" опыта":"   •   Макс. уровень")+
                    (profile.Level==3 && previousLevel<3?"   •   Открыта ПКМ":"");
            Text(360,104,560,award,16,won?Gold:Muted,true);
            string victory=stage?.boss==true && rewarded?(stage.chapter==chapters.Length-1?"Кампания пройдена":"Глава завершена"):"Бастион защищён";
            Text(360,144,560,won?victory:"Ядро разрушено",32,won?Mint:Coral,true);
            int seconds=(int)match.seconds;
            Text(360,199,560,$"{stage?.title??MapNames[(int)map]}   •   Волна {match.wave+1} / {match.plans.Length}   •   {seconds/60:D2}:{seconds%60:D2}",17,Gold,true);
            void Stat(int row,string name,string value)
            {
                float y=250+row*34;
                if(row%2==0) Panel(394,y,492,34,Ocean);
                Text(411,y+2,306,name,16,Muted);
                Text(714,y+2,166,value,17,Paper,true);
            }
            Stat(0,"Уничтожено врагов",match.kills.ToString());
            Stat(1,"Суммарный урон",$"{match.dealt:0}");
            if(rewarded) Stat(2,"В казну деревни",$"+{receipt?.gold??VillageLedger.Reward(map)} золота");
            else Stat(2,"Уровень в этом бою",talents.Level.ToString());
            Stat(3,"Собрано душ",match.souls.ToString());
            TowerExpenses(out int construction,out int improvements);
            Stat(4,"Затраты на башни / улучшения",$"{construction} / {improvements}");
            Stat(5,"Построено башен / улучшений",$"{match.built} / {match.upgraded}");
            Stat(6,"Здоровье Ядра",$"{Mathf.CeilToInt(match.core.Value)} / {rules.coreHP}");
            var result=(newBest?"Новый рекорд   •   ":"Рекорд   •   ")+BestLabel(choice);
            if(stage!=null) result=testRun?"Тест без наград":!won?$"{MapNames[NextStage().chapter]}   •   Доступен уровень {NextStage().order}":
                receipt?.first==true?$"Первая победа   •   Включая +{stage.firstGold} золота":"Повторное прохождение";
            Text(360,489,560,result,14,Gold,true);
            if(rewarded)
            {
                var shade=rareColors[prize.rarity];
                string breakdown=profile.Max?profile.Progress:
                    $"Карта +{HeroProfile.BaseReward+50*(int)map}   •   Ядро +{HeroProfile.CoreBonus(match.core.Value/rules.coreHP)}   •   Башни +{HeroProfile.TowerBonus(match.built)}";
                if(stage!=null && !profile.Max) breakdown=$"Ядро {match.core.Value/rules.coreHP:P0}   •   Башен {match.built}";
                Text(395,519,325,breakdown,14,Paper);
                if(!profile.Max) Text(720,519,165,profile.Progress,15,Mint,true);
                Meter(395,550,490,profile.Max?1:(profile.experience%HeroProfile.Step)/(float)HeroProfile.Step,Mint);
                Frame(394,572,492,77,shade);
                LootIcon(prize,399,573,72);
                Text(481,576,392,lootNames[prize.hero,prize.slot]+"   •   "+rareNames[prize.rarity],17,shade);
                Text(481,607,395,HeroNames[prize.hero]+"   •   "+(awardedItem==null?prize.Trait:PowerText(awardedItem))+"   •   "+
                    (awardedItem?.pending==true?"Резерв":receipt?.stored==true || classicStored?"На складе":"×"+profiles[prize.hero].Copies(prize)),14,Paper);
                for(int i=0;i<5;i++)
                {
                    float t=Mathf.Repeat(i*.23f+Time.unscaledTime*.54f,1);
                    var glow=shade;glow.a=Mathf.Sin(t*Mathf.PI);
                    Diamond(406+i*14,640-62*t,5,glow);
                }
            }
            int buttonsY=rewarded?666:524;
            string action=stage==null?"Ещё раз":NextStage().chapter!=stage.chapter?MapNames[NextStage().chapter]:
                NextStage()==stage?"Пройти снова":$"К уровню {NextStage().order}";
            if(Button(394,buttonsY,238,action)) ContinueBattle();
            if(Button(648,buttonsY,238,"В деревню")) Load("MainMenu");
        }
    }
}

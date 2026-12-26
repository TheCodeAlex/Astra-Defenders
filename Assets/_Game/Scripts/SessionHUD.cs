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
        }

        void VitalityHUD()
        {
            Frame(22,18,264,88,Brass);
            Diamond(45,42,16,CoreColor);Diamond(45,42,9,Ocean);Diamond(45,42,4,CoreColor);
            Text(66,22,82,"ЯДРО",13,CoreColor);
            Text(154,21,126,$"{Mathf.CeilToInt(match.core.Value)} / {rules.coreHP}",15,Paper,true);
            Meter(66,50,201,match.core.Value/rules.coreHP,CoreColor,6);
            for(int i=1;i<4;i++) Panel(65+i*50.25f,50,2,6,Ink);
            Panel(37,76,16,5,Coral);Panel(43,70,5,17,Coral);
            Text(66,61,108,hp.Alive?HeroNames[owner]:"ВОЗРОЖДЕНИЕ",13,flash>0?Coral:Muted);
            Text(154,60,126,hp.Alive?$"{Mathf.CeilToInt(hp.Value)} / {MaxHp}":$"{revive:0.0} с",15,Paper,true);
            Meter(66,88,201,hp.Value/MaxHp,Coral);
            if(healUntil>Time.time || coreAlarm>Time.time)
            {
                bool alarm=coreAlarm>Time.time;
                Panel(22,112,264,32,Ink);
                Text(22,114,264,alarm?$"Ядро под ударом  •  {match.core.Value/rules.coreHP:P0}":$"+{lastHeal:0.#} здоровья",15,alarm?Coral:Mint,true);
            }
        }

        void ResourcesHUD()
        {
            Frame(1022,18,236,88,Brass);
            Diamond(1046,41,14,Gold); Diamond(1046,41,7,Brass);
            Text(1064,25,90,"ЗОЛОТО",13,Gold);
            Text(1156,22,92,match.gold.ToString(),18,Paper,true);
            Diamond(1046,70,12,Lilac); Diamond(1046,70,6,Ink);
            Text(1064,54,94,$"Ур. боя  {talents.Level}",14,Lilac);
            Text(1151,54,100,talents.Capped?"Макс.":$"{match.xp} / {talents.Cost}",14,Paper,true);
            Meter(1040,88,200,talents.Capped?1f:(float)match.xp/talents.Cost,Lilac);
            Compass();
        }

        void Controls()
        {
            if(Free) return;
            void Key(float x,float w,string key,string title,bool ready=true)
            {
                float keyWidth=key.Length>3?54:key.Length==1?28:41;
                Panel(x,660,w,37,Ink);
                Panel(x+5,665,keyWidth,27,ready?Ocean:Ink);
                Text(x+5,665,keyWidth,key,14,ready?Gold:Muted,true);
                Text(x+8+keyWidth,664,w-10-keyWidth,title,key=="ЛКМ"?14:15,ready?Paper:Muted,true);
            }
            Frame(274,651,732,55,Brass);
            Key(282,150,"WASD","Движение");
            Key(437,124,"ЛКМ",RangedHero?"Выстрел":"Взмах");
            CooldownBar(444,111,swing,AttackPeriod,RangedHero?school[1]:Gold);
            Key(566,152,"Shift",dash>0?$"{dash:0.0} с":"Рывок",dash<=0);
            CooldownBar(573,138,dash,rules.dashDelay,Mint);
            Key(723,135,"E","Стройка",hp.Alive);
            Key(863,135,"Esc","Пауза");
            if(match.phase==Phase.Waiting && match.wave==0)
            {
                Frame(458,558,364,42,Brass);
                Text(458,564,364,"[E]   Открыть карту строительства",17,Gold,true);
            }
            MasteryHUD();
            if(saveZoomAt>0)
            {
                Panel(1030,596,212,37,Ink);
                Text(1030,600,212,$"Камера   {prefs.zoom:0.#} м",15,Paper,true);
                Meter(1030,630,212,Mathf.InverseLerp(Preferences.Near,Preferences.Far,prefs.zoom),Mint,3);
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
                Text(120,y+6,115,names[k],18,c);
                Text(208,y+7,146,can?t.cost+" зол.":"Не хватает "+(t.cost-match.gold),15,can?Gold:Coral,true);
                float damage=t.damage*(1+talents.Bonus(Talent.Engineer));
                Text(120,y+39,236,$"{damage:0.#} урона   •   {t.range} м   •   {t.cooldown:0.##} с",14,Paper);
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
                float y=339+i*26;
                if(i%2==0) Panel(39,y,322,26,Ocean);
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
            if(last) Text(24,457,352,"Улучшения завершены",17,Mint,true);
            else if(match.gold<next.cost)
                Text(24,457,352,$"Цена {next.cost}   •   Не хватает {next.cost-match.gold} зол.",16,Coral,true);
            else if(Button(40,450,320,$"Улучшить   •   {next.cost} зол.") && Build(plot,kind,n)){PreviewRange();return;}
            if(Button(40,507,320,"Снять выбор")) ClearPlot();
        }

        void Results()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.015f,.05f,.64f));
            bool won=match.phase==Phase.Victory;
            bool rewarded=won && !testRun;
            if(rewarded) GUI.matrix*=Matrix4x4.Translate(new Vector3(0,-62,0));
            Frame(360,92,560,rewarded?650:514,won?Mint:Coral);
            string award=testRun?"Тестовый матч   •   Прогресс не сохранён":"Уровень героя не изменился";
            if(rewarded)
                award=HeroNames[owner]+"   •   Ур. "+previousLevel+(profile.Level>previousLevel?" → "+profile.Level:"")+
                    (awardedXP>0?"   •   +"+awardedXP+" опыта":"   •   Макс. уровень")+
                    (profile.Level==3 && previousLevel<3?"   •   Открыта ПКМ":"");
            Text(360,104,560,award,16,won?Gold:Muted,true);
            Text(360,144,560,won?"Бастион защищён":"Ядро разрушено",32,won?Mint:Coral,true);
            int seconds=(int)match.seconds;
            Text(360,199,560,$"{MapNames[(int)map]}   •   Волна {match.wave+1} / {match.plans.Length}   •   {seconds/60:D2}:{seconds%60:D2}",17,Gold,true);
            void Stat(int row,string name,string value)
            {
                float y=250+row*34;
                if(row%2==0) Panel(394,y,492,34,Ocean);
                Text(411,y+2,306,name,16,Muted);
                Text(714,y+2,166,value,17,Paper,true);
            }
            Stat(0,"Уничтожено врагов",match.kills.ToString());
            Stat(1,"Суммарный урон",$"{match.dealt:0}");
            Stat(2,"Уровень в этом бою",talents.Level.ToString());
            Stat(3,"Собрано душ",match.souls.ToString());
            Stat(4,"Заработано золота",match.earned.ToString());
            Stat(5,"Построено башен / улучшений",$"{match.built} / {match.upgraded}");
            Stat(6,"Здоровье Ядра",$"{Mathf.CeilToInt(match.core.Value)} / {rules.coreHP}");
            Text(360,489,560,(newBest?"Новый рекорд   •   ":"Рекорд   •   ")+BestLabel(choice),14,Gold,true);
            if(rewarded)
            {
                var shade=rareColors[prize.rarity];
                string breakdown=profile.Max?profile.Progress:
                    $"Победа +{HeroProfile.BaseReward}   •   Ядро +{HeroProfile.CoreBonus(match.core.Value/rules.coreHP)}   •   Башни +{HeroProfile.TowerBonus(match.built)}";
                Text(395,519,325,breakdown,14,Paper);
                if(!profile.Max) Text(720,519,165,profile.Progress,15,Mint,true);
                Meter(395,550,490,profile.Max?1:(profile.experience%HeroProfile.Step)/(float)HeroProfile.Step,Mint);
                Frame(394,572,492,77,shade);
                LootIcon(prize,399,573,72);
                Text(481,576,392,lootNames[prize.hero,prize.slot]+"   •   "+rareNames[prize.rarity],17,shade);
                Text(481,607,395,HeroNames[prize.hero]+"   •   "+prize.Trait+"   •   ×"+profiles[prize.hero].Copies(prize),14,Paper);
                for(int i=0;i<5;i++)
                {
                    float t=Mathf.Repeat(i*.23f+Time.unscaledTime*.54f,1);
                    var glow=shade;glow.a=Mathf.Sin(t*Mathf.PI);
                    Diamond(406+i*14,640-62*t,5,glow);
                }
            }
            int buttonsY=rewarded?666:524;
            if(Button(394,buttonsY,238,"Ещё раз")) Load("Arena_01");
            if(Button(648,buttonsY,238,"Выбор героя")) Load("MainMenu");
        }
    }
}

using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        StudyBook academy;
        int discipline,studySkill;
        bool basicLessons;
        bool AcademyOpen=>visiting==1 && !basicLessons && workshop<0 && !bagsOpen;
        float academyFlash=-10;
        Transform pageRune,staffLight;
        readonly Transform[] pageStars=new Transform[9];
        static readonly string[] MasterNotes={
            "Защита щита возрастает с 65% до 75%",
            "Замедление до 65%, на боссах вдвое слабее",
            "Четвёртый удар также восстанавливает здоровье",
            "В центре залпа, в секторе 30°, урон выше на 25%"};
        static readonly string[] schools={"Атака","Защита","Поддержка"};

        void OpenAcademy(int heroId)
        {
            if(!academy) academy=Resources.Load<StudyBook>("StudyBook");
            basicLessons=false;
            client=heroId;
            PickDiscipline(0);
        }

        void PickDiscipline(int group)
        {
            discipline=group;
            int id=profiles[client].equipped[group];
            PickStudy(id<0?2*group:id);
        }

        void PickStudy(int id)
        {
            studySkill=id;
            academyFlash=-10;
        }

        bool ChooseStudy()
        {
            if(!AcademyOpen || saveError || !Equip(client,studySkill)) return false;
            if(client==wallet.lastHero) outfitChanged=true;
            return true;
        }

        bool Learn(int expected)
        {
            if(!AcademyOpen || saveError || Time.unscaledTime-academyFlash<.8f) return false;
            var p=profiles[client];
            if(!p.study.Train(studySkill,expected,p,academy,wallet,Vault)) return false;
            SaveAccount();
            academyFlash=celebrated=Time.unscaledTime;
            sound.Play(Cue.Level);
            return true;
        }

        void AnimateAcademy(float time)
        {
            if(!AcademyOpen)
            {
                if(pageRune && pageRune.gameObject.activeSelf)
                {
                    pageRune.gameObject.SetActive(false);
                    staffLight.gameObject.SetActive(false);
                }
                return;
            }
            if(!pageRune)
            {
                pageRune=Symbol(transform,locals[1].position,.29f,2,4);
                staffLight=Symbol(transform,locals[1].position,.24f,2,1);
                for(int i=0;i<pageStars.Length;i++)
                    pageStars[i]=Symbol(pageRune,locals[1].position,.09f,i%3==0?4:1,1);
            }
            if(!pageRune.gameObject.activeSelf)
            {
                pageRune.gameObject.SetActive(true);
                staffLight.gameObject.SetActive(true);
            }
            float pulse=Mathf.Clamp01(1-(time-academyFlash)/1.15f);
            var bookPoint=offArms[1].TransformPoint(0,-.46f,-.21f);
            var gemPoint=mainArms[1].TransformPoint(.128f,.705f,-.079f);
            staffLight.SetPositionAndRotation(gemPoint,view.transform.rotation);
            staffLight.localScale=Vector3.one*(.31f+.03f*Mathf.Sin(time*3)+pulse*.43f);
            pageRune.SetPositionAndRotation(bookPoint+Vector3.up*(.28f+.04f*Mathf.Sin(time*2.7f)),
                view.transform.rotation*Quaternion.Euler(38,0,42*time));
            pageRune.localScale=Vector3.one*(.24f+.16f*pulse);
            for(int i=0;i<pageStars.Length;i++)
            {
                float phase=Mathf.Repeat(i*.618f+time*.56f,1);
                float a=i*2.4f+time;
                var p=bookPoint+new Vector3(Mathf.Cos(a)*.21f,.1f+phase*.54f,Mathf.Sin(a)*.18f);
                if(pulse>0)
                {
                    float k=Mathf.Clamp01(1.42f*(1-pulse)-i*.05f);
                    p=Vector3.Lerp(p,gemPoint,k)+Vector3.up*(.54f*Mathf.Sin(k*Mathf.PI));
                }
                pageStars[i].SetPositionAndRotation(p,view.transform.rotation);
                pageStars[i].localScale=Vector3.one*(.19f*Mathf.Sin(phase*Mathf.PI)+.14f*pulse);
            }
        }

        // Draw a rotating constellation with a different silhouette for each discipline.
        void StudySeal(float x,float y,float radius,int id,Color tint,float pulse)
        {
            if(Event.current.type!=EventType.Repaint) return;
            bool special=id==Studies.Ultimate;
            int group=special?3:HeroProfile.Group(id);
            int points=special?8:group==0?5:group==1?6:7;
            float clock=Time.unscaledTime;
            float spin=clock*.17f+id*1.1f;
            for(int j=0;j<5;j++)
            {
                var shade=tint;
                shade.a=.065f+pulse*.052f;
                Diamond(x,y,radius*(1.46f-j*.25f),shade);
            }
            Vector2 Point(int j,float r)
            {
                float a=spin+j*2*Mathf.PI/points;
                return new Vector2(x+Mathf.Sin(a)*r,y+Mathf.Cos(a)*r);
            }
            for(int i=0;i<points;i++)
            {
                var a=Point(i,radius);
                var b=Point(i+2,radius);
                var line=tint;
                line.a=.53f;
                var m=GUI.matrix;
                RotateUI(a.x,a.y,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
                Panel(a.x,a.y,Vector2.Distance(a,b),radius>30?1.7f:1,line);
                GUI.matrix=m;
                Diamond(a.x,a.y,radius*.123f,i%2==0?Paper:tint);
            }
            if(special) Emblem(client+1,x,y,radius*1.2f);
            else
            {
                Diamond(x,y,radius*.68f,tint);
                Diamond(x,y,radius*.55f,Ink);
                Diamond(x,y,radius*.33f,(id%2==0)?Gold:Mint);
            }
            if(radius<30 || pulse<=0) return;
            for(int i=0;i<24;i++)
            {
                float a=i*2.39f+.85f*pulse,r=radius*(.75f+(1-pulse)*(.72f+.08f*(i%4)));
                var c=i%2==0?Paper:Lilac;c.a=pulse;
                Diamond(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,3+6*pulse,c);
            }
        }

        void AcademyUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.03f,.014f,.1f,.16f));
            Frame(24,25,358,79,Lilac);
            Text(43,34,142,"Наставница",14,Lilac);
            Text(43,55,142,"Афелия",25,Paper);
            Treasury(188,40);
            Frame(400,25,854,124,Lilac);
            Text(420,46,375,"РАЗВИТИЕ УМЕНИЙ",25,Lilac);
            if(Button(813,39,230,"Базовые занятия")){basicLessons=true;celebrated=-10;return;}
            if(Button(1057,39,177,"Назад   Esc")){visiting=-1;return;}
            for(int i=0;i<4;i++)
            {
                float x=419+i*206;
                var tab=new Rect(x,97,197,40);
                Panel(x,97,197,40,client==i?new Color(.25f,.19f,.43f):Ocean);
                if(client==i) Panel(x,135,197,2,Lilac);
                Emblem(i+1,x+25,117,30);
                Text(x+43,102,150,HeroNames[i],16,client==i?Lilac:Paper);
                if(GUI.Button(tab,GUIContent.none,GUIStyle.none)){OpenAcademy(i);sound.Play(Cue.Tap);}
            }
            var p=profiles[client];
            Frame(24,526,358,168,Brass);
            Text(42,536,316,HeroNames[client]+"    •    Уровень "+p.Level,17,Gold);
            for(int group=0;group<3;group++)
            {
                int id=p.equipped[group],y=574+group*37;
                Text(42,y,104,schools[group],14,Muted);
                Text(152,y,169,id<0?"Не выбрано":SkillName(client,id),15,id<0?Muted:Paper);
                if(id>=0) Text(322,y,46,"+"+p.study.Rank(id),15,Mint,true);
            }
            Frame(400,163,319,531,Brass);
            for(int group=0;group<3;group++)
            {
                int x=412+group*99;
                var tab=new Rect(x,179,96,44);
                Panel(x,179,96,44,Ocean);
                bool on=studySkill!=Studies.Ultimate && discipline==group;
                if(on) Panel(x,221,96,2,Lilac);
                Text(x+3,187,90,schools[group],15,on?Lilac:Paper,true);
                if(GUI.Button(tab,GUIContent.none,GUIStyle.none)){PickDiscipline(group);sound.Play(Cue.Tap);}
            }
            for(int j=0;j<4;j++) StudyRow(p,2*discipline+j%2+j/2*6,238+j*84);
            Text(418,576,286,"УЛЬТИМАТИВНАЯ   •   ПКМ",13,Gold);
            StudyRow(p,Studies.Ultimate,605);
            StudyDetail(p,studySkill);
        }

        void StudyRow(HeroProfile p,int id,int y)
        {
            int required=Studies.Unlock(id);
            bool locked=p.Level<required,active=p.Has(id),chosen=studySkill==id;
            var box=new Rect(415,y,289,74);
            var tint=locked?Muted:id==Studies.Ultimate?Gold:active?Mint:Lilac;
            Frame(415,y,289,74,chosen?tint:Ocean);
            if(chosen || box.Contains(Event.current.mousePosition)) Panel(417,y+2,285,70,Ocean);
            if(chosen) Panel(416,y+1,3,72,tint);
            if(locked) Emblem(7,451,y+37,40);
            else StudySeal(451,y+37,24,id,tint,0);
            Text(489,y+9,202,SkillName(client,id),16,locked?Muted:Paper);
            Text(489,y+39,202,locked?"Уровень героя "+required:
                (active?"Выбрано":id==Studies.Ultimate?"Открыто":"Доступно")+"  •  +"+p.study.Rank(id),14,tint);
            if(GUI.Button(box,GUIContent.none,GUIStyle.none)){PickStudy(id);sound.Play(Cue.Tap);}
        }

        void StudyDetail(HeroProfile p,int id)
        {
            int rank=p.study.Rank(id),next=Mathf.Min(Studies.Limit,rank+1);
            bool special=id==Studies.Ultimate,full=rank==Studies.Limit,locked=p.Level<Studies.Unlock(id);
            bool selected=special || p.Has(id);
            int required=Studies.Required(id,next);
            float age=Time.unscaledTime-academyFlash;
            Color tint=special?Gold:Lilac;
            Frame(735,163,519,531,tint);
            StudySeal(822,241,59,id,tint,Mathf.Clamp01(1-age/1.1f));
            Text(908,177,319,special?"УЛЬТА   •   ПКМ":schools[discipline],14,tint);
            Text(906,207,323,SkillName(client,id),22,Paper);
            Text(907,250,124,"Ранг  +"+rank,16,tint);
            for(int j=0;j<3;j++)
            {
                float x=1061+68*j;
                if(j<2) Panel(x,263,68,2,j<rank?tint:Ocean);
                Diamond(x,264,22,j<rank?tint:Brass);
                Diamond(x,264,16,j<rank?Paper:Ink);
                if(j<rank) Diamond(x,264,9,tint);
            }
            Panel(757,303,475,1,Brass);
            Text(761,309,178,"Эффект",14,Muted);
            Text(937,309,140,"Сейчас",14,Paper,true);
            Text(1086,309,142,full?"Предел":"Ранг +"+next,14,Mint,true);
            int row=0;
            void Compare(string labelText,string from,string to)
            {
                int y=337+row++*26;
                if(row%2!=0) Panel(757,y,475,26,Ocean);
                Text(763,y,176,labelText,14,Muted);
                Text(937,y,140,from,15,Paper,true);
                Text(1086,y,142,full?"—":to,15,Mint,true);
            }
            if(special)
            {
                var a=p.Ultimate;
                var b=new Signature(p,next);
                Compare(client==2?"За удар":"Урон",$"×{a.power:0.##}",$"×{b.power:0.##}");
                Compare(client==3?"Дальность":"Радиус",$"{a.radius:0.#} м",$"{b.radius:0.#} м");
                if(client==3) Compare("Сектор",a.angle+"°",b.angle+"°");
                else if(client==2) Compare("Лечение за удар","+"+a.heal,"+"+b.heal);
                else if(client==0) Compare("Щит и лечение",$"{a.duration:0.#} с  +{a.heal}",$"{b.duration:0.#} с  +{b.heal}");
                else Compare("Замедление",$"{a.duration:0.#} с   {a.Slow(false)*100:0}%",$"{b.duration:0.#} с   {b.Slow(false)*100:0}%");
                Compare("Перезарядка",$"{a.delay:0.##} с",$"{b.delay:0.##} с");
                Text(756,444,477,"+3    •    "+MasterNotes[client],14,full?Gold:Lilac,true);
            }
            else
            {
                var a=new SkillBonus(id,rank);
                var b=new SkillBonus(id,next);
                void Effect(string title,int from,int to,string unit="%")
                {
                    if(from>0) Compare(title,from+unit,to+unit);
                }
                Effect("Бонус урона",a.damage,b.damage);
                Effect("Скорость атак",a.tempo,b.tempo);
                Effect("Здоровье",a.hp,b.hp," HP");
                Effect("Снижение урона",a.guard,b.guard);
                Effect("Скорость бега",a.speed,b.speed);
                Effect("Снижение отката",a.haste,b.haste);
                Text(760,408,468,selected?"Бонус активен":"Выберите умение для усиления",15,selected?Mint:Gold,true);
                Text(760,436,468,"При смене умения ранг сохраняется",14,Muted,true);
            }
            var cost=academy.Cost(id,rank);
            string hint=null;
            if(full)
            {
                Text(760,509,467,"Высший ранг",23,tint,true);
            }
            else
            {
                void Price(int i,string title,int have,int need,LootKind kind=LootKind.Gear)
                {
                    int x=757+i*160;
                    Frame(x,480,154,91,have>=need?Ocean:Coral);
                    if(kind==LootKind.Gear) Emblem(5,x+77,500,35);
                    else ResourceIcon(kind,x+57,480,40);
                    Text(x+4,518,146,title,13,Paper,true);
                    Text(x+4,541,146,have+" / "+need,15,have>=need?Mint:Coral,true);
                    if(new Rect(x,480,154,91).Contains(Event.current.mousePosition) ||
                        hint==null && have<need && selected && !locked && p.Level>=required)
                        hint=kind switch
                        {
                            LootKind.Gear=>"Золото   •   Победы в походах",
                            LootKind.Crystal=>"Кристалл   •   Элитные враги и боссы",
                            LootKind.Relic=>"Звезда Астры   •   Элитные враги и сундук главы",
                            LootKind.Flower=>"Звездоцвет   •   Вырастите звёздный цветок",
                            _=>title+"   •   Магический сад"
                        };
                }
                Price(0,"Золото",wallet.gold,cost.gold);
                Price(1,book.Get(cost.plant).title,Vault.Count(cost.plant,client),cost.herbs,cost.plant);
                Price(2,book.Get(cost.rare).title,Vault.Count(cost.rare,client),cost.gems,cost.rare);
            }
            string message=locked?"Откроется на уровне "+Studies.Unlock(id):age<1.6f?"Изучено   •   Ранг +"+rank:
                full?"Развитие завершено":"Требуется уровень героя "+required+"    •    Ваш "+p.Level;
            Text(754,582,478,hint??message,15,hint!=null || locked || !full && p.Level<required?Gold:Mint,true);
            if(!special && !locked && Button(757,625,147,selected?"Снять":"Выбрать")) ChooseStudy();
            string reason=saveError?"Запись отключена":locked?"Заблокировано":full?"Максимум":
                !selected?"Не выбрано":p.Level<required?"Нужен уровень "+required:
                !cost.CanPay(client,wallet,Vault)?"Не хватает ресурсов":age<.8f?"Изучено":null;
            float left=special || locked?757:918,width=1230-left;
            if(reason==null)
            {
                if(Primary(left,622,width,"Улучшить до +"+next)) Learn(rank);
            }
            else
            {
                Panel(left,623,width,52,Ocean);
                Text(left,634,width,reason,17,Muted,true);
            }
        }
    }
}

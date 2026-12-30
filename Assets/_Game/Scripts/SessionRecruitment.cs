using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        RecruitBook recruits;
        int recruitIndex;
        Recruit Candidate=>recruits.roster[recruitIndex];
        string HiredName=>(recruits.ById(wallet.contractId)??recruits.ById(0)).title;
        Transform recruitModel,recruitSeal,recruitHand;
        Animator recruitAnimator;
        readonly Transform[] insignia=new Transform[12];
        float lastDrill=-10,nextDrill,drillStart=-10;
        bool promotion,posing;

        void OpenRecruitment()
        {
            int index=wallet.contract?System.Array.FindIndex(recruits.roster,r=>r.id==wallet.contractId):0;
            lastDrill=-10;
            PreviewRecruit(Mathf.Max(0,index));
        }

        bool Enlist(bool train,int expected)
        {
            if(visiting!=3 || saveError) return false;
            if(train)
            {
                if(Time.unscaledTime-lastDrill<.75f || !recruits.Promote(wallet,profiles,Candidate.id,expected)) return false;
            }
            else if(!recruits.RecruitFor(wallet,profiles,Candidate.id)) return false;
            SaveAccount();
            promotion=train;
            celebrated=lastDrill=Time.unscaledTime;
            if(train) sound.Play(Cue.Level);
            PreviewRecruit(recruitIndex);
            return true;
        }

        void LeaveRecruitment()
        {
            ClearRecruitPreview();
            visiting=-1;
        }

        void ClearRecruitPreview()
        {
            if(!recruitModel) return;
            recruitModel.gameObject.SetActive(false);
            Destroy(recruitModel.gameObject);
            recruitModel=null;
        }

        void PreviewRecruit(int index)
        {
            ClearRecruitPreview();
            recruitIndex=index;
            var member=Candidate;
            var drake=locals[3];
            var rank=wallet.RecruitRank(member.id);
            recruitModel=Villager(member.Rig,drake.TransformPoint(1.53f,.04f,-.84f),drake.rotation*Quaternion.Euler(0,164,0));
            recruitModel.localScale*=member.role==CompanyRole.Frost?.84f:.9f;
            recruitModel.name="Recruit • "+member.title;
            recruitHand=forge.OutfitRecruit(recruitModel,member,rank,true);
            recruitAnimator=recruitModel.GetComponentInChildren<Animator>();
            recruitAnimator.SetBool("Move",false);
            recruitAnimator.CrossFadeInFixedTime("Idle",.08f,0,0);
            recruitSeal=Symbol(recruitModel,recruitModel.position+up*.047f,1.08f,member.Tint,4);
            for(int i=0;i<insignia.Length;i++)
                insignia[i]=Symbol(recruitModel,recruitModel.position,.1f,i%3==0?4:member.Tint,1);
            posing=false;
            nextDrill=Time.unscaledTime+(Time.unscaledTime-lastDrill<.1f?.04f:1.55f);
        }

        void AnimateRecruit(float time)
        {
            if(!recruitModel) return;
            var member=Candidate;
            float age=time-lastDrill;
            float flare=Mathf.Clamp01(1-age/1.3f);
            if(time>=nextDrill)
            {
                posing=true;
                drillStart=time;
                nextDrill=time+5;
                recruitAnimator.CrossFadeInFixedTime(age<1?"Salute":member.role switch
                    {CompanyRole.Frost=>"Cast",CompanyRole.Crossbow=>"Shoot",_=>"Guard"},.12f,0,0);
            }
            float t=time-drillStart;
            if(posing && t>1.12f)
            {
                posing=false;
                recruitAnimator.CrossFadeInFixedTime("Idle",.18f,0,0);
            }
            if(member.role==CompanyRole.Crossbow && posing && drillStart-lastDrill>1)
                AlignBow(recruitModel,recruitHand,t);
            var drake=locals[3];
            recruitModel.rotation=drake.rotation*Quaternion.Euler(0,163+Mathf.Sin(time*.95f)*12,0);
            recruitSeal.rotation=Quaternion.Euler(90,time*28,0);
            recruitSeal.localScale=one*(1.04f+.28f*flare);
            for(int i=0;i<insignia.Length;i++)
            {
                float phase=Mathf.Repeat(i*.618f+time*.34f-flare*.55f,1);
                var dir=Quaternion.Euler(0,time*57+i*112,0)*forward;
                var point=recruitModel.position+dir*(.82f+.23f*flare)+up*(phase*(1.75f+flare*.6f)+.08f);
                insignia[i].SetPositionAndRotation(point,view.transform.rotation);
                // Keep sparks below the face on the near side of the circle.
                float visibility=Dot(dir,view.transform.forward)<-.42f?Mathf.Clamp01((1.28f-point.y+recruitModel.position.y)*5):1;
                insignia[i].localScale=one*((.084f+.14f*flare)*Mathf.Sin(phase*Mathf.PI)*visibility);
            }
        }

        void RecruitmentUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.01f,.025f,.07f,.12f));
            Frame(24,25,507,79,Brass);
            Text(46,34,205,"Рекрутер",14,Gold);
            Text(46,54,205,"Дрейк",25,Paper);
            Treasury(335,40);
            Frame(548,25,706,79,Brass);
            Text(572,43,407,"ОТРЯД ДРЕЙКА",26,Gold);
            if(Button(1057,39,177,"Назад   Esc")){LeaveRecruitment();return;}
            int level=RecruitBook.BestLevel(profiles);
            int count=recruits.roster.Length;
            bool paged=count>3;
            int first=paged?Mathf.Clamp(recruitIndex-1,0,count-3):0;
            if(paged)
            {
                if(Button(548,154,54,"<")){PreviewRecruit((recruitIndex+count-1)%count);return;}
                if(Button(1200,154,54,">")){PreviewRecruit((recruitIndex+1)%count);return;}
            }
            for(int i=first;i<Mathf.Min(count,first+3);i++)
            {
                var m=recruits.roster[i];
                float w=paged?188:228,x=(paged?608:548)+(w+11)*(i-first);
                var box=new Rect(x,119,w,108);
                bool selected=i==recruitIndex,locked=m.tiers[0].level>level;
                bool hired=wallet.contract && wallet.contractId==m.id;
                Color edge=locked?Muted:tints[m.Tint];
                Frame(x,119,w,108,selected?edge:Brass);
                if(selected || box.Contains(Event.current.mousePosition)) Panel(x+2,121,w-4,104,Ocean);
                if(selected) Panel(x,224,w,3,edge);
                Emblem(locked?7:m.Rig+1,x+37,160,50);
                Text(x+72,128,w-80,m.title,20,edge);
                Text(x+72,160,w-80,m.job,14,Paper);
                Text(x,190,w,hired?"В отряде":locked?"С уровня "+m.tiers[0].level:
                    "Ранг +"+wallet.RecruitRank(m.id)+"   •   "+m.tiers[0].price+" зол.",14,hired?Mint:locked?Muted:Gold,true);
                if(GUI.Button(box,GUIContent.none,GUIStyle.none) && !selected)
                {
                    lastDrill=-10;
                    PreviewRecruit(i);
                    sound.Play(Cue.Tap);
                    return;
                }
            }

            var member=Candidate;
            int rank=wallet.RecruitRank(member.id);
            bool max=rank==RecruitBook.MaxRank;
            var color=tints[member.Tint];
            var entry=member.tiers[0];
            var now=member.tiers[rank];
            var next=member.tiers[max?rank:rank+1];
            float age=Time.unscaledTime-lastDrill;
            Frame(24,606,507,88,color);
            Text(40,615,475,member.title+"    •    "+member.job,21,color,true);
            Text(40,653,475,age<1.6f?(promotion?"Новый ранг   +"+rank:"Контракт заключён"):
                wallet.contract?"В поход идёт "+HiredName:"Выберите одного спутника на бой",15,age<1.6f?Mint:Paper,true);

            Frame(548,242,706,307,color);
            Text(573,254,412,member.technique,23,color);
            Text(572,295,655,member.description,16,Paper);
            for(int i=0;i<3;i++)
            {
                float x=1086+i*60;
                if(i<2) Panel(x,273,60,2,Brass);
                Diamond(x,274,19,i<rank?Gold:Brass);
                Diamond(x,274,12,i<rank?Paper:Ink);
                if(i==rank-1 && age<1.2f) Diamond(x,274,7+16*Mathf.Sin(age*2.6f),color);
            }
            Panel(572,333,657,1,Brass);
            Text(574,339,280,"Характеристики",14,Muted);
            Text(879,339,147,"Ранг +"+rank,14,Paper,true);
            Text(1047,339,181,max?"Максимум":"Ранг +"+(rank+1),14,Mint,true);
            void Stat(int row,string label,string a,string b)
            {
                int y=371+row*32;
                if(row%2==0) Panel(572,y,657,30,Ocean);
                Text(585,y,282,label,15,Paper);
                Text(879,y,147,a,15,Paper,true);
                Text(1047,y,181,max?"—":b,15,Mint,true);
            }
            Stat(0,"Урон",now.damage.ToString(),next.damage.ToString());
            Stat(1,"Дальность",$"{now.range:0.#} м",$"{next.range:0.#} м");
            Stat(2,"Интервал атак",$"{now.period:0.##} с",$"{next.period:0.##} с");
            if(member.role==CompanyRole.Frost) Stat(3,"Радиус и замедление",
                $"{now.radius:0.#} м   {now.slow:P0}",$"{next.radius:0.#} м   {next.slow:P0}");
            Text(573,507,653,"Учитывается лучший уровень героя   •   Сейчас "+level,14,Muted,true);
            void Offer(float x,bool train)
            {
                var data=train?next:entry;
                int fee=train?next.price:entry.price;
                string reason=saveError?"Сохранение недоступно":
                    !train && wallet.contract?(wallet.contractId==member.id?"Уже в отряде":"Место занято"):
                    train && max?"Высший ранг":
                    level<data.level?"Нужен уровень "+data.level:
                    wallet.gold<fee?"Не хватает "+(fee-wallet.gold)+" зол.":
                    train && age<.75f?"Обучение завершено":null;
                Frame(x,562,346,132,train?color:Brass);
                Text(x+10,569,326,train?"Обучение навсегда":"Найм на один бой",16,train?color:Gold,true);
                Text(x+10,596,326,train && max?"Все улучшения изучены":fee+" зол.   •   С уровня "+data.level,14,Paper,true);
                if(reason!=null)
                {
                    Panel(x+14,628,318,54,Ocean);
                    Text(x+14,639,318,reason,17,max && train || !train && wallet.contractId==member.id && wallet.contract?Mint:Muted,true);
                }
                else if(train)
                {
                    var box=new Rect(x+14,628,318,54);
                    Frame(box.x,628,318,54,color);
                    Panel(box.x+3,631,312,48,box.Contains(Event.current.mousePosition)?Paper:color);
                    Text(box.x,636,318,"Повысить до +"+(rank+1),21,Ink,true);
                    if(GUI.Button(box,GUIContent.none,GUIStyle.none)) Enlist(true,rank);
                }
                else if(Primary(x+14,628,318,"Нанять")) Enlist(false,rank);
            }
            Offer(548,false);
            Offer(908,true);
        }
    }
}
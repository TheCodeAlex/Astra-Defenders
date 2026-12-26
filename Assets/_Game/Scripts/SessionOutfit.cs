using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        Quaternion fittingPose;
        bool turning;
        float dragX;
        void SetWorkshop(int id)
        {
            if(workshop>=0) champions[workshop].transform.rotation=fittingPose;
            turning=false;
            PreviewPose(-1);
            workshop=id;
            if(id>=0) fittingPose=champions[id].transform.rotation;
        }

        void TurnHero(float degrees)
        {
            champions[workshop].transform.Rotate(Vector3.up,degrees,Space.World);
        }

        void InspectHero(float x)
        {
            var ev=Event.current;
            if(ev.button!=0) return;
            var area=new Rect(x-197,147,394,365);
            if(ev.type==EventType.MouseDown && area.Contains(ev.mousePosition))
            {
                turning=true;
                dragX=ev.mousePosition.x;
                ev.Use();
            }
            if(!turning) return;
            if(ev.type==EventType.MouseDrag)
            {
                TurnHero((dragX-ev.mousePosition.x)*.8f);
                dragX=ev.mousePosition.x;
                ev.Use();
            }
            if(ev.rawType==EventType.MouseUp || ev.type==EventType.MouseLeaveWindow) turning=false;
        }

        static readonly string[,] items={
            {"Клинок зари","Шпага ветра","Латы бастиона","Панцирь стража","Перо сокола","Печать солнца"},
            {"Посох кометы","Жезл бури","Мантия жизни","Плащ сумерек","Крыло феи","Звёздные часы"},
            {"Клык горы","Секира бури","Шкура медведя","Кираса предков","Коготь рыси","Руна ярости"},
            {"Глаз ястреба","Тетива ветра","Жилет охотника","Плащ разведки","След волка","Клык дракона"}
        };
        static readonly string[] traits={"+12% урона","+15% скорости атаки","+20 здоровья","−14% получаемого урона","+8% скорости бега","−20% отката ульты"};
        static readonly string[] slots={"ОРУЖИЕ","ДОСПЕХ","ТАЛИСМАН"};

        void ItemIcon(float x,float y,int slot,Color c)
        {
            Diamond(x,y,34,c);
            Diamond(x,y,30,Ink);
            var old=GUI.matrix;
            if(slot==0)
            {
                RotateUI(x,y,36);
                Panel(x-2,y-13,4,19,c);Diamond(x,y-13,3,c);
                if(workshop==1) {Diamond(x,y-9,9,c);Diamond(x,y-9,5,Ink);}
                else if(workshop==2)
                {
                    Panel(x-9,y-12,18,6,c);
                    Diamond(x-8,y-9,6,c);Diamond(x+8,y-9,6,c);
                }
                else if(workshop==3)
                {
                    Panel(x-10,y-6,20,3,c);
                    Panel(x-10,y-5,2,6,c);Panel(x+8,y-5,2,6,c);
                    Panel(x-10,y,20,1,c);
                }
                else Panel(x-8,y+5,16,3,c);
                Panel(x-1,y+7,2,7,c);
            }
            else if(slot==1)
            {
                Diamond(x,y+3,14,c);Panel(x-10,y-9,20,13,c);
                Panel(x-7,y-6,14,8,Ocean);Panel(x-1,y-6,2,14,c);
            }
            else
            {
                Diamond(x,y+1,15,c);Diamond(x,y+1,10,Ocean);
                Diamond(x,y+1,5,Paper);
                Panel(x-1,y-15,2,7,c);
            }
            GUI.matrix=old;
        }

        bool Equip(int id,int item)
        {
            if(!menu || !profiles[id].Toggle(item)) return false;
            forge.Refresh(id,profiles[id]);
            if(!isolated) profiles[id].Save(HeroProfile.Key(id));
            sound.Play(Cue.Gold);
            return true;
        }

        void OutfitArt()
        {
            var p=profiles[workshop];
            bool leftSide=workshop%2==0;
            float x=leftSide?607:31,l=leftSide?408:872;
            InspectHero(l);
            var c=leftSide?Gold:Mint;
            Frame(x,26,642,668,Brass);
            Text(x+26,45,380,"СНАРЯЖЕНИЕ",24,Paper);
            Text(x+409,51,214,"Один предмет в ячейке",14,Muted,true);
            Panel(x+26,92,590,1,Brass);
            for(int s=0;s<3;s++)
            {
                int current=p.equipped[s];
                float y=103+s*128;
                Text(x+28,y,558,slots[s],14,c);
                for(int j=0;j<2;j++)
                {
                    int id=2*s+j,required=HeroProfile.Required(id);
                    bool worn=current==id,locked=p.Level<required;
                    float a=x+26+300*j,b=y+30;
                    var box=new Rect(a,b,290,88);
                    bool over=!locked && box.Contains(Event.current.mousePosition);
                    Color tone=locked?Muted:worn?Mint:Gold;
                    Frame(a,b,290,88,over?Paper:worn?Mint:Brass);
                    if(worn || over) Panel(a+1,b+1,288,86,new Color(.17f,.51f,.53f,worn?.23f:.14f));
                    ItemIcon(a+36,b+43,s,tone);
                    Text(a+68,b+4,220,items[workshop,id],16,locked?Muted:Paper);
                    Text(a+68,b+31,220,traits[id],14,tone);
                    Text(a+68,b+56,205,locked?$"С уровня {required}":worn?(over?"Снять":"Надето"):"Надеть",13,tone);
                    if(!locked && GUI.Button(box,GUIContent.none,GUIStyle.none)) Equip(workshop,id);
                }
            }
            Panel(x+26,497,590,1,Brass);
            Text(x+26,508,590,"ПКМ   /   "+UltimateName(workshop)+"     •     "+(p.Unlocked?"Открыто":"Уровень 3 за две победы"),18,c);
            Text(x+26,546,590,UltimateInfo[workshop],15,Paper);
            Text(x+26,575,590,$"Перезарядка   {Cooldowns[workshop]*p.Recovery:0.#} с",14,Muted);
            Text(x+26,617,590,"Победа в 20 волнах даёт +1 уровень и +1% урона до ур. 10.",15,Gold);
            Text(x+26,646,590,"Души, уровни боя и карточки действуют только в текущем матче.",14,Muted);

            Frame(l-181,41,362,105,c);
            Text(l-181,50,362,HeroNames[workshop]+"   •   УРОВЕНЬ "+p.Level,21,c,true);
            for(int i=0;i<HeroProfile.LevelCap;i++)
                Panel(l-148+i*30,95,26,6,i<p.Level?c:Ocean);
            Text(l-171,106,342,$"Побед   {p.victories}    •    "+(p.Max?"Максимальный уровень":"Уровень за победу"),14,Paper,true);
            Frame(l-182,514,364,101,Brass);
            Text(l-178,519,356,$"Здоровье  {BaseHealth(workshop)+p.ExtraHP}    •    Урон  {rules.strike*Power(workshop)*p.Damage:0.#}",16,Paper,true);
            Text(l-178,549,356,$"Атак в секунду  {(1+p.Haste)/BaseDelay(workshop):0.00}    •    Бег  {rules.speed*(1+p.Speed):0.#} м/с",14,Paper,true);
            Text(l-178,578,356,$"Защита  {p.Guard*100:0}%    •    Вращение мышью с ЛКМ",14,turning?Gold:Muted,true);
            if(Button(l-182,634,170,"Назад")) {SetWorkshop(-1);return;}
            if(Button(l,634,182,"В бой")){choice=workshop;Load("Arena_01");}
        }
    }
}

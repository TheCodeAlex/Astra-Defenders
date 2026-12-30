using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        const int LabelLimit=3;
        struct ReactionNotice
        {
            public float born;
            public bool boss;
            public Reaction kind;
            public Vector3 point;
        }
        readonly ReactionNotice[] notices=new ReactionNotice[LabelLimit];
        static readonly string[] reactionTitles={"","Термический шок","Перегрузка","Раскол"};
        Color ReactionColor(Reaction kind)=>kind==Reaction.ThermalShock?Amber:kind==Reaction.Overload?Lilac:school[1];

        void NoteReaction(Foe foe,Reaction kind)
        {
            int earliest=0;
            for(int i=0;i<notices.Length;i++)
            {
                var old=notices[i];
                if(!foe.Boss && old.kind==kind && Time.time-old.born<.48f) return;
                if(old.kind==Reaction.None || old.born<notices[earliest].born) earliest=i;
            }
            notices[earliest]=new ReactionNotice{kind=kind,boss=foe.Boss,born=Time.time,point=foe.Pos+up*(foe.Boss?4.6f:foe.breed==Breed.Elite?3.5f:2.55f)};
        }

        int ReactionLabels(float scale)
        {
            int drawn=0;
            foreach(var note in notices)
            {
                float t=Time.time-note.born;
                if(t>=1 || note.kind==Reaction.None) continue;
                var screen=view.WorldToViewportPoint(note.point);
                if(screen.z<=0) continue;
                float x=640+(screen.x-.5f)*Screen.width/scale;
                float y=360+(.5f-screen.y)*Screen.height/scale-62-23*t;
                bool pinned=note.boss && king!=null;
                if(!pinned && (x<245 || x>1030 || y>520 || y<5)) continue;
                float width=note.kind==Reaction.ThermalShock?196:note.kind==Reaction.Overload?148:106;
                float top=king!=null && stage==null?183:match.Endless?116:96;
                if(pinned)
                {
                    x=stage!=null?950:640;
                    y=stage!=null?109:182;
                }
                else
                {
                    if(stage!=null && king!=null && x+width*.5f>823) top=140;
                    if(y<top-46) continue;
                    y=Mathf.Max(top,y);
                }
                var area=new Rect(x-width*.5f,y,width,25);
                for(int j=0;j<drawn;j++)
                    if(area.Overlaps(visibleHits[j])) {area.y=visibleHits[j].y-28;j=-1;}
                if(area.y<top && !pinned) continue;
                visibleHits[drawn++]=area;
                var tint=ReactionColor(note.kind);
                tint.a=Mathf.Clamp01(5*(1-t));
                Panel(area.x,area.y,width,24,new Color(.024f,.043f,.10f,.9f*tint.a));
                Panel(area.x,area.y+23,width*(1-t),2,tint);
                Diamond(area.x+9,area.y+12,6,tint);
                Diamond(area.xMax-9,area.y+12,6,tint);
                Text(area.x,area.y,width,reactionTitles[(int)note.kind],14,tint,true);
            }
            return drawn;
        }

        void StatusBadges(StatusEffectController state,float x,float y,bool boss)
        {
            var flags=state.Active;
            bool fire=(flags&ElementType.Fire)!=0;
            bool ice=(flags&ElementType.Ice)!=0;
            bool bolt=(flags&ElementType.Lightning)!=0;
            bool fracture=state.Fracture.Active;
            int n=(fire?1:0)+(ice?1:0)+(bolt?1:0)+(fracture?1:0);
            float step=boss?26:16;
            x-=(n-1)*step*.5f;
            void Badge(Talent talent,int kind,bool special)
            {
                float size=step-2;
                Panel(x-size*.5f,y-size*.5f,size,size,Ink);
                if(special)
                {
                    if(kind==1) Diamond(x,y,size*.84f,school[1]);
                    else
                    {
                        Diamond(x-2,y-2,size*.46f,Lilac);
                        Diamond(x+2,y+2,size*.46f,school[1]);
                    }
                }
                else Emblem(ModifierTile(talent),x,y,size);
                float left=kind==3?state.Fracture.remaining/ElementalReactionResolver.Duration:1;
                Panel(x-size*.5f,y+size*.5f-1,size*left,2,kind==3?Lilac:school[kind]);
                x+=step;
            }
            if(fire) Badge(Talent.Fire,0,false);
            if(ice) Badge(Talent.Ice,1,state.Frozen.Active);
            if(bolt) Badge(Talent.Spark,2,false);
            if(fracture) Badge(Talent.Ice,3,true);
        }

        void ReactionGuide()
        {
            Frame(926,185,304,390,Brass);
            Text(926,200,304,"РЕАКЦИИ СТИХИЙ",18,Gold,true);
            void Row(int index,Talent a,Talent b,string effect)
            {
                float y=241+index*84;
                Panel(937,y,282,76,HudGlass);
                Emblem(ModifierTile(a),961,y+23,31);
                Text(977,y+10,20,"+",16,Muted,true);
                Emblem(ModifierTile(b),1013,y+23,31);
                var color=ReactionColor((Reaction)(index+1));
                Text(1032,y+11,180,reactionTitles[index+1],15,color,true);
                Text(937,y+45,282,effect,14,Paper,true);
                Panel(938,y+75,280,1,color);
            }
            Row(0,Talent.Fire,Talent.Ice,$"+{ElementalReactionResolver.Shock.power*100:0}% урона по цели");
            Row(1,Talent.Fire,Talent.Spark,$"{ElementalReactionResolver.Blast.power*100:0}% урона в радиусе {ElementalReactionResolver.Radius} м");
            Row(2,Talent.Ice,Talent.Spark,$"−{ElementalReactionResolver.Break.power*100:0}% защиты на {ElementalReactionResolver.Duration} с");
            Text(926,503,304,"Сочетайте атаки героя и башен",13,Paper,true);
            Text(926,526,304,"Три удара льдом — заморозка",13,school[1],true);
            Text(926,548,304,"Боссы невосприимчивы к заморозке",12,Muted,true);
        }
    }
}
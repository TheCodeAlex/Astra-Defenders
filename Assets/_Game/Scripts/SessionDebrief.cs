using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        float resultsSince;
        void DamageReport(float top)
        {
            var values=match.totals;
            float total=values.Total;
            if(total<=0) return;
            float age=Time.unscaledTime-resultsSince;
            const float x=32,w=300;
            Frame(x,top,w,516,Brass);
            Text(x,top+13,w,"ИСТОЧНИКИ УРОНА",17,Gold,true);
            Panel(x+16,top+48,w-32,1,Brass);
            void Channel(int row,int tile,string name,float damage,Color tint)
            {
                float y=top+62+row*51;
                float share=damage/total;
                float t=Mathf.Clamp01((age-.066f*row)/.58f);
                float progress=1-(1-t)*(1-t)*(1-t);
                if(row%2==0) Panel(x+9,y-4,w-18,47,Ocean);
                if(tile>=0) Emblem(tile,x+31,y+16,30);
                else
                {
                    Diamond(x+31,y+16,20,Brass);
                    Diamond(x+31,y+16,16,Ink);
                    for(int i=0;i<3;i++)
                    {
                        float a=i*2.0944f+Time.unscaledTime*.62f;
                        Diamond(x+31+7*Mathf.Sin(a),y+16-7*Mathf.Cos(a),6,school[i]);
                    }
                }
                Text(x+57,y,110,name,14,tint);
                Text(x+164,y,68,$"{damage:0}",14,Paper,true);
                string percent=share>0 && share<.005f?"<1%":$"{share*100:0}%";
                Text(x+229,y,55,percent,14,tint,true);
                Panel(x+57,y+30,219,5,new Color(.12f,.21f,.31f));
                float fill=219*share*progress;
                if(fill<=0) return;
                Panel(x+57,y+30,fill,5,tint);
                Panel(x+56+fill,y+29,2,7,Paper);
                if(t<1 && fill>4) Diamond(x+57+fill,y+32,5,Paper);
            }
            Channel(0,owner+1,ally?"Отряд":HeroNames[owner],values.squad,Mint);
            for(int i=0;i<3;i++)
                Channel(i+1,11+i,names[i],values.towers[i],school[i]);
            Channel(4,-1,"Реакции",values.reactionDamage,Gold);
            Panel(x+16,top+321,w-32,1,Brass);
            Text(x,top+334,w,"СРАБАТЫВАНИЯ",15,Gold,true);
            for(int i=0;i<3;i++)
            {
                float y=top+373+30*i;
                Emblem(i==2?12:11,x+28,y+11,21);
                Emblem(i==0?12:13,x+51,y+11,21);
                Text(x+71,y,157,reactionTitles[i+1],14,Paper);
                Text(x+227,y,58,values.reactions[i].ToString(),15,ReactionColor((Reaction)(i+1)),true);
            }
            Panel(x+15,top+467,w-30,33,Ocean);
            Text(x+20,top+471,125,"Карты   "+(talents.Level-1),14,Mint,true);
            Text(x+145,top+471,136,"Гибели   "+values.deaths,14,values.deaths>0?Coral:Mint,true);
        }

        // Make comparisons on the same basis as tower targeting. No splash or chain jumps.
        float PrimaryDps(Tier tier)=>tier.damage*(1+talents.Bonus(Talent.Engineer))/tier.cooldown;

        void MarkPurchase(Plot plot,Vector2 point)
        {
            if(!spires.TryGetValue(plot,out var tower)) return;
            float t=(Time.time-tower.builtAt)/.76f;
            if(t<0 || t>=1) return;
            Color color=school[plot.kind];
            color.a=1-t*t;
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4+t*.65f;
                float radius=24+24*t;
                Diamond(point.x+radius*Mathf.Sin(angle),point.y+radius*Mathf.Cos(angle),7-4*t,color);
            }
        }

        void GateTip(int lane,float x,float y)
        {
            int k;
            string tip;
            if(remainingByBreed[lane,(int)Breed.Boss]>0)
                {k=2;tip="Лёд и молния для раскола";}
            else if(remainingByBreed[lane,(int)Breed.Armored]>0)
                {k=1;tip="Лёд и молния против брони";}
            else if(remainingByBreed[lane,(int)Breed.Runner]>0)
                {k=1;tip="Лёд задержит бегунов";}
            else if(remainingByBreed[lane,(int)Breed.Archer]>0)
                {k=2;tip="Молния достанет стрелков";}
            else {k=0;tip="Огонь по плотным группам";}
            Panel(x+7,y,218,31,Ocean);
            Emblem(11+k,x+24,y+15,21);
            Text(x+40,y+3,180,tip,13,school[k],true);
        }

        // Draw the shield on the side that absorbed the melee blow, without covering the camera.
        void GuardFlash(Vector3 origin)
        {
            if(planning) return;
            Vector3 normal=(origin-hero.position).normalized;
            if(normal.sqrMagnitude<.01f) normal=hero.forward;
            var across=Cross(up,normal);
            var centre=hero.position+normal*.57f+up*1.03f;
            var crown=centre+up*.48f;
            var tip=centre-up*.54f;
            var flare=centre+normal*.19f;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var edge=centre+across*(sign*.44f);
                Trail(new[]{crown,edge+up*.29f,edge-up*.14f,tip},4,.28f,.29f);
                Trail(new[]{edge+up*.15f,flare,tip},5,.19f,.17f);
            }
        }

        void PrismShard(Vector3 from,Vector3 to)
        {
            var end=to+up*.8f;
            var middle=Lerp(from+up,end,.52f)+up*.28f;
            Trail(new[]{from+up,middle,end},ElementColor(),.18f,.69f);
            if(planning || (hero.position-end).sqrMagnitude>20*20) return;
            var axis=view.transform.right*.24f;
            Trail(new[]{end+axis,end+up*.25f,end-axis,end-up*.25f,end+axis},2,.22f,.19f);
        }

        float lastArmorFlash=-1;
        void ArmorFlash(Foe target,Vector3 direction)
        {
            if(planning || Time.time-lastArmorFlash<.2f || (target.Pos-hero.position).sqrMagnitude>22*22) return;
            lastArmorFlash=Time.time;
            var center=target.Pos+up*1.1f-direction*.48f;
            var across=Cross(up,direction);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var off=across*sign;
                Trail(new[]{center+off*.60f-direction*.3f+up*.48f,center+off*.20f,center+off*.67f+direction*.19f-up*.23f},4,.24f,.32f);
            }
            Sparks(center,1,5,2.1f);
        }
    }
}
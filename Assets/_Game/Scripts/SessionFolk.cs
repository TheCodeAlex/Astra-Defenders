using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        Light watchLamp;
        Transform watchHalo;
        Citizen CreateCitizen(int id)
        {
            var c=new Citizen{id=id,phase=id*1.17f};
            c.root=new GameObject(FolkNames[id]+" • "+Jobs[id]).transform;
            c.root.SetParent(transform,false);
            c.root.localScale=one*(id==2?1.04f:id==3?.88f:.96f);
            int costume=id switch {6=>0,7=>5,8=>3,9=>4,10=>1,11=>0,_=>id};
            string key="Folk"+costume;
            Transform Part(Transform parent,string title,Vector3 socket)=>forge.Mount(parent,title,socket,Quaternion.identity).transform;
            c.coat=Part(c.root,key+"Body",up*.50f);
            c.head=Part(c.coat,(id<6?key:"Folk"+(id+1)%6)+"Face",up*.71f);
            c.arm=Part(c.coat,key+"Arm",up*.605f+right*.356f);
            c.other=Part(c.coat,key+"Arm",up*.605f+left*.356f);
            c.leg=Part(c.root,"FolkLeg",up*.50f+right*.144f);
            c.foot=Part(c.root,"FolkLeg",up*.50f+left*.144f);
            c.tool=Part(c.arm,key+"Tool",down*.486f);
            c.meal=Part(c.other,"FolkBread",down*.50f);
            if(id>=6)
            {
                c.root.localScale=one*(.84f+.053f*(id%5));
                var tint=new MaterialPropertyBlock();
                tint.SetColor("_BaseColor",id%3==0?new Color(.65f,1,.85f):id%3==1?new Color(1,.74f,.52f):new Color(.76f,.7f,1));
                c.coat.GetComponent<Renderer>().SetPropertyBlock(tint);
            }
            c.spark=Symbol(transform,Centre,.09f,id==3?5:4,1);
            if(id==2)
            {
                watchHalo=Symbol(c.tool,c.tool.TransformPoint(down*.24f),.68f,4,13);
                watchLamp=watchHalo.gameObject.AddComponent<Light>();
                watchLamp.type=LightType.Point;
                watchLamp.range=3.45f;
                watchLamp.color=new Color(1,.54f,.17f);
                watchLamp.shadows=LightShadows.None;
            }
            return c;
        }

        static void Pose(Transform limb,float x,float y,float z,float blend)
        {
            limb.localRotation=Quaternion.Slerp(limb.localRotation,Quaternion.Euler(x,y,z),blend);
        }

        void AnimateMarket(float dt)
        {
            if(people==null) return;
            foreach(var c in people)
            {
                bool asleep=c.action==DailyAction.Sleeping;
                bool work=c.action==DailyAction.Working,walk=c.action==DailyAction.Walking;
                bool eat=c.action==DailyAction.Eating,talk=c.action==DailyAction.Talking;
                bool rest=c.action==DailyAction.Resting;
                bool hidden=asleep || visiting>0 && (c.root.position-view.transform.position).sqrMagnitude<35;
                c.root.gameObject.SetActive(!hidden);
                c.spark.gameObject.SetActive(!hidden && work && activeQuality>0);
                if(hidden) continue;
                float t=Time.time+c.phase,breath=Mathf.Sin(t*2.7f),step=walk?Mathf.Sin(c.pace):0;
                float cycle=Mathf.Repeat(t*.51f,1);
                float strike=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.69f,cycle))-
                             Mathf.SmoothStep(0,1,Mathf.InverseLerp(.69f,.84f,cycle));
                float a=13+step*21,b=13-step*23,lean=rest?-8:0,turn=0;
                float head=4*breath;
                if(work)
                {
                    switch(c.id)
                    {
                        case 6: case 11: case 0: a=43+34*breath;lean=13+9*breath;break;
                        case 10: case 1: a=63+8*breath;b=58+19*breath;turn=14*breath;break;
                        case 2: a=27;head=6;turn=31*Mathf.Sin(t*1.32f);b+=108*strike;break;
                        case 8: case 3: a=41+18*breath;b=45+18*strike;lean=23+10*breath;break;
                        case 9: case 4: a=13+137*strike;lean=10-17*strike;b=29+38*strike;break;
                        case 7: case 5: a=50+14*breath;b=75+38*strike;turn=13*breath;break;
                    }
                    float life=Mathf.Repeat(cycle+.16f,1);
                    c.spark.SetPositionAndRotation(c.tool.position+up*(life*.64f)+left*.18f,view.transform.rotation);
                    c.spark.localScale=one*(.11f*Mathf.Sin(life*Mathf.PI));
                }
                if(talk){b=55+30*breath;a=34-24*breath;head=11*breath;}
                if(eat){b=77+54*strike;head=13-18*strike;}
                if(rest){a=26;b=28;head=17+4*breath;}
                c.tool.gameObject.SetActive(walk || work);
                if(c.id==2)
                {
                    watchHalo.gameObject.SetActive(dusk>.035f && activeQuality>0);
                    watchHalo.localScale=one*(dusk*(.72f+.056f*breath));
                    watchHalo.rotation=view.transform.rotation;
                    watchLamp.intensity=dusk*(3.25f+.26f*breath);
                }
                c.meal.gameObject.SetActive(eat);
                if(c.id==1 && walk) a=57+4*step;
                if(c.id==2 && walk) a=36+7*step;
                float blend=1-Mathf.Exp(-14*dt);
                c.coat.localPosition=up*(.502f+.012f*breath+(walk?.044f*Mathf.Abs(step):0));
                Pose(c.coat,-lean,turn,step*2.4f,blend);
                Pose(c.head,-head,Mathf.Sin(t*.9f)*11,-step*2,blend);
                Pose(c.arm,a,0,9,blend);
                Pose(c.other,b,eat?-29:0,eat?8:-9,blend);
                Pose(c.leg,-step*32,0,0,blend);
                Pose(c.foot,step*32,0,0,blend);
                c.leg.localPosition=right*.144f+up*(.5f+.09f*Mathf.Max(0,step));
                c.foot.localPosition=left*.144f+up*(.5f+.09f*Mathf.Max(0,-step));
                Pose(c.tool,c.id==4 && work?63:c.id==0 && work?124-a:-a+lean,0,-9,blend);
            }
        }
    }
}

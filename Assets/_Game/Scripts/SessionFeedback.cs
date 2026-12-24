using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        struct HitNumber
        {
            public Foe foe;
            public int serial;
            public Vector3 point;
            public float value,born;
            public string label;
        }
        readonly HitNumber[] hits=new HitNumber[14];
        int nextHit;

        void ShowDamage(Foe f,float value)
        {
            if(value<.5f || !hero || (f.Pos-hero.position).sqrMagnitude>22*22) return;
            for(int i=0;i<hits.Length;i++)
            {
                ref var recent=ref hits[i];
                if(recent.foe!=f || recent.serial!=f.serial || Time.time-recent.born>.18f) continue;
                recent.value+=value;
                recent.label=Mathf.RoundToInt(recent.value).ToString();
                return;
            }
            hits[nextHit]=new HitNumber{
                foe=f,serial=f.serial,born=Time.time,value=value,label=Mathf.RoundToInt(value).ToString(),
                point=f.Pos+up*(f.Boss?4.4f:f.breed==Breed.Elite?3.45f:f.Ranged?2.85f:2.33f)
            };
            nextHit=(nextHit+1)%hits.Length;
        }

        readonly Rect[] visibleHits=new Rect[14];
        void CombatFeedback(float scale)
        {
            if(Free || !hp.Alive || Event.current.type!=EventType.Repaint) return;
            int drawn=0;
            for(int i=0;i<hits.Length;i++)
            {
                ref var h=ref hits[(nextHit+i)%hits.Length];
                float t=(Time.time-h.born)/.71f;
                if(h.foe==null || t>=1) continue;
                var screen=view.WorldToViewportPoint(h.point);
                if(screen.z<=0) continue;
                float x=640+(screen.x-.5f)*Screen.width/scale;
                float y=360+(.5f-screen.y)*Screen.height/scale-19-49*t;
                var rect=new Rect(x-22,y,44,23);
                if(x<245 || x>1030 || y>565 || y<158) continue;
                bool overlaps=false;
                for(int j=0;j<drawn;j++) if(rect.Overlaps(visibleHits[j])) {overlaps=true;break;}
                if(overlaps) continue;
                visibleHits[drawn++]=rect;
                var c=h.value>=45?Gold:Paper;
                c.a=Mathf.Clamp01(4*(1-t));
                int size=(h.value>=45?21:16)+Mathf.RoundToInt(5*Mathf.Max(0,1-t*5));
                Text(x-32,y+2,66,h.label,size,new Color(.03f,.06f,.12f,c.a),true);
                Text(x-33,y,66,h.label,size,c,true);
            }
        }

        void CooldownBar(float x,float width,float remaining,float total,Color c)
        {
            float ready=Mathf.Clamp01(1-remaining/total);
            Panel(x,694,width,3,Ink);
            Panel(x,694,width*ready,3,c);
            if(remaining>0) Diamond(x+width*ready,695,5,Paper);
        }
    }
}

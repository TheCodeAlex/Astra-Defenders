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
            public bool critical;
            public string label;
            public Color Tint=>critical?new Color(1,.26f,.23f):value>=45?Gold:Paper;
            public void SetValue(float total)
            {
                value=total;
                label=Mathf.Max(1,Mathf.RoundToInt(total)).ToString()+(critical?"!":"");
            }
        }
        readonly HitNumber[] hits=new HitNumber[14];
        int nextHit;

        void ShowDamage(Foe f,float value,bool critical)
        {
            if(value<=0 || (!critical && value<.5f) || !hero ||
                (f.Pos-hero.position).sqrMagnitude>(critical?28*28:22*22)) return;
            for(int i=0;i<hits.Length;i++)
            {
                ref var recent=ref hits[i];
                if(recent.foe!=f || recent.serial!=f.serial || recent.critical!=critical ||
                   Time.time-recent.born>.18f) continue;
                recent.SetValue(recent.value+value);
                return;
            }
            hits[nextHit]=new HitNumber{
                foe=f,serial=f.serial,born=Time.time,critical=critical,
                point=f.Pos+up*(f.Boss?4.4f:f.breed==Breed.Elite?3.45f:f.Ranged?2.85f:2.33f)
            };
            hits[nextHit].SetValue(value);
            nextHit=(nextHit+1)%hits.Length;
        }

        readonly Rect[] visibleHits=new Rect[14];
        void CombatFeedback(float scale)
        {
            if(Free || !hp.Alive || Event.current.type!=EventType.Repaint) return;
            int drawn=0;
            // Reserve screen space for critical hits before placing normal or tower damage.
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<hits.Length;i++)
            {
                ref var h=ref hits[(nextHit+hits.Length-1-i)%hits.Length];
                if(h.foe==null || h.critical!=(pass==0)) continue;
                float t=(Time.time-h.born)/(h.critical?.86f:.71f);
                if(t>=1) continue;
                var screen=view.WorldToViewportPoint(h.point);
                if(screen.z<=0) continue;
                float x=640+(screen.x-.5f)*Screen.width/scale;
                float y=360+(.5f-screen.y)*Screen.height/scale-19-49*t;
                int size=(h.critical?25:h.value>=45?21:16)+Mathf.RoundToInt(5*Mathf.Max(0,1-t*5));
                float width=Mathf.Max(44,h.label.Length*size*.65f+6);
                var rect=new Rect(x-width/2,y,width,size+9);
                if(x<245 || x>1030 || y>565 || y<158) continue;
                bool placed=false;
                for(int step=0;step<3 && !placed;step++)
                {
                    rect.y=y-step*(size+10);
                    if(rect.y<150) break;
                    placed=true;
                    for(int j=0;j<drawn;j++) if(rect.Overlaps(visibleHits[j])) {placed=false;break;}
                }
                if(!placed) continue;
                visibleHits[drawn++]=rect;
                y=rect.y;
                var c=h.Tint;
                c.a=Mathf.Clamp01(4*(1-t));
                var shadow=new Color(.03f,.045f,.09f,c.a);
                if(h.critical)
                {
                    Text(x-51,y-1,100,h.label,size,shadow,true);
                    Text(x-51,y+1,100,h.label,size,shadow,true);
                    Text(x-49,y-1,100,h.label,size,shadow,true);
                }
                Text(x-49,y+2,100,h.label,size,shadow,true);
                Text(x-50,y,100,h.label,size,c,true);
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

using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    sealed partial class Grove
    {
        // Two shallow pools away from the roads. Matches the ellipses in Glade.
        static bool InPond(Vector3 p)
        {
            float sign=p.x>0?1:-1;
            return new Vector2((p.x-sign*16)/4.3f,(p.z-sign*13)/2.9f).sqrMagnitude<1;
        }

        void Crown(Vector3 p,float r,int k)
        {
            int start=v.Count;
            float turn=Range(0,60);
            Round(p,r*.24f,r,.58f*r,k,7,turn);
            Round(p+up*.58f*r,r,r*.79f,.74f*r,k+1,7,turn);
            Round(p+up*1.32f*r,r*.79f,r*.36f,.42f*r,k+2,7,turn);
            MarkLeaves(start);
        }

        void Orchard(int side)
        {
            int scheme=30+4*side;
            if(side%2==0)
            {
                for(int i=0;i<36;i++)
                {
                    if(i%9<3) continue;
                    var d=Rad(i*10);
                    var p=new Vector3(16+4.4f*d.x,0,13+2.94f*d.z);
                    Round(p,.19f+.065f*(i%4),.15f,.085f+.058f*(i%3),14+i%3,6,i*57);
                    if(i%3!=0) continue;
                    for(int j=0;j<5;j++)
                    {
                        var a=p-d*.32f+Rad(j*137)*.18f;
                        Round(a,.024f,.013f,.38f+.09f*j,9,4);
                        Round(a+up*(.38f+.09f*j),.045f,.036f,.16f,18,5);
                    }
                }
            }
            // Tall silhouettes stay beyond the playable square. Low shrubs frame the paths.
            for(int i=0;i<19;i++)
            {
                var p=new Vector3((i%2==0?1:-1)*Range(9,53),-.22f,Range(51,55));
                float height=Range(4,8);
                Round(p,.76f,.37f,height,12,7,23);
                Round(p,1.31f,.66f,1.3f,12,7);
                int shade=i%4==0?38:scheme;
                for(int j=0;j<4;j++)
                {
                    var q=p+Rad(j*120+15*i)*(j==3?0:height*.38f);
                    Crown(q+up*height*(j==3?.88f:.45f),height*Range(.40f,.61f),shade+(j==3?1:0));
                }
            }
            for(int n=0;n<28;n++)
            {
                var p=new Vector3(Range(8,47),.015f,Range(9,44));
                // At a low camera angle shrubs by the keep must stay below the hero's cape emblem.
                float scale=Range(.4f,.86f)*Mathf.Lerp(.44f,1,Mathf.InverseLerp(18,36,p.magnitude));
                if(InPond(basis*p)) p+=right*6;
                for(int j=0;j<3;j++)
                {
                    var q=p+Rad(j*120+n*17)*scale*.76f;
                    Crown(q+up*.085f,scale*Range(.59f,.94f),j==1&&n%4==0?scheme:38);
                }
                for(int j=0;j<7;j++)
                {
                    var q=p+Rad(Range(0,360))*Range(.9f,2);
                    Round(q,.028f,.018f,.27f,3,4);
                    Round(q+up*.27f,.04f,.13f,.10f,j%2==0?28:scheme+3,5);
                }
            }
            // Golden inlaid chevrons, moss and fallen leaves break up the road grid.
            for(int j=0;j<5;j++)
            {
                float z=8.5f+j*7;
                Block(new(0,.053f,z),.46f,.018f,.46f,14,45);
                Block(new(0,.072f,z),.29f,.015f,.29f,20,45);
                for(int s=-1;s<=1;s+=2)
                    Block(new(.61f*s,.054f,z+.22f),.69f,.018f,.094f,19,-s*28);
            }
            for(int j=0;j<132;j++)
            {
                var p=new Vector3((j%2==0?1:-1)*Range(2.23f,4.27f),.069f,Range(6,43));
                var a=Rad(Range(0,360))*Range(.06f,.19f);
                var b=Cross(up,a)*.57f;
                Quad(p+a,p+b+up*.034f,p-a,p-b,scheme+Pick(1,3));
            }
            for(int s=-1;s<=1;s+=2)
            {
                var q=new Vector3(s*4,0,43.72f);
                for(int j=0;j<5;j++)
                {
                    float h=Range(.36f,2.1f);
                    var ivy=q+right*s*(.37f+j*.14f)+up*(s<0?6.6f:5.15f);
                    for(float v=0;v<h;v+=.29f)
                        Round(ivy-down*v,.06f,Range(.15f,.31f),.41f,Pick(7,4),5);
                }
                for(int j=0;j<6;j++)
                    Crown(new Vector3(s*Range(6,14),-.25f,Range(42,44)),Range(.48f,1.05f),j%3==0?scheme:38);
            }
        }
    }
}

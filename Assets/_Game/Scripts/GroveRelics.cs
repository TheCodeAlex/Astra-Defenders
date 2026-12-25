using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    sealed partial class Grove
    {
        Mesh crownCoin,blade,bolt;

        public void Quarrel(Transform item)
        {
            if(!bolt)
            {
                basis=Quaternion.Euler(90,0,0);
                Round(down*.58f,.043f,.043f,1,12,8);
                Round(up*.38f,.135f,0,.37f,21,4,45);
                Round(up*.32f,.08f,.08f,.08f,20);
                for(int i=0;i<3;i++)
                {
                    var wing=Rad(i*120)*.16f;
                    var a=down*.6f;
                    Face(a,a+wing,a+up*.35f,20);
                    Face(a,a+up*.35f,a+wing,20);
                }
                bolt=Bake("Falcon bolt");
            }
            item.GetComponent<MeshFilter>().sharedMesh=bolt;
            item.GetComponent<Renderer>().sharedMaterial=paint;
            item.localScale=one;
            item.GetComponent<TrailRenderer>().startWidth=.11f;
            item.Find("Plume").gameObject.SetActive(false);
        }

        public void GoldPiece(Transform item)
        {
            if(!crownCoin)
            {
                for(int face=0;face<2;face++)
                {
                    basis=Quaternion.Euler(180*face,0,0);
                    Round(zero,.49f,.5f,.069f,19,16);
                    Round(up*.069f,.5f,.46f,.024f,20,16);
                    Round(up*.093f,.389f,.36f,.019f,19,16);
                    for(int i=0;i<8;i++)
                    {
                        float radius=i%2==0?.322f:.12f;
                        var a=Rad(i*45)*radius+up*.112f;
                        var b=Rad((i+1)*45)*(i%2==0?.12f:.322f)+up*.112f;
                        Face(up*.17f,a,b,i%2==0?28:20);
                    }
                }
                crownCoin=Bake("Dawn sovereign");
            }
            item.GetComponent<MeshFilter>().sharedMesh=crownCoin;
            item.GetComponent<Renderer>().sharedMaterial=paint;
            item.localScale=one*.69f;
        }

        public void SpectralBlade(Transform item)
        {
            if(!blade)
            {
                basis=Quaternion.identity;
                Round(down*.72f,.06f,.06f,.33f,13,7);
                Round(down*.75f,.085f,.11f,.1f,20,6);
                Block(down*.41f,.59f,.085f,.13f,19);
                Round(down*.36f,.148f,.115f,.84f,21,4);
                Round(up*.48f,.115f,0,.32f,28,4);
                Block(down*.45f,.13f,.19f,.19f,20);
                blade=Bake("Spectral blade");
            }
            item.GetComponent<MeshFilter>().sharedMesh=blade;
            item.GetComponent<Renderer>().sharedMaterial=paint;
            item.localScale=one;
            item.GetComponent<TrailRenderer>().startWidth=.14f;
            item.Find("Plume").gameObject.SetActive(false);
        }
    }
}

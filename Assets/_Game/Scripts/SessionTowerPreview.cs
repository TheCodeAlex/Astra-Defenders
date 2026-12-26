using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        // Photograph the fifteen real models together on the first frame of construction.
        // The extra camera and its models are discarded immediately after that frame.
        RenderTexture towerAtlas;
        Camera portraitCamera;
        int portraitFrame;

        void PrepareTowerAtlas()
        {
            if(portraitCamera || (towerAtlas && towerAtlas.IsCreated())) return;
            if(!towerAtlas) towerAtlas=new RenderTexture(960,576,24,RenderTextureFormat.ARGB32)
                {name="Tower portraits",filterMode=FilterMode.Bilinear};
            towerAtlas.Create();
            var stage=new GameObject("Tower portrait studio").transform;
            stage.SetParent(transform,false);
            stage.position=up*160;
            const float size=6.9f;
            for(int kind=0;kind<3;kind++)
            for(int level=1;level<=5;level++)
            {
                var model=forge.Tower(new Plot{kind=kind,level=level},stage).parent;
                model.localRotation=Quaternion.Euler(-12,23,0);
                model.localPosition=right*((level-3)*size)+up*((1-kind)*size-2.85f);
                foreach(var r in model.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Photograph(stage,towerAtlas,1.5f*size);
        }

        void Photograph(Transform stage,RenderTexture target,float halfHeight)
        {
            portraitCamera=new GameObject("Portrait camera").AddComponent<Camera>();
            portraitCamera.transform.SetParent(stage,false);
            portraitCamera.transform.localPosition=back*6;
            portraitCamera.clearFlags=CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor=new Color(.055f,.102f,.16f,0);
            portraitCamera.orthographic=true;
            portraitCamera.aspect=(float)target.width/target.height;
            portraitCamera.orthographicSize=halfHeight;
            portraitCamera.nearClipPlane=.1f;
            portraitCamera.farClipPlane=12;
            portraitCamera.targetTexture=target;
            portraitCamera.useOcclusionCulling=false;
            portraitFrame=Time.frameCount;
        }

        RenderTexture lootAtlas;
        void PrepareLootAtlas()
        {
            if(portraitCamera || (lootAtlas && lootAtlas.IsCreated())) return;
            if(!lootAtlas) lootAtlas=new RenderTexture(1152,512,24,RenderTextureFormat.ARGB32)
                {name="Victory spoils",filterMode=FilterMode.Bilinear};
            lootAtlas.Create();
            var stage=new GameObject("Reward studio").transform;
            stage.SetParent(transform,false);
            stage.position=up*160;
            for(int id=0;id<4;id++)
            for(int slot=0;slot<3;slot++)
            for(int quality=0;quality<3;quality++)
            {
                var item=new Spoil(id,slot,quality);
                var model=forge.PreviewLoot(stage,item);
                model.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var tr=model.transform;
                tr.localRotation=slot!=0?Quaternion.Euler(10,180,0):
                    id==3?Quaternion.Euler(-54,150,-23):Quaternion.Euler(0,175,35);
                var bounds=model.bounds;
                tr.localScale=one*(1.71f/Mathf.Max(bounds.size.x,bounds.size.y));
                var center=stage.position+right*((item.Index-4)*2)+up*((1.5f-id)*2);
                tr.position+=center-model.bounds.center;
            }
            Photograph(stage,lootAtlas,4);
        }

        void LootIcon(Spoil item,float x,float y,float size)
        {
            if(!lootAtlas) return;
            var uv=new Rect(item.Index/9f,(3-item.hero)/4f,1f/9,.25f);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),lootAtlas,uv,true);
        }

        void UpdatePortraits()
        {
            if(portraitCamera && portraitFrame<Time.frameCount)
            {
                portraitCamera.enabled=false;
                portraitCamera.targetTexture=null;
                Destroy(portraitCamera.transform.parent.gameObject);
                portraitCamera=null;
            }
            if(planning) PrepareTowerAtlas();
            if(workshop>=0 || (match.phase==Phase.Victory && !testRun)) PrepareLootAtlas();
        }

        void Portrait(float x,float y,float size,int kind,int level)
        {
            if(!towerAtlas) return;
            var uv=new Rect((level-1)/5f,(2-kind)/3f,.2f,1f/3);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),towerAtlas,uv,true);
        }
    }
}

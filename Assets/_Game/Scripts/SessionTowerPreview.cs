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
            portraitCamera=new GameObject("Tower portraits").AddComponent<Camera>();
            portraitCamera.transform.SetParent(stage,false);
            portraitCamera.transform.localPosition=back*6;
            portraitCamera.clearFlags=CameraClearFlags.SolidColor;
            portraitCamera.backgroundColor=new Color(.055f,.102f,.16f,0);
            portraitCamera.orthographic=true;
            portraitCamera.aspect=5f/3;
            portraitCamera.orthographicSize=1.5f*size;
            portraitCamera.nearClipPlane=.1f;
            portraitCamera.farClipPlane=12;
            portraitCamera.targetTexture=towerAtlas;
            portraitCamera.useOcclusionCulling=false;
            portraitFrame=Time.frameCount;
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
        }

        void Portrait(float x,float y,float size,int kind,int level)
        {
            if(!towerAtlas) return;
            var uv=new Rect((level-1)/5f,(2-kind)/3f,.2f,1f/3);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),towerAtlas,uv,true);
        }
    }
}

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
            portraitCamera=StudioCamera(stage,target,halfHeight);
            portraitFrame=Time.frameCount;
        }

        static Camera StudioCamera(Transform stage,RenderTexture target,float halfHeight)
        {
            var portraitCamera=new GameObject("Portrait camera").AddComponent<Camera>();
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
            return portraitCamera;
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

        // First fourteen cells contain the inventory. The last ten share a fixed
        // camera and hinge so the chest doesn't shift as the lid swings open.
        RenderTexture cacheAtlas;
        const int CacheCols=4, CacheRows=6, FirstChest=(int)LootKind.Gear;
        void PrepareCacheAtlas()
        {
            if(portraitCamera || (cacheAtlas && cacheAtlas.IsCreated())) return;
            if(!cacheAtlas) cacheAtlas=new RenderTexture(CacheCols*192,CacheRows*192,24,RenderTextureFormat.ARGB32)
                {name="Treasury portraits",filterMode=FilterMode.Bilinear};
            cacheAtlas.Create();
            var studio=new GameObject("Treasury studio").transform;
            studio.SetParent(transform,false);
            studio.position=up*160;
            for(int i=0;i<CacheCols*CacheRows;i++)
            {
                var cell=right*((i%CacheCols-1.5f)*2)+up*((2.5f-i/CacheCols)*2);
                if(i<FirstChest)
                {
                    var model=forge.Mount(studio,"Cache"+(LootKind)i,zero,Quaternion.Euler(13,165,0));
                    Surface(model,model.name);
                    var size=model.bounds.size;
                    model.transform.localScale=one*(1.76f/Mathf.Max(size.x,size.y));
                    model.transform.position+=studio.position+cell-model.bounds.center;
                    continue;
                }
                float lift=(i-FirstChest)/(float)(CacheCols*CacheRows-1-FirstChest);
                var chest=forge.Mount(studio,"CacheBase",cell+down*.65f,Quaternion.Euler(20,157,0),.54f);
                forge.Mount(chest.transform,"CacheLid",new Vector3(0,1.04f,-.7f),Quaternion.Euler(-102*lift,0,0));
            }
            foreach(var r in studio.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Photograph(studio,cacheAtlas,CacheRows);
        }

        void CacheIcon(int i,float x,float y,float size,float alpha=1)
        {
            if(!cacheAtlas || !cacheAtlas.IsCreated()) return;
            var uv=new Rect((i%CacheCols)/(float)CacheCols,(CacheRows-1-i/CacheCols)/(float)CacheRows,
                1f/CacheCols,1f/CacheRows);
            var color=GUI.color;
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),cacheAtlas,uv,true);
            GUI.color=color;
        }

        // Only the selected award needs a live camera. The list continues to use the atlases.
        LootAward selectedReward,displayedReward;
        Camera rewardCamera;
        Transform rewardPivot;
        RenderTexture rewardTarget;
        float rewardAngle;
        void CloseRewardPreview()
        {
            if(rewardCamera)
            {
                rewardCamera.enabled=false;
                rewardCamera.targetTexture=null;
                Destroy(rewardCamera.transform.parent.gameObject);
            }
            if(rewardTarget)
            {
                rewardTarget.Release();
                Destroy(rewardTarget);
            }
            rewardCamera=null;
            rewardTarget=null;
            selectedReward=displayedReward=null;
        }

        void UpdateRewardPreview()
        {
            if((!bagsOpen && !SmithOpen && (!treasury || revealed==null)) || selectedReward==null)
            {
                if(rewardCamera || selectedReward!=null) CloseRewardPreview();
                return;
            }
            if(!rewardCamera)
            {
                var stage=new GameObject("Reward turntable").transform;
                stage.SetParent(transform,false);
                stage.position=up*185;
                rewardTarget=new RenderTexture(384,384,24,RenderTextureFormat.ARGB32){name="Award detail"};
                rewardCamera=StudioCamera(stage,rewardTarget,1);
                rewardPivot=new GameObject("Pivot").transform;
                rewardPivot.SetParent(stage,false);
            }
            if(displayedReward!=selectedReward)
            {
                if(rewardPivot.childCount>0)
                {
                    var previous=rewardPivot.GetChild(0).gameObject;
                    previous.SetActive(false);
                    Destroy(previous);
                }
                var item=displayedReward=selectedReward;
                bool gear=item.kind==LootKind.Gear;
                var model=gear?forge.PreviewLoot(rewardPivot,item.Gear):
                    forge.Mount(rewardPivot,item.Key,zero,Quaternion.identity);
                Surface(model,item.Key);
                model.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var bounds=model.localBounds;
                var rotation=gear && item.slot==0 && item.hero==3?Quaternion.Euler(-54,0,0):Quaternion.identity;
                float scale=1.84f/bounds.size.magnitude;
                model.transform.localScale=one*scale;
                model.transform.SetLocalPositionAndRotation(-(rotation*bounds.center)*scale,rotation);
                rewardAngle=0;
            }
            rewardAngle+=Time.unscaledDeltaTime*32;
            rewardPivot.localRotation=Quaternion.Euler(12,bagsOpen || SmithOpen?174+31*Mathf.Sin(rewardAngle*.0349f):164+rewardAngle,0);
        }

        void UpdatePortraits()
        {
            UpdateRewardPreview();
            if(portraitCamera && portraitFrame<Time.frameCount)
            {
                portraitCamera.enabled=false;
                portraitCamera.targetTexture=null;
                Destroy(portraitCamera.transform.parent.gameObject);
                portraitCamera=null;
            }
            if(planning) PrepareTowerAtlas();
            if(yardOpen){PrepareYardAtlas();PrepareCacheAtlas();}
            if(gardenOpen || bagsOpen || treasury || SmithOpen || AcademyOpen || visiting==4 || visiting==5) PrepareFloraAtlas();
            if(bagsOpen || treasury || SmithOpen || AcademyOpen || visiting==4 || visiting==5 || (stage!=null && !testRun && (match.phase==Phase.Victory || match.phase==Phase.Defeat))) PrepareCacheAtlas();
            if(bagsOpen || workshop>=0 || treasury || SmithOpen || (match.phase==Phase.Victory && !testRun)) PrepareLootAtlas();
        }

        void Portrait(float x,float y,float size,int kind,int level)
        {
            if(!towerAtlas) return;
            var uv=new Rect((level-1)/5f,(2-kind)/3f,.2f,1f/3);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),towerAtlas,uv,true);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        bool yardOpen,hasLot,demolish,confirmExpansion;
        int editing=-1,yardPage;
        string yardReason,yardNote;
        readonly System.Collections.Generic.List<Vector2> yardMarks=new();

        // Suggestions use the coarse metre grid. Pointer and keys also accept half steps.
        // The costly NavMesh reachability check runs once, before payment.
        void MarkGround()
        {
            yardMarks.Clear();
            var sample=proposed;
            for(int z=-18;z<=17;z++)
            for(int x=1-VillageLayout.HalfWidth;x<VillageLayout.HalfWidth;x++)
            {
                sample.x=x*2;sample.z=z*2;
                if(CheckLot(sample,editing)==null) yardMarks.Add(GridToUI(sample.Centre));
            }
        }
        Lot proposed;
        MeshRenderer ghost;
        RenderTexture yardAtlas;
        const float YardAngle=73;
        const float YardUnit=312f/VillageLayout.HalfWidth;
        const int YardLimit=VillageLayout.HalfWidth*2;
        const float YardOffset=-2.3f;
        static readonly float YardDepth=YardUnit*Mathf.Sin(YardAngle*Mathf.Deg2Rad);

        void OpenYard()
        {
            if(yardOpen || !inVillage || visiting>=0 || choosingHero || bagsOpen || saveError) return;
            yardOpen=true;
            yardNote=null;
            view.orthographic=true;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            view.orthographicSize=.5f*Screen.height/(scale*YardUnit);
            var rot=Quaternion.Euler(YardAngle,0,0);
            view.transform.SetPositionAndRotation(Centre+forward*YardOffset-rot*forward*40,rot);
            view.nearClipPlane=.1f;
            LightVillage();
            foreach(var art in scenery) art.forceRenderingOff=false;
            gateRenderer.sharedMaterial=gateStone;
            gateLight.gameObject.SetActive(true);
            mill.gameObject.SetActive(true);
            UpdateTownLights();
            PrepareYardAtlas();
            sound.Play(Cue.Tap);
        }

        void ClearDraft()
        {
            if(ghost){ghost.gameObject.SetActive(false);Destroy(ghost.gameObject);}
            ghost=null;
            if(editing>=0 && editing<lotArt.Count) lotArt[editing].gameObject.SetActive(true);
            editing=-1;
            hasLot=demolish=confirmExpansion=false;
            yardReason=yardNote=null;
        }

        void CloseYard()
        {
            ClearDraft();
            yardOpen=false;
            view.orthographic=false;
            LightVillage();
            VillageCamera();
        }

        void SelectLot(YardKind kind,int index=-1)
        {
            ClearDraft();
            editing=kind==YardKind.Store?0:index;
            hasLot=true;
            if(editing>=0)
            {
                proposed=Lots[editing];
                lotArt[editing].gameObject.SetActive(false);
            }
            else proposed=new Lot{kind=kind,x=-12,z=0};
            PreviewLot();
        }

        void PreviewLot()
        {
            if(ghost)
            {
                ghost.gameObject.SetActive(false);
                Destroy(ghost.gameObject);
            }
            ghost=LotArt(proposed);
            ghost.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            MarkGround();
            yardReason=CheckLot(proposed,editing);
        }

        void ShiftLot(int x,int z)
        {
            if(!hasLot || demolish || confirmExpansion) return;
            bool dock=proposed.Original;
            proposed.x=x;
            proposed.z=z;
            // -31 is the persisted sentinel used by pre-expansion saves.
            if(proposed.kind==YardKind.Store && (z< -37 && Mathf.Abs(x)<=6 || x==0 && z==Lot.South.z))
                proposed=Lot.South;
            if(dock!=proposed.Original) PreviewLot();
            else
            {
                if(!proposed.Original) ghost.transform.position=InTown(proposed.Centre);
                yardReason=CheckLot(proposed,editing);
            }
        }

        void RotateLot()
        {
            if(!hasLot || demolish || confirmExpansion || proposed.Original) return;
            proposed.turn=(proposed.turn+1)%4;
            ghost.transform.localRotation=proposed.Rotation;
            MarkGround();
            yardReason=CheckLot(proposed,editing);
        }

        void YardTick(Keyboard key)
        {
            if(key==null) return;
            if(key.bKey.wasPressedThisFrame){CloseYard();return;}
            if(key.escapeKey.wasPressedThisFrame || Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                if(demolish || confirmExpansion) demolish=confirmExpansion=false;
                else if(hasLot) ClearDraft();
                else CloseYard();
                return;
            }
            if(!hasLot || demolish || confirmExpansion) return;
            if(key.rKey.wasPressedThisFrame) RotateLot();
            int x=key.rightArrowKey.wasPressedThisFrame?1:key.leftArrowKey.wasPressedThisFrame?-1:0;
            int y=key.upArrowKey.wasPressedThisFrame?1:key.downArrowKey.wasPressedThisFrame?-1:0;
            if(x!=0 || y!=0) ShiftLot(Mathf.Clamp(proposed.x+x,-YardLimit,YardLimit),Mathf.Clamp(proposed.z+y,-38,35));
            if(key.enterKey.wasPressedThisFrame) CommitYard();
        }

        static Vector2 GridToUI(Vector2 p)=>new(640+p.x*YardUnit,360-(p.y-YardOffset)*YardDepth);
        static Vector2 UIToGrid(Vector2 p)=>new((p.x-640)/YardUnit,YardOffset+(360-p.y)/YardDepth);
        static Rect GridBox(Rect b)
        {
            var p=GridToUI(new Vector2(b.xMin,b.yMax));
            return new Rect(p.x,p.y,b.width*YardUnit,b.height*YardDepth);
        }

        void YardPointer(Event e)
        {
            if(demolish || confirmExpansion || e.button!=0 ||
               (e.type!=EventType.MouseDown && e.type!=EventType.MouseDrag) ||
               !new Rect(313,74,654,601).Contains(e.mousePosition)) return;
            var p=UIToGrid(e.mousePosition);
            if(hasLot)
                ShiftLot(Mathf.Clamp(Mathf.RoundToInt(p.x*2),-YardLimit,YardLimit),Mathf.Clamp(Mathf.RoundToInt(p.y*2),-46,35));
            else if(e.type==EventType.MouseDown)
            {
                float best=float.MaxValue;
                int index=-1;
                for(int i=0;i<Lots.Count;i++)
                {
                    float d=DistanceToLot(Lots[i].Bounds(blueprints),p);
                    if(Lots[i].Original && p.y< -19 && Mathf.Abs(p.x)<3.5f) d=0;
                    if(d>.32f || d>=best) continue;
                    best=d;index=i;
                }
                if(index>=0) SelectLot(Lots[index].kind,index);
                else yardNote="Выберите объект в каталоге";
            }
            e.Use();
        }

        void PrepareYardAtlas()
        {
            if(portraitCamera || yardAtlas && yardAtlas.IsCreated()) return;
            if(!yardAtlas) yardAtlas=new RenderTexture(640,640,24,RenderTextureFormat.ARGB32)
                {name="Village catalog",filterMode=FilterMode.Bilinear};
            yardAtlas.Create();
            var studio=new GameObject("Village catalog studio").transform;
            studio.SetParent(transform,false);
            studio.position=up*160;
            foreach(var plan in blueprints.plans)
            {
                int i=(int)plan.kind;
                var r=forge.Mount(studio,"Yard"+plan.kind,zero,Quaternion.Euler(-22,-29,0));
                var size=r.bounds.size;
                r.transform.localScale=one*(1.84f/Mathf.Max(size.x,size.y));
                r.transform.position+=studio.position+new Vector3(i%4*2-3,3-i/4*2,0)-r.bounds.center;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Photograph(studio,yardAtlas,4);
        }
    }
}

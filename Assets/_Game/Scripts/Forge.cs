using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    // The Blender meshes encode the palette column in UV.x. No material instances per actor.
    sealed class Forge : MonoBehaviour
    {
        static readonly string[] Helms={"SunCrest","MoonCrest","HornCrest","HawkCrest"};
        static readonly string[] Coats={"LionPlate","StarMantle","BearHide","ForestCoat"};
        static readonly string[] Weapons={"DawnBlade","CometStaff","MountainFang","HawkBow"};
        static readonly string[] Alternatives={"DawnRapier","StormRod","TempestAxe","WindBow"};
        static readonly string[] Shrines={"OakShrine","IceShrine","ForgeShrine"};
        readonly Dictionary<string,Mesh> meshes=new();
        readonly List<Texture2D> textures=new();
        // Original, gold and silver, followed by one livery per company role.
        readonly Material[] finishes=new Material[6];
        readonly MeshRenderer[] arms=new MeshRenderer[4],coats=new MeshRenderer[4],pins=new MeshRenderer[4];
        readonly MeshRenderer[] plates=new MeshRenderer[4];
        static readonly string[] Bases={"InfernoKiln","GlacierLotus","ThunderCoil"};
        static readonly string[] Crowns={"Sunfire","FrostHeart","StormWheel"};
        static readonly string[,] Additions={
            {"KilnVents","TriplePyre","CinderHorns","SolarDiadem"},
            {"FrostLeaves","SnowHex","RimeSpears","PolarStar"},
            {"Capacitors","InductionLoops","ArcPylons","StormDynamo"}
        };
        readonly Material[] radiance=new Material[5];

        public Transform Tower(Plot plot,Transform parent=null)
        {
            var shell=Mount(parent?parent:transform,Bases[plot.kind],plot.position,Quaternion.identity);
            var crown=Mount(shell.transform,Crowns[plot.kind],up*3.46f,Quaternion.identity);
            for(int rank=2;rank<=plot.level;rank++) Upgrade(crown.transform,plot.kind,rank);
            return crown.transform;
        }

        public Transform Upgrade(Transform crown,int kind,int rank)
        {
            var addition=Mount(crown.parent,Additions[kind,rank-2],zero,Quaternion.identity);
            if(!radiance[rank-1])
            {
                var mat=radiance[rank-1]=new Material(finishes[0]){name="Tower radiance "+rank};
                mat.SetColor("_EmissionColor",Color.white*(.46f+.10f*(rank*rank-1)));
            }
            crown.GetComponent<Renderer>().sharedMaterial=radiance[rank-1];
            crown.localScale=one*(1+.048f*(rank-1));
            addition.sharedMaterial=radiance[rank-1];
            return addition.transform;
        }

        public Transform Crossbow=>arms[3].transform;

        void Awake()
        {
            string[] palette=Resources.Load<TextAsset>("Forge/Palette").text.Trim().Split(' ');
            for(int i=0;i<finishes.Length;i++)
            {
                var albedo=new Texture2D(32,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                var glow=new Texture2D(32,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                textures.Add(albedo);textures.Add(glow);
                for(int j=0;j<palette.Length;j++)
                {
                    // Recolour cloth and trim only. Player equipment keeps the original palette.
                    int column=j;
                    if(i>=3 && j>=9 && j<=11) column=(i==3?15:i==4?12:5)+j-9;
                    if(i==4 && j>=18 && j<=20) column=12+j-18;
                    if(!ColorUtility.TryParseHtmlString("#"+palette[column],out var c)) throw new FormatException("Forge palette");
                    if(i==1 && j>=5 && j<=8) c=Color.Lerp(c,new Color(1,.74f,.25f),.32f);
                    if((i==2 || i==4) && j>=5 && j<=8) c=Color.Lerp(new Color(.18f,.31f,.58f),new Color(.78f,1,1),(j-5)/3f);
                    albedo.SetPixel(j,0,c);
                    bool lit=j is 11 or 14 or 17 or 20 or 28 or 29 || (i>0 && j==8);
                    glow.SetPixel(j,0,lit?c:Color.black);
                }
                albedo.Apply(false,true);glow.Apply(false,true);
                var mat=finishes[i]=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.name="Astra forge "+i;
                mat.SetTexture("_BaseMap",albedo);
                mat.SetFloat("_Metallic",i==0?.08f:.26f);
                mat.SetFloat("_Smoothness",i==0?.21f:.42f);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap",glow);
                mat.SetColor("_EmissionColor",Color.white*(i==0?.46f:1.2f));
                mat.enableInstancing=true;
            }
        }

        Mesh Model(string key)
        {
            if(meshes.TryGetValue(key,out var result)) return result;
            var source=Resources.Load<GameObject>("Forge/"+key);
            if(!source) throw new InvalidOperationException("Missing Forge/"+key);
            return meshes[key]=source.GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        public MeshRenderer Mount(Transform anchor,string key,Vector3 position,Quaternion rotation,float scale=1)
        {
            var obj=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(anchor,false);
            obj.transform.SetLocalPositionAndRotation(position,rotation);
            obj.transform.localScale=one*scale;
            obj.GetComponent<MeshFilter>().sharedMesh=Model(key);
            var r=obj.GetComponent<MeshRenderer>();
            r.sharedMaterial=finishes[0];
            return r;
        }

        // A recruit can share a rig with the player. Never write into the player's equipment sockets.
        public Transform OutfitRecruit(Transform actor,Recruit recruit,int rank,bool preview)
        {
            int rig=recruit.Rig;
            var bones=actor.GetComponentsInChildren<Transform>(true);
            Transform Find(string name)=>Array.Find(bones,b=>b.name==name);
            var hand=Find("handslot.r");
            var chest=Find("chest");
            var head=Find("head");
            foreach(var r in hand.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            foreach(var r in actor.GetComponentsInChildren<MeshRenderer>(true))
                if((r.transform.parent==chest || r.transform.parent==head) && Array.IndexOf(finishes,r.sharedMaterial)>=0)
                    r.enabled=false;
            var metal=finishes[3+(int)recruit.role];
            void Part(Transform anchor,string key)=>Mount(anchor,key,zero,Quaternion.identity).sharedMaterial=metal;
            Part(head,Helms[rig]);
            Part(chest,Coats[rig]);
            Part(chest,rank==0?"Clasp"+rig:rig==1?"StarCharm":"SwiftCharm");
            if(rank>=2 || rig==0) Part(chest,rank>=2?"Aegis":"Lamellar");
            var pose=!preview?Quaternion.identity:rig==3?Quaternion.Euler(-22,-18,0):Quaternion.Euler(30,0,-34);
            var arm=Mount(hand,rank>=3?Alternatives[rig]:Weapons[rig],zero,pose);
            arm.sharedMaterial=metal;
            return arm.transform;
        }

        public void Dress(Transform actor,int id,HeroProfile profile,bool preview)
        {
            var bones=actor.GetComponentsInChildren<Transform>(true);
            Transform Anchor(string socket)=>Array.Find(bones,b=>b.name==socket);
            var hand=Anchor("handslot.r");
            var chest=Anchor("chest");
            var head=Anchor("head");
            if(!hand || !chest || !head) throw new InvalidOperationException("Incomplete rig: "+actor.name);
            foreach(var r in hand.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            Mount(head,Helms[id],zero,Quaternion.identity);
            coats[id]=Mount(chest,Coats[id],zero,Quaternion.identity);
            plates[id]=Mount(chest,"Lamellar",zero,Quaternion.identity);
            pins[id]=Mount(chest,"Clasp"+id,zero,Quaternion.identity);
            // The crossbow points down local Z. Other weapons extend along local Y.
            var display=!preview?Quaternion.identity:id switch
            {
                0=>Quaternion.Euler(30,0,-20),
                1=>Quaternion.Euler(30,0,-49),
                2=>Quaternion.Euler(21,0,-24),
                _=>Quaternion.Euler(-22,-18,0)
            };
            arms[id]=Mount(hand,Weapons[id],zero,display);
            if(id==1)
            {
                var grip=arms[id].gameObject.AddComponent<StaffGrip>();
                grip.actor=actor;
                grip.head=head;
                grip.preview=preview;
            }
            Refresh(id,profile);
        }

        Material Finish(Spoil item)=>finishes[item.rarity==0?0:item.rarity==1?2:1];
        public void DisplayAward(MeshRenderer r,LootAward item)
        {
            r.GetComponent<MeshFilter>().sharedMesh=Model(item.Key);
            r.sharedMaterial=item.IsGear?Finish(item.Gear):finishes[0];
        }

        public MeshRenderer PreviewLoot(Transform stage,Spoil item)
        {
            var r=Mount(stage,item.Model,zero,Quaternion.identity);
            r.sharedMaterial=Finish(item);
            return r;
        }

        public void Refresh(int id,HeroProfile profile)
        {
            void Set(MeshRenderer r,string name,int slot)
            {
                r.GetComponent<MeshFilter>().sharedMesh=Model(name);
                r.name=name;
                r.sharedMaterial=finishes[profile.Has(slot)?1:profile.Has(slot+1)?2:0];
            }
            void Gear(MeshRenderer r,int slot)
            {
                var item=new Spoil(id,slot,profile.Worn(slot));
                if(!item.Valid) return;
                r.GetComponent<MeshFilter>().sharedMesh=Model(item.Model);
                r.name=item.Model;
                r.sharedMaterial=Finish(item);
                r.enabled=true;
            }
            Set(arms[id],profile.Has(1)?Alternatives[id]:Weapons[id],0);
            Set(coats[id],Coats[id],2);
            Set(plates[id],profile.Has(3)?"Aegis":"Lamellar",2);
            plates[id].enabled=profile.Has(2) || profile.Has(3);
            Set(pins[id],profile.Has(4)?"SwiftCharm":profile.Has(5)?"StarCharm":"Clasp"+id,4);
            Gear(arms[id],0); Gear(plates[id],1); Gear(pins[id],2);
        }

        public void Landscape(Session session,Grove grove)
        {
            if(session.menu)
            {
                foreach(int side in new[]{-1,1})
                    Mount(transform,"Standard",new Vector3(side*5.2f,0,3.8f),Quaternion.Euler(0,180+side*24,0),1.26f);
                return;
            }
            Mount(transform,"CoreLanterns",zero,Quaternion.identity);
            for(int i=0;i<4;i++)
            {
                var lane=Quaternion.Euler(0,90*i,0)*forward;
                void Monument(float z,float side,float scale)
                {
                    var p=ArenaLayout.Road(session.Terrain,lane,z,side);
                    Mount(transform,Shrines[(int)session.Terrain],p,Quaternion.LookRotation(-p),scale);
                    grove.scenery.Add((p,1.14f*scale+.2f,3.7f*scale));
                }
                Monument(17,-6.8f,.78f);
                Monument(28,6.8f,.86f);
                Monument(40,7.5f,1.3f);
                Monument(40,-7.5f,1.3f);
            }
        }

        void OnDestroy()
        {
            foreach(var mat in radiance) if(mat) Destroy(mat);
            foreach(var mat in finishes) if(mat) Destroy(mat);
            foreach(var tex in textures) Destroy(tex);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Astra
{
    // Stable keys are used in saves. Reordering the inspector never changes an existing building.
    public enum YardKind { Flowers,Hedge,Tree,Bench,Fountain,Statue,Lamp,Fence,Paving,Garden,Home,Workshop,Store }
    public enum YardZone { Lawn, Lane, Building, Depot }

    [Serializable] public class YardPlan
    {
        public YardKind kind;
        public YardZone zone;
        public string title;
        public float width,depth;
        public int gold,wood,stone,ore,level,limit;
        public bool Available(HeroProfile hero)=>hero.Level>=level;
        public bool Affordable(VillageLedger wallet,LootVault vault,int hero)=>
            wallet.gold>=gold && vault.Count(LootKind.Wood,hero)>=wood &&
            vault.Count(LootKind.Stone,hero)>=stone && vault.Count(LootKind.Ore,hero)>=ore;
        public bool Pay(VillageLedger wallet,LootVault vault,HeroProfile hero)
        {
            if(!Available(hero) || !Affordable(wallet,vault,hero.hero)) return false;
            if(wood>0) vault.Spend(LootKind.Wood,wood,hero.hero);
            if(stone>0) vault.Spend(LootKind.Stone,stone,hero.hero);
            if(ore>0) vault.Spend(LootKind.Ore,ore,hero.hero);
            wallet.gold-=gold;
            return true;
        }
    }

    [CreateAssetMenu(menuName="Astra/Building catalog")]
    public sealed class BuildingCatalog:ScriptableObject
    {
        public YardPlan[] plans;
        public YardPlan Find(YardKind kind)=>Array.Find(plans,p=>p.kind==kind);
    }

    [Serializable] public struct Lot
    {
        public YardKind kind;
        public int x,z,turn; // half metres and quarter turns
        public bool Original=>kind==YardKind.Store && x==0 && z==-31 && turn==0;
        public static Lot South=>new Lot{kind=YardKind.Store,z=-31};
        public Vector2 Centre=>new(x*.5f,z*.5f);
        public Quaternion Rotation=>Quaternion.Euler(0,turn*90,0);
        public Vector2 Door
        {
            get
            {
                if(Original) return new Vector2(0,-19.7f);
                var dir=Rotation*Vector3.back;
                return Centre+new Vector2(dir.x,dir.z)*1.6f;
            }
        }
        public Rect Bounds(BuildingCatalog book)
        {
            var p=book.Find(kind);
            var size=turn%2==0?new Vector2(p.width,p.depth):new Vector2(p.depth,p.width);
            return new Rect(Centre-size*.5f,size);
        }
    }

    [Serializable] public class VillageLayout
    {
        // World coordinates, measured from the portal. Existing saves use the same half-metre grid.
        public const int HalfWidth=26;
        const float NorthCut=HalfWidth+10,SouthCut=HalfWidth+14;

        public static Vector3 ClampToSquare(Vector3 v)
        {
            v.z=Mathf.Clamp(v.z,-18.65f,17.64f);
            float w=Mathf.Min(HalfWidth-.08f,Mathf.Min(NorthCut-v.z,SouthCut+v.z));
            v.x=Mathf.Clamp(v.x,-w,w);
            return v;
        }

        public static bool Inside(Rect b)
        {
            float x=Mathf.Max(-b.xMin,b.xMax);
            return x<=HalfWidth-.15f && b.yMin>=-18.42f && b.yMax<=17.42f &&
                x+b.yMax<=NorthCut-.48f && x-b.yMin<=SouthCut-.53f;
        }

        public static bool Entrance(Vector2 p)
        {
            float x=Mathf.Abs(p.x);
            return p.sqrMagnitude>=16 && x<=HalfWidth-.55f && p.y>=-17.85f && p.y<=17.2f &&
                x+p.y<=NorthCut-.78f && x-p.y<=SouthCut-1.05f;
        }

        public List<Lot> lots=new(){Lot.South};
        public bool Valid()
        {
            if(lots==null || lots.Count<1 || lots.Count>160 || lots[0].kind!=YardKind.Store) return false;
            var used=new HashSet<Vector2Int>();
            for(int i=0;i<lots.Count;i++)
            {
                var a=lots[i];
                if(a.Original && i==0) continue;
                if((uint)a.kind>(uint)YardKind.Store || a.kind==YardKind.Store && i!=0 ||
                    a.turn<0 || a.turn>3 || a.x< -2*HalfWidth || a.x>2*HalfWidth || a.z< -37 || a.z>35 ||
                    !used.Add(new Vector2Int(a.x,a.z))) return false;
            }
            return true;
        }
    }
}

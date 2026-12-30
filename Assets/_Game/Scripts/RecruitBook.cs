using System;
using UnityEngine;

namespace Astra
{
    public enum CompanyRole { Crossbow, Frost, Vanguard }

    [Serializable]
    public struct RecruitTier
    {
        public int level,price;
        public float damage,range,period,radius,slow;
    }

    [Serializable]
    public sealed class Recruit
    {
        // Stable save key, independent of display order. Zero belongs to legacy Iva contracts.
        public int id;
        public string title,job,technique,description;
        public CompanyRole role;
        public RecruitTier[] tiers;
        public int Rig=>role switch {CompanyRole.Crossbow=>3,CompanyRole.Frost=>1,_=>0};
        public int Tint=>role switch {CompanyRole.Crossbow=>5,CompanyRole.Frost=>1,_=>4};
        public bool Valid()
        {
            if(id<0 || (uint)role>2 || tiers?.Length!=RecruitBook.MaxRank+1) return false;
            foreach(var t in tiers)
                if(t.price<=0 || t.level<1 || t.level>HeroProfile.LevelCap || !(t.damage>0 && t.range>0 && t.period>.6f) ||
                    (role==CompanyRole.Frost && !(t.slow>0 && t.slow<1 && t.radius>0))) return false;
            return true;
        }
    }

    [CreateAssetMenu(menuName="Astra/Recruitment")]
    public sealed class RecruitBook:ScriptableObject
    {
        public const int MaxRank=3;
        public Recruit[] roster;
        public Recruit ById(int id)=>Array.Find(roster,r=>r.id==id);
        public static int BestLevel(HeroProfile[] heroes)
        {
            int best=1;
            foreach(var hero in heroes) best=Mathf.Max(best,hero.Level);
            return best;
        }

        public bool RecruitFor(VillageLedger ledger,HeroProfile[] heroes,int id)
        {
            var r=ById(id);
            if(r==null || !r.Valid() || ledger.contract) return false;
            var hire=r.tiers[0];
            if(ledger.gold<hire.price || BestLevel(heroes)<hire.level) return false;
            ledger.gold-=hire.price;
            ledger.contractId=id;
            ledger.contract=true;
            return true;
        }

        public bool Promote(VillageLedger ledger,HeroProfile[] heroes,int id,int expected)
        {
            var r=ById(id);
            if(r==null || !r.Valid() || (uint)expected>=MaxRank || ledger.RecruitRank(id)!=expected) return false;
            var next=r.tiers[expected+1];
            if(ledger.gold<next.price || BestLevel(heroes)<Mathf.Max(next.level,r.tiers[0].level)) return false;
            ledger.SetRecruitRank(id,expected+1);
            ledger.gold-=next.price;
            return true;
        }
    }
}
using NUnit.Framework;
using UnityEngine;

namespace Astra.Tests
{
    public sealed class UpgradeTests
    {
        Rules r;
        Progression p;
        Match m;
        [SetUp] public void Setup()
        {
            r=ScriptableObject.CreateInstance<Rules>();
            p=new Progression(r.growth);
            m=new Match(r);
        }
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(r);

        [Test] public void BaseAndFourRanks()
        {
            Assert.AreEqual(.05f,p.OrbChance,.0001f);
            Assert.AreEqual(10,p.OrbHeal);
            Assert.AreEqual(30,p.Attack(r,.04f));
            Assert.AreEqual(20,p.Attack(r,.06f));
            for(int i=1;i<=4;i++)
            {
                p.ranks[(int)Talent.Healer]=p.ranks[(int)Talent.Healing]=i;
                p.ranks[(int)Talent.Crushing]=p.ranks[(int)Talent.Reach]=i;
                Assert.AreEqual(.05f+.05f*i,p.OrbChance,.0001f);
                Assert.AreEqual(10+2.5f*i,p.OrbHeal,.0001f);
                Assert.AreEqual(30+5*i,p.Attack(r,0),.0001f);
                Assert.AreEqual(20,p.Attack(r,.5f));
                Assert.AreEqual(3+.45f*i,p.Range(r.reach),.0001f);
                Assert.AreEqual(18+2.7f*i,p.Range(r.spellReach),.0001f);
            }
        }

        [Test] public void SeparateFractionalRewardsAndFlatWaveBonus()
        {
            p.ranks[(int)Talent.Gold]=p.ranks[(int)Talent.Souls]=1;
            p.Collect(m,5,2);
            Assert.AreEqual(105,m.gold);
            Assert.AreEqual(2,m.xp);
            p.Collect(m,5,2);
            Assert.AreEqual(111,m.gold);
            Assert.AreEqual(4,m.xp);
            for(int i=0;i<3;i++) p.Collect(m,5,2);
            Assert.AreEqual(127,m.gold);
            Assert.AreEqual(11,m.xp);
            m.StartWave(); m.pending=0; m.Resolve(0);
            Assert.AreEqual(152,m.gold);
            p.Collect(m,5,2);
            Assert.AreEqual(158,m.gold);
            var fresh=new Progression();
            fresh.Collect(m,5,2);
            Assert.AreEqual(163,m.gold);
            Assert.AreEqual(15,m.xp);
        }

        [Test] public void MaxBonusesAreAdditive()
        {
            for(int i=0;i<15;i++) p.ranks[i]=4;
            Assert.AreEqual(80,p.Attack(r,.249f),.001f);
            Assert.AreEqual(32,p.Attack(r,.251f),.001f);
            Assert.AreEqual(100,p.Bonus(Talent.Vitality));
            Assert.AreEqual(2,p.Bonus(Talent.Regeneration));
            Assert.AreEqual(.2f,p.Bonus(Talent.StoneSkin));
            Assert.AreEqual(.4f,p.Bonus(Talent.Haste));
            Assert.AreEqual(.4f,p.Bonus(Talent.Engineer));
            Assert.AreEqual(.2f,p.Bonus(Talent.Steps));
            Assert.AreEqual(1,p.Bonus(Talent.Magnet));
            for(int i=0;i<5;i++) p.Collect(m,5,2);
            Assert.AreEqual(135,m.gold);
            Assert.AreEqual(14,m.xp);
        }

        [Test] public void FourCategoriesAndExhaustion()
        {
            m.xp=100000;
            p.Check(m);
            Assert.AreEqual(Category.Utility,Progression.Group(Talent.StoneSkin));
            Assert.AreEqual(Category.Utility,Progression.Group(Talent.Steps));
            for(int i=0;i<16;i++)
            {
                Assert.AreEqual(4,p.options.Length);
                for(int slot=0;slot<4;slot++)
                    Assert.AreEqual((Category)slot,Progression.Group((Talent)p.options[slot]));
                p.Choose(0,m);
            }
            for(int i=0;i<4;i++) Assert.AreEqual(4,p.ranks[i]);
            foreach(int id in p.options) Assert.GreaterOrEqual(id,4);
            CollectionAssert.AllItemsAreUnique(p.options);
            for(int slot=1;slot<4;slot++)
                Assert.AreEqual((Category)slot,Progression.Group((Talent)p.options[slot]));
        }

        [Test] public void ThresholdsAndLevelCap()
        {
            m.xp=100000;
            foreach(int cost in new[]{20,24,28,33,39})
            {
                Assert.AreEqual(cost,p.Cost);
                if(p.Choosing) p.Choose(1,m); else p.Check(m);
            }
            while(p.Choosing) p.Choose(2,m);
            Assert.IsTrue(p.Capped);
            Assert.AreEqual(0,m.xp);
            p.Collect(m,5,2);
            Assert.AreEqual(0,m.xp);
            Assert.AreEqual(105+5*p.ranks[(int)Talent.Gold]/10,m.gold);
        }
    }
}

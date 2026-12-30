using NUnit.Framework;

namespace Astra.Tests
{
    public class ElementTests
    {
        readonly StatusEffectController state=new();
        [SetUp] public void Reset()=>state.Reset(Breed.Spore);

        [TestCase(ElementType.Fire,ElementType.Ice,Reaction.ThermalShock)]
        [TestCase(ElementType.Lightning,ElementType.Fire,Reaction.Overload)]
        [TestCase(ElementType.Ice,ElementType.Lightning,Reaction.Fracture)]
        public void BothOrdersAndSources(ElementType a,ElementType b,Reaction expected)
        {
            foreach(var breed in new[]{Breed.Spore,Breed.Boss})
            for(int i=0;i<2;i++)
            {
                state.Reset(breed);
                Assert.AreEqual(Reaction.None,state.Apply(i==0?a:b,ElementSource.Hero,20,2,.3f).kind);
                Assert.AreEqual(expected,state.Apply(i==0?b:a,ElementSource.Tower,20,2,.3f).kind);
                Assert.AreEqual(Reaction.None,state.Apply(b,ElementSource.Tower,20,2,.3f).kind);
                state.Tick(3.1f);
                Assert.AreEqual(ElementType.None,state.Active);
                Assert.AreEqual(0,state.ArmorReduction);
                Assert.AreEqual(Reaction.None,state.Apply(a,ElementSource.Hero,20,2,.3f).kind);
            }
        }

        [Test] public void BurnRetainsCadenceAndNeverMultiplies()
        {
            state.Apply(ElementType.Fire,ElementSource.Hero,20,burn:4);
            Assert.AreEqual(0,state.Tick(.8f));
            state.Apply(ElementType.Fire,ElementSource.Hero,10,burn:2);
            state.Apply(ElementType.Fire,ElementSource.Tower,30);
            Assert.AreEqual(4,state.Tick(.2f));
            Assert.AreEqual(8,state.Tick(4));
            Assert.AreEqual(0,state.Tick(4));
            Assert.AreEqual(0,state.Burning.power);
        }

        [Test] public void WeakerTowerResumesAfterHigherTierExpires()
        {
            state.Apply(ElementType.Ice,ElementSource.Tower,40,2.5f,.5f);
            state.Tick(2);
            state.Apply(ElementType.Ice,ElementSource.Tower,18,2.5f,.2f);
            Assert.AreEqual(.5f,state.Slow);
            state.Tick(.51f);
            Assert.AreEqual(.2f,state.Slow);
            state.Tick(2);
            Assert.AreEqual(0,state.Slow);
        }

        [Test] public void IceRecoveryFreezeImmunityAndResistance()
        {
            state.Apply(ElementType.Ice,ElementSource.Hero,20,2.5f,.2f);
            state.Apply(ElementType.Ice,ElementSource.Companion,12,1,.4f);
            Assert.AreEqual(.4f,state.Slow);
            state.Tick(1.1f);
            Assert.AreEqual(.2f,state.Slow);
            state.Apply(ElementType.Ice,ElementSource.Tower,10,2,.3f);
            Assert.IsTrue(state.Frozen.Active);
            Assert.AreEqual(ElementSource.Tower,state.Frozen.source);
            state.Tick(.7f);
            for(int i=0;i<20;i++) state.Apply(ElementType.Ice,ElementSource.Tower,10,2,.3f);
            Assert.IsFalse(state.Frozen.Active);
            state.Reset(Breed.Boss);
            for(int i=0;i<10;i++) state.Apply(ElementType.Ice,ElementSource.Tower,10,2,.3f);
            Assert.IsFalse(state.Frozen.Active);
            Assert.AreEqual(.15f,state.Slow);
            state.Apply(ElementType.Lightning,ElementSource.Ultimate,10);
            Assert.AreEqual(.10f,state.ArmorReduction);
        }

        [Test] public void CombinedHitsRotateAndResetAllTimers()
        {
            var all=ElementType.Fire|ElementType.Ice|ElementType.Lightning;
            foreach(var expected in new[]{Reaction.ThermalShock,Reaction.Overload,Reaction.Fracture})
            {
                Assert.AreEqual(expected,state.Apply(all,ElementSource.Hero,10,2,.1f,2).kind);
                state.Tick(1.4f);
                Assert.AreEqual(Reaction.None,state.Apply(all,ElementSource.Hero,10,2,.1f,2).kind);
                state.Tick(.11f);
            }
            state.Reset(Breed.Spore);
            Assert.AreEqual(ElementType.None,state.Active);
            Assert.AreEqual(0,state.Slow+state.ArmorReduction+state.Cooldown+state.Tick(4));
            Assert.AreEqual(Reaction.None,state.Last);
        }
    }
}
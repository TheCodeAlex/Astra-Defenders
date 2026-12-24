using NUnit.Framework;
using UnityEngine;
namespace Astra.Tests
{
    public class MatchTests
    {
        Rules r;
        Match m;
        [SetUp] public void Init(){r=ScriptableObject.CreateInstance<Rules>();m=new Match(r);}
        [TearDown] public void Cleanup()=>Object.DestroyImmediate(r);
        [TestCase(0)][TestCase(1)][TestCase(2)]
        public void Purchase(int kind)
        {
            var p=new Plot();
            Assert.IsTrue(m.Buy(p,kind,0));
            Assert.AreEqual(0,m.gold);
            Assert.AreEqual(8,m.pending);
            m.pending--; m.StartWave();
            Assert.AreEqual(7,m.pending);
            Assert.IsFalse(m.Buy(p,kind,1));
            m.gold=1000;
            Assert.IsFalse(m.Buy(p,kind,0));
            Assert.IsFalse(m.Buy(p,(kind+1)%3,1));
            for(int i=1;i<5;i++) Assert.IsTrue(m.Buy(p,kind,i));
            Assert.IsFalse(m.Buy(p,kind,5));
            Assert.AreEqual(360,m.gold);
        }
        [Test] public void OpeningGrantAndCoreWarnings()
        {
            var p=new Plot();
            Assert.IsTrue(m.Buy(p,1,0));
            var growth=new Progression();
            growth.Collect(m,40,16);
            m.pending=0; m.Resolve(0); m.Resolve(0);
            Assert.AreEqual(100,m.gold);
            Assert.AreEqual(100,m.earned);
            Assert.AreEqual(16,m.souls);
            Assert.IsTrue(m.Buy(p,1,1));
            Assert.AreEqual(1,m.built);
            Assert.AreEqual(1,m.upgraded);
            m.StartWave();m.pending=0;m.Resolve(0);
            Assert.AreEqual(50,m.gold);
            Assert.AreEqual(130,m.earned);
            for(int i=0;i<4;i++){Assert.AreEqual(i,m.CoreStage);m.core.Hit(250);}
        }

        [Test] public void LethalHitOnce()
        {
            var h=new Health(10);
            Assert.IsTrue(h.Hit(10));
            Assert.IsFalse(h.Hit(2));
        }
        [Test] public void QueueAndLiving()
        {
            m.StartWave(); m.Resolve(0); Assert.AreEqual(Phase.Fighting,m.phase);
            m.pending=0; m.Resolve(1); Assert.AreEqual(Phase.Fighting,m.phase);
            m.Resolve(0); Assert.AreEqual(Phase.Waiting,m.phase);
            m.Buy(new Plot(),0,0); Assert.AreEqual(Phase.Waiting,m.phase);
        }
        [TestCase(true)][TestCase(false)] public void End(bool lose)
        {
            for(int i=0;i<r.waves.Length;i++)
            {
                m.StartWave(); m.pending=0;
                if(lose && i==r.waves.Length-1) m.core.Hit(1000);
                m.Resolve(0);
            }
            Assert.AreEqual(lose?Phase.Defeat:Phase.Victory,m.phase);
            m.StartWave(); Assert.AreEqual(0,m.pending);
        }
    }
}

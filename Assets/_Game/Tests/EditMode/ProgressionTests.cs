using NUnit.Framework;
using UnityEngine;
namespace Astra.Tests
{
    public class ProgressionTests
    {
        [Test] public void TransferAndSinglePick()
        {
            var r=ScriptableObject.CreateInstance<Rules>();
            var m=new Match(r){xp=49};
            var p=new Progression();
            p.Check(m);
            Assert.AreEqual(29,m.xp);
            Assert.AreEqual(24,p.Cost);
            p.Choose(1,m);
            Assert.IsTrue(p.Choosing);
            Assert.AreEqual(5,m.xp);
            Assert.AreEqual(28,p.Cost);
            p.Choose(0,m);
            Assert.IsFalse(p.Choosing);
            Assert.AreEqual(-1,p.Choose(1,m));
            Object.DestroyImmediate(r);
        }

        [Test] public void UniqueChoicesAndCap()
        {
            var r=ScriptableObject.CreateInstance<Rules>();
            var m=new Match(r){xp=100000};
            var p=new Progression();
            p.Check(m);
            for(int i=0;i<24;i++)
            {
                CollectionAssert.AllItemsAreUnique(p.options);
                foreach(int id in p.options) Assert.Less(p.ranks[id],4);
                p.Choose(0,m);
            }
            Assert.AreEqual(25,p.Level);
            Assert.IsFalse(p.Choosing);
            Object.DestroyImmediate(r);
        }
    }
}

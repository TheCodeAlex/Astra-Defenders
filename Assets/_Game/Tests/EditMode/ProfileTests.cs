using NUnit.Framework;
using UnityEngine;
namespace Astra.Tests
{
    public class ProfileTests
    {
        [Test] public void AllFourHeroesKeepSeparateSaves()
        {
            var keys=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<4;i++) Assert.IsTrue(keys.Add(HeroProfile.Key(i)));
            Assert.AreEqual("Astra.Knight.v1",HeroProfile.Key(0));
            Assert.AreEqual("Astra.Mage.v1",HeroProfile.Key(1));
        }
        [Test] public void LegacySoulsDoNotCreateVictories()
        {
            const string key="Astra.Test.OldProfile";
            try
            {
                PlayerPrefs.SetString(key,"{\"souls\":2800,\"equipped\":[0,3,5]}");
                var legacy=HeroProfile.Read(key);
                Assert.AreEqual(1,legacy.Level);
                Assert.IsTrue(legacy.Has(0));
                Assert.IsFalse(legacy.Has(3));
                Assert.IsFalse(legacy.Has(5));
                Assert.IsFalse(legacy.Unlocked);
            }
            finally { PlayerPrefs.DeleteKey(key);PlayerPrefs.Save(); }
        }
        [Test] public void IndependentEquipmentAndLevels()
        {
            string a="Test."+HeroProfile.Key(0),b="Test."+HeroProfile.Key(1);
            try
            {
                var knight=new HeroProfile();
                Assert.IsTrue(knight.Toggle(0));
                Assert.IsFalse(knight.Toggle(1));
                Assert.IsTrue(knight.Toggle(2));
                Assert.AreEqual(20,knight.ExtraHP);
                knight.Win();
                Assert.IsFalse(knight.Unlocked);
                knight.Win();
                Assert.IsTrue(knight.Unlocked);
                Assert.IsTrue(knight.Toggle(1));
                Assert.IsFalse(knight.Has(0));
                knight.Save(a);
                var mage=new HeroProfile();
                mage.Toggle(4);mage.Save(b);
                Assert.AreEqual(1,HeroProfile.Read(b).Level);
                Assert.IsTrue(HeroProfile.Read(b).Has(4));
                Assert.AreEqual(0,HeroProfile.Read(b).ExtraHP);
                knight=HeroProfile.Read(a);
                Assert.IsTrue(knight.Has(1));
                Assert.IsFalse(knight.Has(4));
                Assert.IsTrue(knight.Unlocked);
                Assert.IsTrue(knight.Toggle(1));
                Assert.IsFalse(knight.Has(1));
                for(int i=0;i<12;i++) knight.Win();
                Assert.AreEqual(10,knight.Level);
                Assert.IsTrue(knight.Toggle(5));
                Assert.AreEqual(.8f,knight.Recovery);
            }
            finally { PlayerPrefs.DeleteKey(a);PlayerPrefs.DeleteKey(b); PlayerPrefs.Save(); }
        }
    }
}

using NUnit.Framework;
using UnityEngine;
namespace Astra.Tests
{
    public class ProfileTests
    {
        [Test] public void MissingAndMalformedProfilesReturnSafeDefaultsWithoutOverwritingInput()
        {
            string key="Astra.Test.Invalid."+System.Guid.NewGuid();
            try
            {
                Assert.AreEqual(1,HeroProfile.Read(key).Level);
                Assert.IsFalse(PlayerPrefs.HasKey(key));
                const string damaged="{\"experience\":";
                PlayerPrefs.SetString(key,damaged);
                Assert.AreEqual(1,HeroProfile.Read(key).Level);
                Assert.AreEqual(0,VillageLedger.Read(key).gold);
                Assert.IsNull(BestRun.Read(key));
                Assert.AreEqual(Preferences.Near,Preferences.Read(key).zoom);
                Assert.AreEqual(damaged,PlayerPrefs.GetString(key));
            }
            finally { PlayerPrefs.DeleteKey(key);PlayerPrefs.Save(); }
        }

        [Test] public void WornCopyIsIncludedInTotalAndInvalidSlotsAreCleared()
        {
            string key="Astra.Test.Copies."+System.Guid.NewGuid();
            try
            {
                PlayerPrefs.SetString(key,"{\"experience\":500,\"inventory\":[0,0,0,0,0,3,-2,0,0],\"worn\":[2,2,0]}");
                var p=HeroProfile.Read(key);
                Assert.AreEqual(-1,p.Worn(0));
                Assert.AreEqual(-1,p.Worn(2));
                Assert.AreEqual(0,p.Copies(new Spoil(0,2,0)));
                p.Save(key);
                var restored=HeroProfile.Read(key);
                Assert.AreEqual(3,restored.Copies(new Spoil(0,1,2)));
                Assert.AreEqual(2,restored.Worn(1));
                Assert.AreEqual(30,restored.ExtraHP);
            }
            finally { PlayerPrefs.DeleteKey(key);PlayerPrefs.Save(); }
        }

        [Test] public void LegacyMasteryAndInventoryRoundTrip()
        {
            const string key="Astra.Test.MasteryMigration";
            try
            {
                PlayerPrefs.SetString(key,"{\"victories\":5,\"equipped\":[1,3,5]}");
                var p=HeroProfile.Read(key);
                Assert.AreEqual(6,p.Level);
                Assert.AreEqual(2500,p.experience);
                Assert.IsTrue(p.Has(1) && p.Has(3) && p.Has(5));
                var blade=new Spoil(0,0,2);
                var axe=new Spoil(2,0,2);
                Assert.IsFalse(p.Wear(blade));
                Assert.IsFalse(p.Gain(axe));
                Assert.IsTrue(p.Gain(blade));
                Assert.IsTrue(p.Gain(blade));
                Assert.IsFalse(p.Wear(axe));
                Assert.IsTrue(p.Wear(blade));
                p.Win(375);
                p.Save(key);
                p=HeroProfile.Read(key);
                Assert.AreEqual(2875,p.experience);
                Assert.AreEqual(2,p.Copies(blade));
                Assert.AreEqual(2,p.Worn(0));
                Assert.AreEqual(1.17f,p.Damage,.001f);
                Assert.IsTrue(p.Wear(blade));
                Assert.AreEqual(1.05f,p.Damage,.001f);
                Assert.AreEqual(2,p.Copies(blade));
            }
            finally { PlayerPrefs.DeleteKey(key);PlayerPrefs.Save(); }
        }

        [Test] public void VictoryPointsAndSkillGroups()
        {
            Assert.AreEqual(200,HeroProfile.Reward(0,0));
            Assert.AreEqual(350,HeroProfile.Reward(.5f,6));
            Assert.AreEqual(500,HeroProfile.Reward(1,12));
            var p=new HeroProfile();
            p.Win(350);p.Win(350);
            Assert.AreEqual(2,p.Level);
            Assert.IsFalse(p.Unlocked);
            p.Win(300);
            Assert.IsTrue(p.Unlocked);
            Assert.IsFalse(p.Toggle(11));
            for(int i=0;i<8;i++) p.Win(500);
            Assert.AreEqual(4500,p.experience);
            for(int i=0;i<12;i++)
            {
                Assert.IsTrue(p.Toggle(i));
                Assert.IsTrue(p.Has(i));
                Assert.AreEqual(i,p.equipped[HeroProfile.Group(i)]);
            }
            Assert.IsFalse(p.Has(0));
            Assert.IsTrue(p.Has(7) && p.Has(9) && p.Has(11));
        }

        [Test] public void FpsPreferenceRoundTrip()
        {
            const string key="Astra.Test.Fps";
            try
            {
                var prefs=new Preferences{showFPS=true};
                prefs.Write(key);
                Assert.IsTrue(Preferences.Read(key).showFPS);
                prefs.showFPS=false;
                prefs.Write(key);
                Assert.IsFalse(Preferences.Read(key).showFPS);
            }
            finally { PlayerPrefs.DeleteKey(key);PlayerPrefs.Save(); }
        }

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
                knight.Win(500);
                Assert.IsFalse(knight.Unlocked);
                knight.Win(500);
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
                for(int i=0;i<12;i++) knight.Win(500);
                Assert.AreEqual(10,knight.Level);
                Assert.IsTrue(knight.Toggle(5));
                Assert.AreEqual(.8f,knight.Recovery);
            }
            finally { PlayerPrefs.DeleteKey(a);PlayerPrefs.DeleteKey(b); PlayerPrefs.Save(); }
        }
    }
}

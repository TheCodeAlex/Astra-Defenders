using NUnit.Framework;
using UnityEngine;
namespace Astra.Tests
{
    public sealed class SettingsTests
    {
        const string Key="Astra.Tests.Settings";
        [TearDown] public void Clean(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();}

        [Test] public void SaveAndRestore()
        {
            var a=new Preferences{music=.23f,master=.65f,effects=.32f,ui=0,zoom=17.5f,
                sensitivity=1.73f,quality=0,width=1600,height=900,fullscreen=true};
            a.Write(Key);
            Assert.AreEqual(JsonUtility.ToJson(a),JsonUtility.ToJson(Preferences.Read(Key)));
            var b=a.Copy(); b.zoom=9;
            Assert.AreEqual(17.5f,a.zoom);
        }

        [Test] public void PersonalBestUsesCompletedWavesThenKillsAndCore()
        {
            var a=new BestRun{waves=18,kills=705};
            a.Write(Key);
            var old=BestRun.Read(Key);
            Assert.IsFalse(a.BetterThan(old));
            a.kills++;
            Assert.IsTrue(a.BetterThan(old));
            var win=new BestRun{waves=20,won=true,core=765,kills=860};
            Assert.IsTrue(win.BetterThan(a));
            win.Write(Key);
            win.core--;
            Assert.IsFalse(win.BetterThan(BestRun.Read(Key)));
        }

        [Test] public void OldPcMovesToHighAndNewMediumSurvivesReload()
        {
            CollectionAssert.AreEqual(new[]{"Low","Medium","High","Ultra"},QualitySettings.names);
            PlayerPrefs.SetString(Key,"{\"quality\":1,\"showFPS\":true}");
            var old=Preferences.Read(Key);
            Assert.AreEqual(2,old.quality);
            Assert.IsTrue(old.showFPS);
            old.quality=1;
            old.Write(Key);
            Assert.AreEqual(1,Preferences.Read(Key).quality);
            PlayerPrefs.SetString(Key,"{\"quality\":0}");
            Assert.AreEqual(0,Preferences.Read(Key).quality);
        }

        [Test] public void ScrollLimits()
        {
            Assert.AreEqual(8.5f,Preferences.Scroll(8.5f,120));
            Assert.AreEqual(9.5f,Preferences.Scroll(8.5f,-120));
            Assert.AreEqual(19,Preferences.Scroll(20,1));
            Assert.AreEqual(20,Preferences.Scroll(19,-240));
            Assert.AreEqual(12.5f,Preferences.Scroll(12,-.5f));
        }

        [Test] public void CameraImpulseIsOptInAndBounded()
        {
            PlayerPrefs.SetString(Key,"{\"sensitivity\":1.5}");
            var old=Preferences.Read(Key);
            Assert.AreEqual(0,old.shake);
            old.shake=.61f;
            old.Write(Key);
            Assert.AreEqual(.61f,Preferences.Read(Key).shake,.0001f);
            old.shake=3;
            old.Clamp();
            Assert.AreEqual(1,old.shake);
            old.shake=float.NaN;
            old.Clamp();
            Assert.AreEqual(0,old.shake);
        }

        [Test] public void CorrectInvalidPreferences()
        {
            var a=new Preferences{master=30,music=-1,effects=float.NaN,zoom=-2,sensitivity=9,width=0,height=1080};
            a.Clamp();
            Assert.AreEqual(1,a.master);
            Assert.AreEqual(0,a.music);
            Assert.AreEqual(.78f,a.effects);
            Assert.AreEqual(8.5f,a.zoom);
            Assert.AreEqual(2.5f,a.sensitivity);
            Assert.AreEqual(0,a.height);
        }
    }
}

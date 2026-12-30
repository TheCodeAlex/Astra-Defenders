using NUnit.Framework;
using UnityEngine;

namespace Astra.Tests
{
    public class BalanceRulesTests
    {
        [Test] public void OnlyHeavyMeleeHitsGetBarbarianResistance()
        {
            var tuning=new CampaignTuning();
            foreach(Breed breed in System.Enum.GetValues(typeof(Breed)))
            {
                Assert.AreEqual(.65f,tuning.MeleeTaken(0,breed));
                Assert.AreEqual(1,tuning.MeleeTaken(1,breed));
                Assert.AreEqual(breed==Breed.Elite || breed==Breed.Boss?.78f:1,tuning.MeleeTaken(2,breed));
                Assert.AreEqual(1,tuning.MeleeTaken(3,breed));
            }
        }

        [Test] public void CampaignProfilesAreIsolatedAndTowersScale()
        {
            var source=ScriptableObject.CreateInstance<Rules>();
            try
            {
                foreach(string map in new[]{"Forest","Pass","Caldera"})
                foreach(var level in Resources.Load<CampaignDefinition>(map+"Campaign").levels)
                {
                    var r=level.CreateRules(source);
                    try
                    {
                        Assert.AreNotSame(source.campaign,r.campaign);
                        Assert.AreEqual(.7f,r.falloff,.001f);
                        Assert.AreEqual(29,r.fire[0].damage);
                        Assert.AreEqual(39,r.fire[1].damage);
                        Assert.AreEqual(19,r.ice[0].damage);
                        Assert.AreEqual(67,r.ice[4].damage);
                        for(int kind=0;kind<3;kind++)
                        {
                            float previous=0;
                            foreach(var tier in r.Tower(kind))
                            {
                                Assert.Greater(tier.cooldown,0);
                                Assert.Greater(tier.cost,0);
                                float dps=tier.damage/tier.cooldown;
                                Assert.Greater(dps,previous);
                                previous=dps;
                            }
                        }
                        Assert.AreEqual(level.order<=3?4.416f:4.6f,r.enemies[(int)Breed.Runner].speed,.001f);
                        Assert.AreEqual(31.85f,r.enemies[(int)Breed.Elite].damage,.001f);
                        Assert.AreEqual(level.chapter==0?1000:1080,r.enemies[(int)Breed.Boss].health,.001f);
                        Assert.IsTrue(r.waves[^1].Boss==level.boss);
                    }
                    finally {Object.DestroyImmediate(r);}
                }
                Assert.AreEqual(27,source.fire[0].damage);
                Assert.AreEqual(18,source.ice[0].damage);
                Assert.AreEqual(35,source.enemies[(int)Breed.Elite].damage);
                Assert.AreEqual(4.6f,source.enemies[(int)Breed.Runner].speed);
                Assert.AreEqual(1000,source.enemies[(int)Breed.Boss].health);
                Assert.AreEqual(.75f,source.falloff);
            }
            finally {Object.DestroyImmediate(source);}
        }
    }
}
using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra.Tests
{
    public class LayoutTests
    {
        [TestCase(Battlefield.Forest)]
        [TestCase(Battlefield.Pass)]
        [TestCase(Battlefield.Caldera)]
        public void GatesMeetRoadsAndPlotsStayClear(Battlefield map)
        {
            var plots=new System.Collections.Generic.List<Vector3>();
            foreach(var lane in new[]{forward,right,back,left})
            {
                Assert.AreEqual(zero,ArenaLayout.Road(map,lane,0));
                Assert.AreEqual(lane*45,ArenaLayout.Road(map,lane,45));
                Assert.Less(Distance(ArenaLayout.Pad(map,lane,0),lane*8+Cross(up,lane)*5),4);
                for(int i=0;i<3;i++)
                {
                    var p=ArenaLayout.Pad(map,lane,i);
                    foreach(var other in plots) Assert.Greater(Distance(other,p),4);
                    plots.Add(p);
                    for(float z=5;z<=45;z+=.25f)
                        Assert.Greater(Distance(p,ArenaLayout.Road(map,lane,z)),4);
                }
            }
            Assert.AreEqual(12,plots.Count);
        }
    }
}

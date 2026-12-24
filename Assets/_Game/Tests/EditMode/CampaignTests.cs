using NUnit.Framework;
using UnityEngine;
using System.Linq;

namespace Astra.Tests
{
    public sealed class CampaignTests
    {
        [Test] public void TwentyWavesAndFourBosses()
        {
            var waves=WaveDefinition.Campaign();
            Assert.AreEqual(20,waves.Length);
            var expected=new[]{8,12,16,20,18,28,32,36,40,32,48,52,56,60,46,68,72,76,80,60};
            for(int i=0;i<20;i++)
            {
                Assert.AreEqual(expected[i],waves[i].Total);
                Assert.AreEqual(i<2?1:i<7?2:i<14?3:4,waves[i].lanes);
            }
            Assert.AreEqual(4,waves.Count(w=>w.Boss));
        }

        [TestCase(1)][TestCase(101)][TestCase(-9876)]
        public void ReproducibleAndBalanced(int seed)
        {
            var waves=WaveDefinition.Campaign();
            var plans=WavePlan.Create(waves,seed);
            var replay=WavePlan.Create(waves,seed);
            int last=0,streak=0;
            for(int i=0;i<20;i++)
            {
                var p=plans[i];
                CollectionAssert.AreEqual(p.queue,replay[i].queue);
                CollectionAssert.AreEqual(p.lanes,replay[i].lanes);
                CollectionAssert.AllItemsAreUnique(p.lanes);
                Assert.AreEqual(waves[i].Total,p.queue.Length);
                var counts=new int[4];
                for(int j=0;j<p.queue.Length;j++)
                {
                    counts[p.Lane(j)]++;
                    if(p.queue[j]==Breed.Boss) Assert.AreEqual(p.bossLane,p.Lane(j));
                }
                Assert.LessOrEqual(counts.Max()-counts.Where(n=>n>0).Min(),1);
                Assert.AreEqual(waves[i].Boss?1:0,p.queue.Count(b=>b==Breed.Boss));
                Assert.AreEqual(i>=1,p.queue.Contains(Breed.Runner));
                Assert.AreEqual(i>=2,p.queue.Contains(Breed.Armored));
                Assert.AreEqual(i>=5,p.queue.Contains(Breed.Archer));
                Assert.AreEqual(i>=10,p.queue.Contains(Breed.Elite));
                if(!waves[i].Boss && p.lanes.Length<4)
                {
                    streak=last==p.mask?streak+1:1;
                    Assert.LessOrEqual(streak,2);
                    last=p.mask;
                }
            }
        }

        [Test] public void BossScalingAndDefense()
        {
            var r=ScriptableObject.CreateInstance<Rules>();
            Assert.AreEqual(1280,r.EnemyHP(Breed.Boss,4),.01f);
            Assert.AreEqual(2037.5f,r.EnemyHP(Breed.Boss,9),.01f);
            Assert.AreEqual(2970,r.EnemyHP(Breed.Boss,14),.01f);
            Assert.AreEqual(4660,r.EnemyHP(Breed.Boss,19),.01f);
            Assert.AreEqual(52.8f,r.EnemyDamage(r.stompDamage,19),.01f);
            Assert.AreEqual(.2f,r.enemies[(int)Breed.Armored].armor);
            Object.DestroyImmediate(r);
        }
    }
}

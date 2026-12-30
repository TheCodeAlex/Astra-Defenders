using NUnit.Framework;
using UnityEngine;
namespace Astra.Tests
{
    public sealed class EconomyTests
    {
        [TestCase("Forest",1047,652,24,126)]
        [TestCase("Pass",1292,874,32,158)]
        [TestCase("Caldera",1537,1085,41,194)]
        public void CampaignAndSurvivalBudgets(string name,int first,int repeat,int five,int twenty)
        {
            var campaign=Resources.Load<CampaignDefinition>(name+"Campaign");
            foreach(var level in campaign.levels)
            {
                Assert.Greater(level.firstGold,0);
                first-=level.Reward(true);
                repeat-=level.Reward(false);
            }
            Assert.AreEqual(0,first);
            Assert.AreEqual(0,repeat);
            var rules=Resources.Load<EndlessRules>("EndlessRules");
            var map=campaign.arena;
            int gold=0;
            for(int w=1;w<=20;w++)
            {
                gold+=rules.Preview(map,w);
                if(w==5) Assert.AreEqual(five,gold);
            }
            Assert.AreEqual(twenty,gold);
            Assert.AreEqual(0,rules.Reward(map,0,1));
            Assert.AreEqual(rules.Preview(map,31),rules.Preview(map,1001));
            Assert.AreEqual(rules.Preview(map,35),rules.Preview(map,1000));
        }

        // Count payout and potential sale value separately. No sales or mutations of player profiles.
        [Test] public void CompareTwentyWavesAndRepeatClears()
        {
            var book=Resources.Load<LootBook>("TreasureBook");
            var rules=ScriptableObject.CreateInstance<Rules>();
            var endless=Resources.Load<EndlessRules>("EndlessRules");
            const int trials=64;
            try
            {
                foreach(string chapterName in new[]{"Forest","Pass","Caldera"})
                {
                    var campaign=Resources.Load<CampaignDefinition>(chapterName+"Campaign");
                    foreach(int mode in new[]{0,1,2,3})
                    {
                        bool story=mode==0 || mode==3;
                        int units=0,minimum=0;
                        int coins=0,sales=0,gear=0,waves=0,kills=0;
                        var rng=new System.Random(812);
                        WaveDefinition current=null;
                        void Add(LootSource source,LevelDefinition level)
                        {
                            var items=story?book.Roll(rng,source,level,"probe",0):
                                book.RollSurvival(rng,source,level,"probe",0,current);
                            if(items==null) return;
                            if(source!=LootSource.Common && source!=LootSource.Elite && source!=LootSource.Repeat)
                            {
                                int lowest=int.MaxValue;
                                foreach(var row in book.rows)
                                {
                                    if(!row.Allows(items[0].source,level.chapter,level.order)) continue;
                                    if(row.guaranteed) minimum+=row.min;
                                    else if(row.weight>0) lowest=Mathf.Min(lowest,row.min);
                                }
                                if(lowest<int.MaxValue) minimum+=lowest;
                            }
                            foreach(var item in items)
                            {
                                units+=item.quantity;
                                sales+=item.quantity*item.Price(book);
                                if(item.IsGear) gear++;
                            }
                        }
                        void Wave(WaveDefinition wave,LevelDefinition level)
                        {
                            current=wave;
                            waves++;kills+=wave.Total;
                            int elite=Mathf.RoundToInt(wave.count*wave.specialPercent.w*.01f);
                            for(int k=0;k<wave.count;k++) Add(k<elite?LootSource.Elite:LootSource.Common,level);
                            if(wave.Boss) Add(LootSource.Boss,level);
                        }
                        if(story)
                        {
                            foreach(var l in campaign.levels)
                            {
                                var config=l.CreateRules(rules);
                                for(int i=0;i<trials;i++)
                                {
                                    foreach(var wave in config.waves) Wave(wave,l);
                                    coins+=l.Reward(mode==3);
                                    Add(LootSource.Level,l);
                                    Add(mode==3?LootSource.FirstClear:LootSource.Repeat,l);
                                    if(mode==3 && l.boss) Add(LootSource.Chapter,l);
                                }
                                Object.DestroyImmediate(config);
                            }
                        }
                        else for(int w=1;w<=(mode==1?20:120);w++)
                        {
                            var l=new LevelDefinition{id="survival",chapter=(int)campaign.arena,order=w};
                            var wave=endless.Generate(w,campaign.arena);
                            for(int i=0;i<trials;i++)
                            {
                                Wave(wave,l);
                                coins+=endless.Reward(campaign.arena,w,wave.Boss?1:0);
                                if(w%endless.lootEvery==0) Add(LootSource.Endless,l);
                            }
                        }
                        Debug.Log($"ECON {chapterName} mode={mode} waves={waves/trials} kills={kills/trials} gold={coins/trials} sale={sales/(float)trials:F1} units={units/(float)trials:F1} minimum={minimum/trials} gear={gear/(float)trials:F1} totalPerWave={(coins+sales)/(float)waves:F1}");
                        Assert.Greater(coins,0);
                        Assert.Greater(gear,0);
                        Assert.That(minimum,Is.InRange(trials,units));
                        Assert.Less((coins+sales)/(float)waves,mode==3?55:33);
                        if(mode==2) Assert.Less(gear/(float)trials,44);
                    }
                }
            }
            finally {Object.DestroyImmediate(rules);}
        }
    }
}

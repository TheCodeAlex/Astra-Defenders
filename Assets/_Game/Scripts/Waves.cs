using System;
using UnityEngine;
using Random=System.Random;

namespace Astra
{
    public enum Breed { Spore, Runner, Armored, Archer, Elite, Boss }

    [Serializable]
    public class EnemyDefinition
    {
        public string prefab;
        public float health,speed,damage,interval,armor;
        public int gold,souls;
        public EnemyDefinition(string key,float health,float speed,float damage,float interval,int gold,int souls,float armor=0)
        {
            this.prefab=key; this.health=health; this.speed=speed; this.damage=damage;
            this.interval=interval; this.gold=gold; this.souls=souls; this.armor=armor;
        }

        public static EnemyDefinition[] Defaults()=>new EnemyDefinition[]{
            new("Spore",50,2.8f,10,1.5f,5,2),
            new("Scorpling",30,4.6f,7,1.2f,4,2),
            new("Golem Earth",140,1.8f,20,2,12,5,.2f),
            new("Gloom",65,2.5f,8,1.8f,8,4),
            new("Grim Reaper",260,2.4f,35,1.8f,25,12),
            new("Scorpion King",1000,1.8f,60,2.5f,100,50)
        };
    }

    [Serializable]
    public class WaveDefinition
    {
        [Min(1)] public int count;
        [Range(1,4)] public int lanes;
        public float bossMultiplier;
        public Vector4 specialPercent;
        public float groupDelay=2.5f;
        [Range(1,3)] public int groupSize=1;
        public bool Boss=>bossMultiplier>0;
        public int Total=>count+(Boss?1:0);
        public static WaveDefinition[] Campaign()
        {
            var waves=new WaveDefinition[20];
            for(int w=1;w<=20;w++)
            {
                int n=8+4*(w-1);
                waves[w-1]=new WaveDefinition {
                    count=w%5==0?(7*n+9)/10:n,
                    lanes=w<=2?1:w<=7?2:w<=14?3:4,
                    groupSize=w<=3?1:w<=14?2:3,
                    bossMultiplier=w switch {5=>1,10=>1.25f,15=>1.5f,20=>2,_=>0},
                    specialPercent=new Vector4(w>=2?25:0,w>=3?15:0,w>=6?15:0,w>=11?10:0)
                };
            }
            return waves;
        }
    }

    public sealed class WavePlan
    {
        public readonly int[] lanes;
        public readonly Breed[] queue;
        public readonly int mask, bossLane;
        public int Lane(int index)=>lanes[index%lanes.Length];

        static void Shuffle<T>(T[] array,Random rng)
        {
            for(int i=array.Length-1;i>0;i--)
            {
                int j=rng.Next(i+1);
                (array[i],array[j])=(array[j],array[i]);
            }
        }

        internal WavePlan(WaveDefinition wave,Random rng,int avoid)
        {
            int[] sides={0,1,2,3};
            lanes=new int[wave.lanes];
            do
            {
                Shuffle(sides,rng);
                mask=0;
                for(int i=0;i<lanes.Length;i++){ lanes[i]=sides[i]; mask|=1<<sides[i]; }
            } while(lanes.Length<4 && mask==avoid);
            queue=new Breed[wave.Total];
            int pos=0;
            for(int i=0;i<4;i++)
            {
                int number=Mathf.RoundToInt(wave.count*wave.specialPercent[i]*.01f);
                for(int j=0;j<number && pos<wave.count;j++) queue[pos++]=(Breed)(i+1);
            }
            // Unassigned slots contain the basic breed. Boss arrives halfway through.
            Shuffle(queue,rng);
            bossLane=-1;
            if(wave.Boss)
            {
                int index=wave.count/2;
                int basic=Array.IndexOf(queue,Breed.Spore);
                queue[basic]=queue[index];
                queue[index]=Breed.Boss;
                bossLane=Lane(index);
            }
        }

        public static WavePlan[] Create(WaveDefinition[] waves,int seed)
        {
            var rng=new Random(seed);
            var plans=new WavePlan[waves.Length];
            int previous=-1,repeat=0;
            for(int i=0;i<waves.Length;i++)
            {
                var plan=new WavePlan(waves[i],rng,repeat>=2?previous:-1);
                plans[i]=plan;
                if(waves[i].Boss) continue;
                repeat=plan.mask==previous?repeat+1:1;
                previous=plan.mask;
            }
            return plans;
        }
    }
}

using UnityEngine;

namespace Astra
{
    [System.Serializable]
    public struct Tier
    {
        public int cost, damage;
        public float cooldown, range, effect;
        public Tier(int c,int d,float t,float r,float e)
        { cost=c; damage=d; cooldown=t; range=r; effect=e; }
    }

    [CreateAssetMenu(menuName="Astra/Rules")]
    public class Rules : ScriptableObject
    {
        public Growth growth=new Growth();
        public int heroHP=100, coreHP=1000, gold=100;
        public float speed=5.5f, dash=5, dashDelay=5, strike=20, reach=3, attackDelay=.7f;
        public float crit=.05f, multiplier=1.5f, respawn=10, protection=2;
        public float goblinHP=50, pace=2.8f, damage=10, hitDelay=1.5f, healthScale=.07f, damageScale=.04f;
        public float preparation=30, interval=15, spawnDelay=2.5f, interact=4, pickup=2.5f;
        public int reward=5, souls=2, bonus=20, extra=5;
        public int[] counts={8,12,16};
        public float freeze=2.5f, jump=4, falloff=.75f;
        public float spellReach=18, spellSpeed=22;
        public Tier[] fire={new(100,25,1.5f,12,2),new(80,36,1.4f,13,2.3f),new(120,50,1.3f,14,2.6f),new(180,70,1.2f,15,3),new(260,100,1.1f,16,3.5f)};
        public Tier[] ice={new(100,12,1.2f,11,.2f),new(80,18,1.1f,12,.25f),new(120,26,1,13,.3f),new(180,38,.9f,14,.4f),new(260,55,.8f,15,.5f)};
        public Tier[] lightning={new(100,22,1.4f,13,2),new(80,32,1.3f,14,3),new(120,45,1.2f,15,4),new(180,64,1.1f,16,5),new(260,90,1,17,6)};
        public Tier[] Tower(int kind) => kind==0 ? fire : kind==1 ? ice : lightning;
    }
}

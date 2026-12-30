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
        public CampaignTuning campaign=new();
        public ModifierSettings modifiers=new ModifierSettings();
        public int heroHP=100, coreHP=1000, gold=100;
        public float speed=5.5f, dash=5, dashDelay=5, strike=20, reach=3, attackDelay=.7f;
        public float crit=.05f, multiplier=1.5f, respawn=10, protection=2;
        public EnemyDefinition[] enemies=EnemyDefinition.Defaults();
        public WaveDefinition[] waves=WaveDefinition.Campaign();
        public int activeLimit=80, seed;
        public float stompInterval=8, warningTime=1.2f, stompDamage=30, stompRadius=4;
        public float healthScale=.07f, damageScale=.04f;
        public float EnemyHP(Breed breed,int wave,WaveDefinition definition=null)=>enemies[(int)breed].health*(1+wave*healthScale)*
            (breed==Breed.Boss?(definition??waves[wave]).bossMultiplier:
                1+Mathf.InverseLerp(8,19,wave)*(breed==Breed.Armored?.36f:breed==Breed.Elite?.32f:.2f));
        public float EnemyDamage(float amount,int wave)=>amount*(1+wave*damageScale);
        public float preparation=30, interval=15, interact=4, pickup=2.5f;
        public int reward=5, souls=2, bonus=20, extra=5, firstClear=35;
        public float freeze=2.5f, jump=4, falloff=.75f;
        public float spellReach=18, spellSpeed=28;
        public Tier[] fire={new(100,27,1.5f,12,2),new(80,36,1.4f,13,2.3f),new(120,50,1.3f,14,2.6f),new(180,64,1.2f,15,2.85f),new(260,84,1.1f,16,3.1f)};
        public Tier[] ice={new(100,18,1.1f,11,.2f),new(80,22,1.05f,12,.25f),new(120,30,1,13,.3f),new(180,43,.9f,14,.4f),new(260,62,.8f,15,.5f)};
        public Tier[] lightning={new(100,27,1.25f,13,2),new(80,34,1.25f,14,3),new(120,45,1.2f,15,4),new(180,64,1.1f,16,5),new(260,90,1,17,6)};
        public Tier[] Tower(int kind) => kind==0 ? fire : kind==1 ? ice : lightning;
    }
}

using UnityEngine;

namespace Astra
{
    [CreateAssetMenu(menuName="Astra/Endless rules")]
    public sealed class EndlessRules : ScriptableObject
    {
        [Min(2)] public int bossEvery=5;
        [Min(1)] public int crowdLimit=64, waveLimit=144;
        public float healthStep=.074f,damageStep=.042f,bossStep=.3f,eliteStep=.65f;
        public float countStep=4,breakTime=12;
        public Vector3 waveGold=new(3,4,5),bossGold=new(9,12,16);
        public Vector3 bonusLimit=new(3,4,5);
        [Min(1)] public int raiseEvery=5,lootEvery=5;
        public int WaveBonus(Battlefield map,int wave)=>
            Mathf.Clamp((wave-1)/Mathf.Max(1,raiseEvery),0,Mathf.RoundToInt(bonusLimit[(int)map]));
        public int Reward(Battlefield map,int wave,int bosses)
        {
            if(wave<1) return 0;
            return Mathf.RoundToInt(waveGold[(int)map]+bossGold[(int)map]*bosses)+WaveBonus(map,wave);
        }
        public int Preview(Battlefield map,int wave)=>Reward(map,wave,wave%bossEvery==0?1:0);

        // One-based wave number. Only this queue survives until the next clear.
        public WaveDefinition Generate(int wave,Battlefield map)
        {
            bool boss=wave%bossEvery==0;
            int count=Mathf.RoundToInt(Mathf.Min(waveLimit,8+(wave-1)*countStep));
            float elite=wave<7?0:Mathf.Min(27,(wave-6)*eliteStep);
            return new WaveDefinition {
                count=boss?Mathf.CeilToInt(.72f*count):count,
                groupSize=wave<4?1:wave<15?2:3,
                groupDelay=Mathf.Max(1.45f,2.5f-.023f*(wave-1)),
                lanes=wave<3?1:wave<8?2:wave<15?3:4,
                bossMultiplier=boss?1+(wave/bossEvery-1)*bossStep:0,
                specialPercent=new Vector4(wave<2?0:21,wave<3?0:map==Battlefield.Caldera?20:15,
                    wave<5?0:map==Battlefield.Pass?20:15,elite)
            };
        }
    }
}

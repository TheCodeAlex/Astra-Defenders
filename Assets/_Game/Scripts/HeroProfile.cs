using UnityEngine;

namespace Astra
{
    // Persistent mastery is separate from the random cards earned in a match.
    [System.Serializable]
    public sealed class HeroProfile
    {
        public const int LevelCap=10;
        public int victories;
        public int[] equipped={-1,-1,-1};
        public int Level=>1+Mathf.Clamp(victories,0,LevelCap-1);
        public bool Max=>Level==LevelCap;
        public bool Unlocked=>Level>=3;
        public bool Has(int id)=>id>=0 && id<6 && equipped[id/2]==id;
        public static int Required(int id)=>id switch {1=>2,3=>4,5=>6,_=>1};
        public bool Toggle(int id)
        {
            if(id<0 || id>=6 || Level<Required(id)) return false;
            equipped[id/2]=Has(id)?-1:id;
            return true;
        }
        public int ExtraHP=>Has(2)?20:0;
        public float Guard=>Has(3)?.14f:0;
        public float Speed=>Has(4)?.08f:0;
        public float Haste=>Has(1)?.15f:0;
        public float Damage=>1+.01f*(Level-1)+(Has(0)?.12f:0);
        public float Recovery=>Has(5)?.8f:1;
        public void Win(){if(victories<int.MaxValue) victories++;}
        public static string Key(int id)=>id switch {
            0=>"Astra.Knight.v1",1=>"Astra.Mage.v1",2=>"Astra.Barbarian.v1",3=>"Astra.Ranger.v1",
            _=>throw new System.ArgumentOutOfRangeException(nameof(id))};
        public static HeroProfile Read(string key)
        {
            var profile=new HeroProfile();
            if(PlayerPrefs.HasKey(key))
            {
                try {JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key),profile);}
                catch(System.ArgumentException){return new HeroProfile();}
            }
            // Older profiles contain a souls field. It never counts towards victories.
            profile.victories=Mathf.Max(0,profile.victories);
            if(profile.equipped==null || profile.equipped.Length!=3) profile.equipped=new[]{-1,-1,-1};
            for(int i=0;i<3;i++)
            {
                int id=profile.equipped[i];
                if(id<0 || id/2!=i || Required(id)>profile.Level) profile.equipped[i]=-1;
            }
            return profile;
        }
        public void Save(string key)
        {
            PlayerPrefs.SetString(key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}

using UnityEngine;

namespace Astra
{
    public readonly struct Spoil
    {
        public readonly int hero,slot,rarity;
        public Spoil(int hero,int slot,int rarity)
        {
            this.hero=hero;this.slot=slot;this.rarity=rarity;
        }
        public bool Valid=>hero>=0 && hero<4 && slot>=0 && slot<3 && rarity>=0 && rarity<3;
        public int Index=>slot*3+rarity;
        public string Model=>$"Spoil{hero}{slot}{rarity}";
        public int Bonus=>(slot==1?10:slot==0?4:3)*(rarity+1);
        public string Trait=>$"+{Bonus}"+(slot==1?" здоровья":slot==0?"% урона":"% скорости атаки");
        public static Spoil Roll(int winner)
        {
            int target=Random.Range(0,6);
            int roll=Random.Range(0,100);
            return new Spoil(target<3?winner:(winner+target-2)%4,Random.Range(0,3),roll<60?0:roll<90?1:2);
        }
    }

    [System.Serializable]
    public sealed class HeroProfile
    {
        public const int LevelCap=10, Step=500, MaxXP=(LevelCap-1)*Step;
        public int victories;
        public int training,smith,tempo,focus,edge,charm;
        [System.NonSerialized] public Favorite favorite;
        [System.NonSerialized] public int petLevel=1;
        public float PetEffect(Favorite kind)=>favorite==kind?PetCollection.Power(kind,petLevel)*.01f:0;
        float KitBoost=>PetEffect(Favorite.Kit);
        public int experience;
        public int Level=>1+experience/Step;
        public bool Max=>Level==LevelCap;
        public bool Unlocked=>Level>=3;
        public string Progress=>Max?"Макс. уровень":$"{experience%Step} / {Step} опыта";
        public const int BaseReward=200;
        public static int CoreBonus(float health)=>Mathf.RoundToInt(180*Mathf.Clamp01(health));
        public static int TowerBonus(int built)=>10*Mathf.Clamp(built,0,12);
        public static int Reward(float health,int built)=>BaseReward+CoreBonus(health)+TowerBonus(built);

        public void Win(int xp)
        {
            if(victories<int.MaxValue) victories++;
            experience+=Mathf.Clamp(xp,0,MaxXP-experience);
        }

        // Old equipped IDs are retained for the first two skills in each group.
        public int[] equipped={-1,-1,-1};
        public static int Group(int id)=>id%6/2;
        public static int Required(int id)=>id switch {1=>2,3=>4,5=>6,6=>5,7=>8,8=>6,9=>9,10=>7,11=>10,_=>1};
        public bool Has(int id)=>id>=0 && id<12 && equipped[Group(id)]==id;
        public bool Toggle(int id)
        {
            if(id<0 || id>=12 || Level<Required(id)) return false;
            equipped[Group(id)]=Has(id)?-1:id;
            return true;
        }

        [System.NonSerialized] public readonly int hero;
        [SerializeField] int[] inventory=new int[9];
        [SerializeField] int[] worn={-1,-1,-1};
        public HeroProfile(int hero=0){this.hero=hero;}
        public int Copies(Spoil item)=>item.Valid && item.hero==hero?inventory[item.Index]:0;
        public int Worn(int slot)=>worn[slot];
        public long ItemCount
        {
            get {long total=0;foreach(int count in inventory) total+=count;return total;}
        }
        public bool ValidInventory()
        {
            if(inventory?.Length!=9 || worn?.Length!=3 || equipped?.Length!=3) return false;
            foreach(int count in inventory) if(count<0) return false;
            for(int i=0;i<3;i++)
                if(worn[i]!=-1 && Copies(new Spoil(hero,i,worn[i]))==0) return false;
            return true;
        }
        public bool Gain(Spoil item)
        {
            if(!item.Valid || item.hero!=hero) return false;
            if(inventory[item.Index]<int.MaxValue) inventory[item.Index]++;
            return true;
        }
        public bool Wear(Spoil item)
        {
            if(Copies(item)==0) return false;
            worn[item.slot]=worn[item.slot]==item.rarity?-1:item.rarity;
            return true;
        }
        public bool RemoveSpare(Spoil item)
        {
            if(Copies(item)==0 || Copies(item)==1 && worn[item.slot]==item.rarity) return false;
            inventory[item.Index]--;
            return true;
        }
        [System.NonSerialized] internal readonly LootAward[] equippedItems=new LootAward[3];
        int Bonus(int slot)=>worn[slot]<0?0:equippedItems[slot]?.Power??new Spoil(hero,slot,worn[slot]).Bonus;
        // Packed beside the original hero JSON so existing strict v2 snapshots still validate.
        [System.NonSerialized] public Studies study=new();
        public Signature Ultimate=>new(this,study.Rank(Studies.Ultimate));
        SkillBonus Active(int group)
        {
            int id=equipped[group];
            return Has(id) && Group(id)==group?new SkillBonus(id,study.Rank(id)):default;
        }
        public int ExtraHP=>(favorite==Favorite.Bear?PetCollection.Power(favorite,petLevel):0)+smith*10+Active(1).hp+Bonus(1);
        public float Guard=>Active(1).guard*.01f+PetEffect(Favorite.Hare);
        public float Speed=>KitBoost+.03f*charm+Active(2).speed*.01f;
        public float Haste=>KitBoost+.04f*tempo+(Active(0).tempo+Active(2).tempo+Bonus(2))*.01f;
        public float Damage=>1+PetEffect(Favorite.Owl)+.04f*edge+.05f*training+.01f*(Level-1)+(Active(0).damage+Bonus(0))*.01f;
        public float Recovery=>(1-PetEffect(Favorite.Fox))*(1-.04f*focus)*(1-Active(2).haste*.01f);
        public static string Key(int id)=>id switch {
            0=>"Astra.Knight.v1",1=>"Astra.Mage.v1",2=>"Astra.Barbarian.v1",3=>"Astra.Ranger.v1",
            _=>throw new System.ArgumentOutOfRangeException(nameof(id))};
        public static HeroProfile Read(string key)
        {
            int owner=0;
            for(int i=1;i<4;i++) if(key==Key(i)) owner=i;
            var p=new HeroProfile(owner);
            if(!PlayerPrefs.HasKey(key)) return p;
            // FromJsonOverwrite leaves fields absent in v1 saves untouched.
            p.experience=-1;
            try {JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key),p);}
            catch(System.ArgumentException){return new HeroProfile(owner);}
            p.training=Mathf.Clamp(p.training,0,VillageLedger.Limit);
            p.edge=Mathf.Clamp(p.edge,0,VillageLedger.Limit);
            p.charm=Mathf.Clamp(p.charm,0,VillageLedger.Limit);
            p.tempo=Mathf.Clamp(p.tempo,0,VillageLedger.Limit);
            p.focus=Mathf.Clamp(p.focus,0,VillageLedger.Limit);
            p.smith=Mathf.Clamp(p.smith,0,VillageLedger.Limit);
            p.victories=Mathf.Max(0,p.victories);
            p.experience=p.experience<0?Mathf.Min(p.victories,LevelCap-1)*Step:Mathf.Min(MaxXP,p.experience);
            if(p.equipped==null || p.equipped.Length!=3) p.equipped=new[]{-1,-1,-1};
            if(p.inventory==null || p.inventory.Length!=9) p.inventory=new int[9];
            if(p.worn==null || p.worn.Length!=3) p.worn=new[]{-1,-1,-1};
            for(int i=0;i<9;i++) p.inventory[i]=Mathf.Max(0,p.inventory[i]);
            for(int i=0;i<3;i++)
            {
                int id=p.equipped[i];
                if(id<0 || id>=12 || Group(id)!=i || Required(id)>p.Level) p.equipped[i]=-1;
                if(p.Copies(new Spoil(owner,i,p.worn[i]))==0) p.worn[i]=-1;
            }
            return p;
        }
        public void Save(string key)
        {
            PlayerPrefs.SetString(key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}

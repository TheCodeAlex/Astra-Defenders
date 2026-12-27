using UnityEngine;

namespace Astra
{
    public enum Lesson { Power, Tempo, Focus, Armor, Weapon, Charm }
    public enum Favorite { None, Kit, Owl, Bear }

    // One account wallet. Round gold stays inside Match and is never exchanged here.
    [System.Serializable]
    public sealed class VillageLedger
    {
        const string Key="Astra.Village.v1";
        public const int Limit=3,HireFee=60;
        public int gold,lastHero;
        public Battlefield lastMap;
        public bool contract;
        public Favorite favorite;
        public bool Choose(Favorite next)
        {
            if((uint)next>(uint)Favorite.Bear || favorite==next) return false;
            favorite=next;
            return true;
        }

        public static int Reward(Battlefield map)=>map switch { Battlefield.Pass=>160,Battlefield.Caldera=>240,_=>100 };
        public static int Experience(Battlefield map,float health,int towers)=>HeroProfile.Reward(health,towers)+50*(int)map;
        public static int HealthPercent(Battlefield map)=>8*(int)map;
        public static int DamagePercent(Battlefield map)=>5*(int)map;
        public static int Price(int rank)=>80+60*rank;

        public static int Rank(HeroProfile hero,Lesson lesson)=>lesson switch
        {
            Lesson.Power=>hero.training,Lesson.Tempo=>hero.tempo,
            Lesson.Focus=>hero.focus,Lesson.Armor=>hero.smith,
            Lesson.Weapon=>hero.edge,Lesson.Charm=>hero.charm,
            _=>Limit
        };

        public bool Improve(HeroProfile hero,Lesson lesson)
        {
            int rank=Rank(hero,lesson);
            if(rank>=Limit || gold<Price(rank) || (lesson==Lesson.Focus && !hero.Unlocked)) return false;
            gold-=Price(rank);
            switch(lesson)
            {
                case Lesson.Power: hero.training++;break;
                case Lesson.Tempo: hero.tempo++;break;
                case Lesson.Focus: hero.focus++;break;
                case Lesson.Armor: hero.smith++;break;
                case Lesson.Weapon: hero.edge++;break;
                case Lesson.Charm: hero.charm++;break;
            }
            return true;
        }

        public bool Hire()
        {
            if(contract || gold<HireFee) return false;
            gold-=HireFee;
            contract=true;
            return true;
        }

        public bool Depart(int hero,Battlefield map)
        {
            lastHero=hero;
            lastMap=map;
            bool hired=contract;
            contract=false;
            return hired;
        }

        public static VillageLedger Read(string key=Key)
        {
            var data=new VillageLedger();
            if(PlayerPrefs.HasKey(key))
            {
                try {JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key),data);}
                catch(System.ArgumentException){return new VillageLedger();}
            }
            data.lastHero=Mathf.Clamp(data.lastHero,0,3);
            data.lastMap=(Battlefield)Mathf.Clamp((int)data.lastMap,0,2);
            if((uint)data.favorite>(uint)Favorite.Bear) data.favorite=Favorite.None;
            data.gold=Mathf.Max(0,data.gold);
            return data;
        }

        public void Save(string key=Key)
        {
            PlayerPrefs.SetString(key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}

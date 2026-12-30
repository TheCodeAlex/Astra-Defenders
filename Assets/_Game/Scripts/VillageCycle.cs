using UnityEngine;

namespace Astra
{
    public enum DayPeriod { Morning, Day, Evening, Night }
    public enum DailyAction { Idle, Walking, Working, Resting, Sleeping, Eating, Talking }

    [CreateAssetMenu(menuName="Astra/Village cycle")]
    public sealed class VillageCycle : ScriptableObject
    {
        [Min(1)] public float minutes=20;
        public float Advance(float hour,float seconds)=>Mathf.Repeat(hour+seconds*.4f/Mathf.Max(1,minutes),24);
        public static DayPeriod Period(float hour)=>hour<5 || hour>=21?DayPeriod.Night:
            hour<9?DayPeriod.Morning:hour<17?DayPeriod.Day:DayPeriod.Evening;
        public static float Lamps(float hour)=>Mathf.SmoothStep(0,1,Mathf.Max(
            Mathf.InverseLerp(16.8f,19.5f,hour),Mathf.InverseLerp(7.5f,5.25f,hour)));
        public static DailyAction Plan(int id,float hour)
        {
            // The watch keeps a night shift. Every other household has a staggered breakfast.
            float h=Mathf.Repeat(hour-id*.14f+(id==2?10:0),24);
            if(h<5.4f || h>=21) return DailyAction.Sleeping;
            if(h<6.45f || h>=12 && h<13 || h>=18 && h<19) return DailyAction.Eating;
            if(h<7 || h>=19 && h<20.3f) return DailyAction.Talking;
            if(h>=20.3f || h>=10.3f && h<10.9f || h>=16.7f && h<18) return DailyAction.Resting;
            return DailyAction.Working;
        }
    }
}

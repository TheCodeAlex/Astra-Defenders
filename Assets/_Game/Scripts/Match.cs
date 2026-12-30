using UnityEngine;

namespace Astra
{
    public sealed class Health
    {
        public float Value {get; private set;}
        public bool Alive => Value>0;
        public Health(float initial) => Value=initial;
        public void Heal(float amount,float cap) {if(Alive) Value=Mathf.Min(cap,Value+amount);}
        // Only the lethal hit can claim a kill.
        public bool Hit(float amount)
        {
            if(!Alive || amount<=0) return false;
            Value=Mathf.Max(0,Value-amount);
            return !Alive;
        }
    }

    public sealed class Plot
    {
        public Vector3 position;
        public bool blocked;
        public int kind=-1, level;
        public float cooldown;
    }

    public enum Phase { Waiting, Fighting, Victory, Defeat }

    public sealed class Match
    {
        readonly Rules rules;
        public readonly Health core;
        public readonly BattleTotals totals=new();
        public readonly int seed;
        public readonly WavePlan[] plans;
        readonly EndlessRules endless;
        readonly Battlefield arena;
        readonly System.Random waveRandom;
        WavePlan generated;
        public int bosses;
        public bool Endless=>endless!=null;
        WaveDefinition generatedWave;
        public WaveDefinition CurrentWave=>generatedWave??rules.waves[wave];
        public WavePlan Plan=>generated??plans[wave];
        public int gold, xp, wave, pending, kills;
        public int earned, souls, built, upgraded;
        public float seconds, dealt;
        public int CoreStage=>core.Value<=rules.coreHP*.25f?3:core.Value<=rules.coreHP*.5f?2:core.Value<=rules.coreHP*.75f?1:0;
        public float timer;
        public Phase phase;
        public bool Finished => phase==Phase.Victory || phase==Phase.Defeat;

        public Match(Rules rules,EndlessRules endless=null,Battlefield arena=Battlefield.Forest)
        {
            this.rules=rules;
            this.endless=endless;
            this.arena=arena;
            seed=rules.seed==0?System.Environment.TickCount:rules.seed;
            plans=Endless?System.Array.Empty<WavePlan>():WavePlan.Create(rules.waves,seed);
            if(Endless) waveRandom=new System.Random(seed);
            PrepareWave();
            core=new Health(rules.coreHP);
            gold=rules.gold;
            timer=rules.preparation;
        }

        void PrepareWave()
        {
            if(!Endless) return;
            generatedWave=endless.Generate(wave+1,arena);
            generated=new WavePlan(CurrentWave,waveRandom,generated?.mask??-1);
        }

        public void StartWave()
        {
            if(phase!=Phase.Waiting || !core.Alive) return;
            phase=Phase.Fighting;
            pending=Plan.queue.Length;
            timer=0;
        }

        public bool Buy(Plot plot,int kind,int expectedLevel)
        {
            if(plot.blocked || Finished || !core.Alive || kind<0 || kind>2 || expectedLevel!=plot.level ||
               (plot.level>0 && plot.kind!=kind)) return false;
            var tiers=rules.Tower(kind);
            if(plot.level>=tiers.Length || gold<tiers[plot.level].cost) return false;
            gold-=tiers[plot.level].cost;
            if(plot.level==0) built++; else upgraded++;
            plot.kind=kind;
            plot.level++;
            if(wave==0) StartWave();
            return true;
        }

        public void Resolve(int living)
        {
            if(Finished) return;
            if(!core.Alive) {phase=Phase.Defeat; pending=0; return;}
            if(phase!=Phase.Fighting || pending!=0 || living!=0) return;
            int stipend=rules.bonus+rules.extra*(Endless?Mathf.Min(20,wave+1):wave+1)+(wave==0?rules.firstClear:0);
            earned+=stipend;
            gold+=stipend;
            if(!Endless && wave+1==plans.Length) phase=Phase.Victory;
            else {wave++; PrepareWave(); phase=Phase.Waiting; timer=rules.interval;}
        }
    }
}

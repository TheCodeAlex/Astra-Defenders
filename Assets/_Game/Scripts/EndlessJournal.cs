using System;
using System.Collections.Generic;

namespace Astra
{
    [Serializable]
    public sealed class EndlessScore
    {
        public string id;
        public Battlefield map;
        public int hero,paid,kills,bosses,gold,seconds;
        public float damage;
        public bool closed,retired,interrupted;
        public bool Valid=>!string.IsNullOrEmpty(id) && (uint)map<3 && (uint)hero<4 &&
            paid>=0 && kills>=bosses && bosses>=0 && gold>=0 && seconds>=0 &&
            damage>=0 && !float.IsInfinity(damage);
        public void Track(Match match)
        {
            kills=match.kills;
            bosses=match.bosses;
            seconds=(int)match.seconds;
            damage=match.dealt;
        }
    }

    [Serializable]
    public sealed class EndlessJournal
    {
        public const int Limit=24;
        public List<EndlessScore> history=new(),records=new();
        public EndlessScore Latest=>history.Count==0?null:history[^1];
        public EndlessScore Best(int hero,Battlefield map)=>records.Find(r=>r.hero==hero && r.map==map);

        public bool Valid()
        {
            if(history==null || records==null || history.Count>Limit || records.Count>12) return false;
            var ids=new HashSet<string>();
            foreach(var r in history)
                if(r==null || !r.Valid || !ids.Add(r.id) || !r.closed && r!=Latest) return false;
            var slots=new HashSet<int>();
            foreach(var r in records)
                if(r==null || !r.Valid || !slots.Add(3*r.hero+(int)r.map)) return false;
            return true;
        }

        public EndlessScore Begin(int hero,Battlefield map)
        {
            if(Latest!=null && !Latest.closed) Latest.closed=Latest.interrupted=true;
            if(history.Count>=Limit) history.RemoveAt(0);
            var run=new EndlessScore{id=Guid.NewGuid().ToString("N"),hero=hero,map=map};
            history.Add(run);
            return run;
        }

        // Records are independent maxima. The actual attempts remain separate.
        void UpdateBest(EndlessScore r)
        {
            var top=Best(r.hero,r.map);
            if(top==null)
            {
                top=new EndlessScore{id="best",hero=r.hero,map=r.map,closed=true};
                records.Add(top);
            }
            top.paid=Math.Max(top.paid,r.paid);
            top.kills=Math.Max(top.kills,r.kills);
            top.seconds=Math.Max(top.seconds,r.seconds);
            top.bosses=Math.Max(top.bosses,r.bosses);
            top.damage=Math.Max(top.damage,r.damage);
            top.gold=Math.Max(top.gold,r.gold);
        }

        public bool Pay(string id,Match match,VillageLedger wallet,EndlessRules config)
        {
            var r=Latest;
            if(r==null || r.closed || r.id!=id || match.phase!=Phase.Waiting ||
                match.wave!=r.paid+1 || match.bosses<r.bosses || !match.Endless) return false;
            int reward=config.Reward(r.map,match.wave,match.bosses-r.bosses);
            int credit=Math.Clamp(reward,0,int.MaxValue-wallet.gold);
            r.paid=match.wave;
            r.gold+=credit;
            wallet.gold+=credit;
            r.Track(match);
            UpdateBest(r);
            return true;
        }

        public bool Finish(string id,Match match,bool retired)
        {
            var r=Latest;
            if(r==null || r.closed || r.id!=id || !match.Endless || match.phase!=Phase.Defeat) return false;
            r.Track(match);
            r.closed=true;
            r.retired=retired;
            UpdateBest(r);
            return true;
        }
    }
}

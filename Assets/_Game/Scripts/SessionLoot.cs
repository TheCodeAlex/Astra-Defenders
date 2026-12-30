using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color HealthColor=new(.1f,1,.36f);
        // Neighbours share the animated model, but every drop keeps its own
        // attraction point and reward. Never merge payouts or health orbs.
        struct Pickup
        {
            public Vector3 position;
            public int gold,souls;
            public List<LootAward> awards;
        }

        sealed class Purse
        {
            public Transform item,coin,wisp;
            public readonly List<FindArt> finds=new();

            public readonly List<Pickup> drops=new(4);
            public int coins,wisps;

            public void SyncIcons()
            {
                if(coin.gameObject.activeSelf!=(coins>0)) coin.gameObject.SetActive(coins>0);
                if(wisp.gameObject.activeSelf!=(wisps>0)) wisp.gameObject.SetActive(wisps>0);

            }
        }
        int pickupCount;
        const float StackRadius=1.65f;
        readonly List<Purse> loot=new();
        readonly List<Transform> orbs=new();
        readonly Stack<Purse> savedCoins=new();
        readonly Stack<Transform> savedOrbs=new();
        float healUntil,lastHeal;
        int gainCoins,gainSouls;
        float gainUntil;
        Material vesselSkin;
        readonly Transform[] healFlashes=new Transform[6];
        float bloomAt=-1;

        void PrepareHealing()
        {
            for(int i=0;i<healFlashes.Length;i++)
            {
                var cross=healFlashes[i]=Symbol(transform,zero,.18f,5,12);
                cross.gameObject.SetActive(false);
            }
        }

        void HealingBloom(Quaternion facing)
        {
            if(bloomAt<0) return;
            float age=(Time.time-bloomAt)/.76f;
            for(int i=0;i<healFlashes.Length;i++)
            {
                var cross=healFlashes[i];
                float t=age-i*.047f;
                bool visible=hp.Alive && t>0 && t<.755f;
                if(cross.gameObject.activeSelf!=visible) cross.gameObject.SetActive(visible);
                if(!visible) continue;
                float angle=i*2.39f+t*1.6f;
                Vector3 point=hero.position+new Vector3(Mathf.Cos(angle)*.93f,.25f+t*2.52f,Mathf.Sin(angle)*.93f);
                cross.SetPositionAndRotation(point,facing);
                cross.localScale=one*(.26f*Mathf.Sin(t*Mathf.PI/.755f));
            }
            if(age>=1) bloomAt=-1;
        }

        Purse NewPurse()
        {
            var p=new Purse{item=new GameObject("Bounty").transform};
            p.item.SetParent(transform,false);
            p.coin=Instantiate(coin,p.item).transform;
            grove.GoldPiece(p.coin);
            p.coin.localPosition=zero;
            p.coin.gameObject.SetActive(true);
            p.wisp=forge.Mount(p.item,"AetherWisp",up*.66f,Quaternion.identity).transform;
            var glow=Symbol(p.wisp,p.wisp.position,.63f,2,1);
            glow.localRotation=Quaternion.identity;
            return p;
        }

        Transform NewVessel()
        {
            var orb=new GameObject("Health Orb").transform;
            orb.SetParent(transform,false);
            var renderer=forge.Mount(orb,"SpringVessel",zero,Quaternion.identity,.83f);
            if(!vesselSkin)
            {
                vesselSkin=new Material(renderer.sharedMaterial){name="Spring enamel"};
                vesselSkin.SetTexture("_EmissionMap",vesselSkin.GetTexture("_BaseMap"));
                vesselSkin.SetColor("_EmissionColor",new Color(.74f,1.3f,.81f));
            }
            renderer.sharedMaterial=vesselSkin;
            var vessel=renderer.transform;
            var aura=Symbol(vessel,vessel.position,1.08f,5,1);
            aura.localRotation=Quaternion.identity;
            Symbol(vessel,vessel.position,.71f,5,4);
            return orb;
        }

        void Drop(Vector3 position,float roll)=>DropReward(position,roll,rules.reward,rules.souls);
        void DropReward(Vector3 position,float roll,int gold,int souls)
        {
            var origin=position+up*.5f;
            Purse p=null;
            float closest=StackRadius*StackRadius;
            foreach(var candidate in loot)
            {
                float distance=(candidate.drops[0].position-origin).sqrMagnitude;
                if(distance>closest) continue;
                p=candidate;
                closest=distance;
            }
            if(p==null)
            {
                p=savedCoins.Count>0?savedCoins.Pop():NewPurse();
                p.item.position=origin;
                p.item.localScale=one;
                p.item.gameObject.SetActive(true);
                loot.Add(p);
            }
            if(nextAwards!=null)
            {

                foreach(var award in nextAwards) ShowFind(p,award);
            }
            p.drops.Add(new Pickup{position=origin,gold=gold,souls=souls,awards=nextAwards});
            nextAwards=null;
            pickupCount++;
            if(gold>0) p.coins++;
            if(souls>0) p.wisps++;
            p.SyncIcons();
            if(roll>=talents.OrbChance) return;
            var orb=savedOrbs.Count>0?savedOrbs.Pop():NewVessel();
            orb.position=position+up*.8f+right*.65f;
            orb.localScale=one;
            orb.gameObject.SetActive(true);
            orbs.Add(orb);
        }

        void AnimateLoot()
        {
            var cameraRotation=view.transform.rotation;
            HealingBloom(cameraRotation);
            float t=Time.time;
            // Only scale the art. Credits and attraction use the original root position.
            Vector3 eye=view.transform.position,focus=hero.position+up*1.12f;
            var sight=(focus-eye).normalized;
            float crowd=Mathf.Lerp(1,.64f,Mathf.InverseLerp(6,32,pickupCount));
            bool protect=hp.Alive && !planning && !match.Finished;
            float SizeAt(Vector3 position)
            {
                if(!protect) return 1;
                float gap=Cross(position-eye,sight).magnitude;
                return Mathf.SmoothStep(.32f,1,Mathf.InverseLerp(.62f,1.94f,gap));
            }
            for(int i=0;i<loot.Count;i++)
            {
                var p=loot[i];
                float phase=t*3+i*2.39f;
                p.item.localScale=one*(crowd*SizeAt(p.item.position+up*.32f));
                p.coin.localRotation=Quaternion.Euler(0,t*122+i*51,0)*Quaternion.Euler(76,0,0);
                p.wisp.localPosition=up*(.68f+Mathf.Sin(phase)*.085f);
                p.wisp.rotation=cameraRotation*Quaternion.Euler(0,0,Mathf.Sin(phase)*12);
                if(p.finds.Count>0) SpinFinds(p,t,phase);
            }
            for(int i=0;i<orbs.Count;i++)
            {
                // Animation never changes the logical attraction point.
                var vessel=orbs[i].GetChild(0);
                orbs[i].localScale=one*Mathf.Max(.63f,SizeAt(orbs[i].position));
                vessel.localPosition=up*(.085f*Mathf.Sin(t*3+i));
                vessel.rotation=cameraRotation;
                vessel.GetChild(1).localRotation=Quaternion.Euler(0,0,t*48);
            }
        }

        void Credit(Pickup p)
        {
            if(p.awards!=null) CollectAwards(p.awards);
            int beforeGold=match.gold,beforeSouls=match.souls;
            talents.Collect(match,p.gold,p.souls);
            if(gainUntil<Time.time){gainCoins=0;gainSouls=0;}
            gainCoins+=match.gold-beforeGold;
            gainSouls+=match.souls-beforeSouls;
            pickupTime=Time.time;
            gainUntil=Time.time+1.05f;
        }

        static bool Attracted(ref Vector3 position,Vector3 target,float radius,float dt)
        {
            Vector3 offset=position-target;
            offset.y=0;
            if(offset.sqrMagnitude>radius*radius) return false;
            position=MoveTowards(position,target,dt*14);
            return (position-target).sqrMagnitude<.25f;
        }

        void UpdateLoot(bool clear,float dt)
        {
            float radius=rules.pickup*(1+talents.Bonus(Talent.Magnet));
            var target=hero.position+up;
            int previousPickups=pickupCount;
            for(int i=loot.Count-1;i>=0;i--)
            {
                var pile=loot[i];
                int count=pile.drops.Count;
                if(!clear && !hp.Alive) continue;
                for(int j=count-1;j>=0;j--)
                {
                    var drop=pile.drops[j];
                    if(!clear && !Attracted(ref drop.position,target,radius,dt))
                    {
                        pile.drops[j]=drop;
                        continue;
                    }
                    Credit(drop);
                    if(drop.awards!=null){HideFinds(pile,drop.awards);}
                    if(drop.gold>0) pile.coins--;
                    if(drop.souls>0) pile.wisps--;
                    pickupCount--;
                    int last=pile.drops.Count-1;
                    if(j!=last) pile.drops[j]=pile.drops[last];
                    pile.drops.RemoveAt(last);
                }
                if(pile.drops.Count>0)
                {
                    if(count!=pile.drops.Count) pile.SyncIcons();
                    var point=pile.drops[0].position;
                    if(pile.item.position!=point) pile.item.position=point;
                    continue;
                }
                pile.item.gameObject.SetActive(false);
                savedCoins.Push(pile);
                loot.RemoveAt(i);
            }
            if(previousPickups>pickupCount) sound.Play(Cue.Gold);
            // PayWave saves the last pickups together with the wave credit.
            if(lootDirty && !(clear && match.Endless && match.core.Alive) &&
                (clear || Time.unscaledTime>=checkpointAt)) CheckpointLoot();
            for(int i=orbs.Count-1;i>=0;i--)
            {
                var orb=orbs[i];
                if(!clear)
                {
                    if(!hp.Alive || hp.Value>=MaxHp) continue;
                    var point=orb.position;
                    bool taken=Attracted(ref point,target,radius,dt);
                    if(orb.position!=point) orb.position=point;
                    if(!taken) continue;
                    float before=hp.Value;
                    hp.Heal(talents.OrbHeal,MaxHp);
                    sound.Play(Cue.Heal);
                    lastHeal=hp.Value-before;
                    bloomAt=Time.time;
                    healUntil=Time.time+1.4f;
                }
                // A wave transition discards every unclaimed healing orb.
                orb.gameObject.SetActive(false);
                savedOrbs.Push(orb);
                orbs.RemoveAt(i);
            }
        }
    }
}

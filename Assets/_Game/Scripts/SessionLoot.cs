using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color HealthColor=new(.1f,1,.36f);
        // A coin and its wisp are a single pickup, even when both hit the hero at once.
        sealed class Purse
        {
            public Transform item,coin,wisp;
            public int gold,souls;
        }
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
            var p=savedCoins.Count>0?savedCoins.Pop():NewPurse();
            p.item.position=position+up*.5f;
            p.gold=gold;p.souls=souls;
            p.item.gameObject.SetActive(true);
            p.wisp.gameObject.SetActive(souls>0);
            p.coin.gameObject.SetActive(gold>0);
            loot.Add(p);
            if(roll>=talents.OrbChance) return;
            var orb=savedOrbs.Count>0?savedOrbs.Pop():NewVessel();
            orb.position=position+up*.8f+right*.65f;
            orb.gameObject.SetActive(true);
            orbs.Add(orb);
        }

        void AnimateLoot()
        {
            var cameraRotation=view.transform.rotation;
            HealingBloom(cameraRotation);
            float t=Time.time;
            for(int i=0;i<loot.Count;i++)
            {
                var p=loot[i];
                float phase=t*3+i*2.39f;
                p.coin.localRotation=Quaternion.Euler(0,t*122+i*51,0)*Quaternion.Euler(76,0,0);
                p.wisp.localPosition=up*(.68f+Mathf.Sin(phase)*.085f);
                p.wisp.rotation=cameraRotation*Quaternion.Euler(0,0,Mathf.Sin(phase)*12);
            }
            for(int i=0;i<orbs.Count;i++)
            {
                // Animation never changes the logical attraction point.
                var vessel=orbs[i].GetChild(0);
                vessel.localPosition=up*(.085f*Mathf.Sin(t*3+i));
                vessel.rotation=cameraRotation;
                vessel.GetChild(1).localRotation=Quaternion.Euler(0,0,t*48);
            }
        }

        void Credit(Purse p)
        {
            int beforeGold=match.gold,beforeSouls=match.souls;
            talents.Collect(match,p.gold,p.souls);
            if(gainUntil<Time.time){gainCoins=0;gainSouls=0;}
            gainCoins+=match.gold-beforeGold;
            gainSouls+=match.souls-beforeSouls;
            pickupTime=Time.time;
            gainUntil=Time.time+1.05f;
            sound.Play(Cue.Gold);
            p.item.gameObject.SetActive(false);
            savedCoins.Push(p);
        }

        bool Attracted(Transform item,float radius,float dt)
        {
            if(!hp.Alive) return false;
            Vector3 offset=item.position-hero.position;
            offset.y=0;
            if(offset.sqrMagnitude>radius*radius) return false;
            item.position=MoveTowards(item.position,hero.position+up,dt*14);
            return (item.position-hero.position-up).sqrMagnitude<.25f;
        }

        void UpdateLoot(bool clear,float dt)
        {
            float radius=rules.pickup*(1+talents.Bonus(Talent.Magnet));
            for(int i=loot.Count-1;i>=0;i--)
            {
                if(!clear && !Attracted(loot[i].item,radius,dt)) continue;
                Credit(loot[i]);
                loot.RemoveAt(i);
            }
            for(int i=orbs.Count-1;i>=0;i--)
            {
                var orb=orbs[i];
                if(!clear)
                {
                    if(hp.Value>=MaxHp || !Attracted(orb,radius,dt)) continue;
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

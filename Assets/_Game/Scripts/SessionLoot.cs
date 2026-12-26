using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Color HealthColor=new(.1f,1,.36f);
        readonly List<(Transform item,int gold,int souls)> loot=new();
        readonly List<Transform> orbs=new();
        readonly Stack<Transform> savedCoins=new();
        float healUntil,lastHeal;

        static void Tint(Transform part,Color color)
        {
            var block=new MaterialPropertyBlock();
            block.SetColor("_BaseColor",color);
            block.SetColor("_EmissionColor",color*.8f);
            part.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        void Drop(Vector3 position,float roll)=>DropReward(position,roll,rules.reward,rules.souls);
        void DropReward(Vector3 position,float roll,int gold,int souls)
        {
            Transform prize;
            if(savedCoins.Count==0)
            {
                prize=Instantiate(coin).transform;
                grove.GoldPiece(prize);
            }
            else prize=savedCoins.Pop();
            prize.position=position+up*.5f;
            prize.gameObject.SetActive(true);
            loot.Add((prize,gold,souls));
            if(roll>=talents.OrbChance) return;
            var orb=Instantiate(coin,position+up*.8f+right*.65f,Quaternion.identity).transform;
            orb.name="Health Orb";
            orb.localScale=one*.78f;
            Tint(orb,new Color(.01f,.75f,.15f));
            var aura=Symbol(orb,orb.position,1.16f,5,1);
            aura.localRotation=Quaternion.identity;
            var circle=Symbol(orb,orb.position,.73f,5,4);
            circle.localRotation=Quaternion.identity;
            foreach(bool vertical in new[]{false,true})
            {
                var bar=Instantiate(coin,orb).transform;
                bar.localPosition=back*.49f;
                bar.localScale=vertical?new Vector3(.16f,.74f,.1f):new Vector3(.74f,.16f,.1f);
                Tint(bar,Color.white);
            }
            orbs.Add(orb);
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
                var prize=loot[i].item;
                prize.rotation=Quaternion.Euler(0,Time.time*131+(i%7)*51,0)*Quaternion.Euler(77,0,0);
                if(!clear && !Attracted(prize,radius,dt)) continue;
                talents.Collect(match,loot[i].gold,loot[i].souls);
                pickupTime=Time.time;
                sound.Play(Cue.Gold);
                prize.gameObject.SetActive(false);
                savedCoins.Push(prize);
                loot.RemoveAt(i);
            }
            for(int i=orbs.Count-1;i>=0;i--)
            {
                var orb=orbs[i];
                orb.rotation=view.transform.rotation;
                if(!clear)
                {
                    if(hp.Value>=MaxHp || !Attracted(orb,radius,dt)) continue;
                    float before=hp.Value;
                    hp.Heal(talents.OrbHeal,MaxHp);
                    sound.Play(Cue.Heal);
                    lastHeal=hp.Value-before;
                    healUntil=Time.time+1.4f;
                }
                // A wave transition discards every unclaimed healing orb.
                Destroy(orb.gameObject);
                orbs.RemoveAt(i);
            }
        }
    }
}

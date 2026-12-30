using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        IEnumerator ElementProbe()
        {
            void Check(bool success,string label)
            {
                if(success) return;
                Application.Quit(187);
                throw new System.InvalidOperationException("Elements "+label);
            }
            Check(isolated && !saveError,"profile");
            if(menu)
            {
                if(captureUI) yield return StartDisplayProbe();
                choice=1;
                Load("Arena_01");
                yield break;
            }
            Debug.Log("ASTRA_QUALITY_OK quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]);
            Check(Resources.Load<Shader>("Confluence").isSupported,"shader");
            match.StartWave();
            match.timer=35;
            hero.SetPositionAndRotation(forward*13,Quaternion.identity);
            yaw=0;pitch=18;
            Foe Place(Breed type,float x,float z)
            {
                var f=CreateEnemy(type,0,0);
                f.body.position=hero.position+right*x+forward*z;
                f.max=500;
                f.hp=new Health(f.max);
                return f;
            }
            var a=Place(Breed.Runner,-3.45f,5.6f);
            var b=Place(Breed.Spore,.95f,7.15f);
            var c=Place(Breed.Armored,5.3f,5.6f);
            var neighbour=Place(Breed.Spore,2.1f,9);
            yield return null;
            Time.timeScale=.2f;
            void Touch(Foe f,ElementType type)=>Infuse(f,type,ElementSource.Tower,40,2.5f,.2f);
            Touch(a,ElementType.Ice);
            Touch(b,ElementType.Lightning);
            Touch(c,ElementType.Ice);
            talents.ranks[(int)Talent.Fire]=1;
            HeroImpact(a,new DamageRoll(40));
            HeroImpact(b,new DamageRoll(40));
            talents.ranks[(int)Talent.Fire]=0;
            talents.ranks[(int)Talent.Spark]=1;
            HeroImpact(c,new DamageRoll(40));
            Check(a.status.Last==Reaction.ThermalShock && a.hp.Value==446,"thermal");
            Check(b.status.Last==Reaction.Overload && b.hp.Value==450 && neighbour.hp.Value==490,"blast");
            Check(c.status.Last==Reaction.Fracture,"fracture");
            Hurt(c,10);
            Check(Mathf.Abs(c.hp.Value-458)<.01f,"armor");
            yield return Capture("Elements",1.14f);
            Check(labelsDrawn==3,"visible labels "+labelsDrawn);
            paused=true;Time.timeScale=0;CursorState();
            float left=c.status.Cooldown;
            yield return Capture("ReactionsGuide",.29f);
            Check(c.status.Cooldown==left,"paused");
            paused=false;Time.timeScale=1;CursorState();
            yield return new WaitForSeconds(.85f);
            Time.timeScale=.2f;
            Touch(a,ElementType.Ice);Touch(a,ElementType.Ice);
            Check(a.status.Frozen.Active,"freeze");
            var boss=Place(Breed.Boss,1.3f,10.8f);
            Touch(boss,ElementType.Lightning);
            Touch(boss,ElementType.Ice);
            Touch(boss,ElementType.Ice);
            Touch(boss,ElementType.Ice);
            Check(!boss.status.Frozen.Active && boss.status.ArmorReduction==.1f,"resistance");
            yield return Capture("Fracture",1.2f);
            Check(labelsDrawn>0,"visible boss label");
            for(int i=0;i<30;i++) ShowReaction(b,Reaction.Overload);
            int count=0;
            foreach(var pulse in pulsesFX) if(pulse!=null && pulse.span>0) count++;
            Check(count==ReactionLimit && activeLines.Count<=LineBudget,"limit");
            Time.timeScale=1;
            yield return new WaitForSeconds(1.05f);
            foreach(var pulse in pulsesFX) Check(pulse.span==0 && !pulse.field.gameObject.activeSelf,"recycle");
            hero.SetPositionAndRotation(back*13,Quaternion.Euler(0,180,0));
            yaw=180;pitch=24;
            talents.ranks[(int)Talent.Spark]=0;
            talents.ranks[(int)Talent.Orbit]=3;
            talents.ranks[(int)Talent.Ice]=1;
            Time.timeScale=.16f;
            yield return null;
            Shoot(0,1);
            Check(bolts[^1].frozen,"ice projectile");
            Check(satellitesHero.Count==3 && Mathf.Abs(Distance(satellitesHero[0].position,hero.position+up)-3.35f)<.03f,"orbit radius");
            yield return Capture("IceFlight",.71f);
            Check(particles[1] && particles[1].particleCount>0,"ice particles");
            Frost(hero.position+back*4.4f+Vector3.left*2.7f);
            yield return Capture("IceBurst",.88f);
            talents.ranks[(int)Talent.Orbit]=0;
            foreach(var orb in satellitesHero) orb.gameObject.SetActive(false);
            int before=loot.Count;
            var kinds=new[]{LootKind.Wood,LootKind.Ore,LootKind.Crystal,LootKind.Chitin,LootKind.Relic};
            for(int j=0;j<kinds.Length;j++)
            {
                var award=new LootAward{kind=kinds[j],source=LootSource.Boss,run="sample",level="probe"};
                nextAwards=new System.Collections.Generic.List<LootAward>{award};
                DropReward(hero.position+back*5.4f+Vector3.left*((j-2)*2.16f+1.6f),1,0,0);
                var art=loot[^1].finds[0];
                Check(art.column.enabled==(j>=3) && art.contour.sharedMaterial.shader.isSupported,"grade "+j);
            }
            Check(loot.Count==before+5,"five ground items");
            yield return Capture("Finds",2.4f);
            UpdateLoot(true,0);
            Check(freeFinds.Count>=5 && loot.Count==0,"released");
            Debug.Log($"ASTRA_ELEMENTS_OK reactions=3 enemies=5 boss=true freeze=true pool={count} pause=true");
            Application.Quit(0);
        }
    }
}
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    // Opt-in regression capture for local desktop builds.
    public partial class Session
    {
        static int step;
        void Awake()
        {
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-astraSmoke")>=0)
                StartCoroutine(Probe());
        }

        IEnumerator Capture(string name,float wait=.8f)
        {
            yield return new WaitForSecondsRealtime(wait);
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Application.dataPath,"..",name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }

        IEnumerator Probe()
        {
            yield return null;
            if(menu)
            {
                yield return new WaitForSecondsRealtime(3);
                yield return Capture("Selection");
                choice=0;
                Load("Arena_01");
                yield break;
            }
            if(plots.Count!=12 || !animator || !animator.isHuman || !animator.runtimeAnimatorController || nearby==null)
            {
                Debug.LogError("ASTRA invalid scene or rig "+choice);
                Application.Quit(2);
                yield break;
            }
            if(step==2)
            {
                yield return MonsterPreview();
                yield break;
            }
            yield return Capture(choice==0?"Knight":"Mage");
            if(choice==0)
            {
                hp.Hit(30);
                var start=hero.position;
                var point=start+hero.forward*3.4f+hero.right*2;
                Drop(point,0f);
                yield return Capture("HealthOrb");
                hero.position=point;
                UpdateLoot(false,1f);
                hero.position=start;
                if(orbs.Count!=0 || hp.Value!=80 || match.core.Value!=rules.coreHP)
                {
                    Debug.LogError("ASTRA orb failed");
                    Application.Quit(6); yield break;
                }
                Debug.Log("ASTRA_ORB_OK");
            }
            if(!Build(nearby,choice,0)) { Application.Quit(3); yield break; }
            hero.position=routes[match.Plan.lanes[0]]*10;
            Time.timeScale=6;
            yield return new WaitForSeconds(12);
            Debug.Log($"ASTRA hero={choice} foes={foes.Count} kills={match.kills} pending={match.pending}");
            if(foes.Count+match.kills==0) {Application.Quit(4); yield break;}
            if(step++==0){choice=1; Load("Arena_01"); yield break;}
            Time.timeScale=1;
            BeginAttack();
            if(!windingUp || bolts.Count>0) {Application.Quit(9); yield break;}
            yield return new WaitForSeconds(.23f);
            if(windingUp || !animator.GetCurrentAnimatorStateInfo(0).IsName("Cast")) {Application.Quit(10); yield break;}
            Debug.Log("ASTRA_CAST_OK");
            yield return Capture("Battle");
            match.xp=45;
            CheckLevel();
            yield return Capture("Cards");
            Pick(2);
            Pick(3);
            if(Time.timeScale!=1 || talents.Level!=3) {Application.Quit(5); yield break;}
            Load("Arena_01");
        }

        IEnumerator MonsterPreview()
        {
            // Fixed positions only in the opt-in capture to compare rigs and URP materials.
            match.wave=19;
            match.StartWave();
            match.timer=15;
            hero.position=forward*15;
            yaw=0; pitch=17;
            float[] x={-4.1f,3.8f,-6.8f,6.6f,-3.9f,.6f};
            float[] z={23,24,26,26,30,28};
            for(int i=0;i<6;i++)
            {
                var f=CreateEnemy((Breed)i,0,0);
                f.body.position=new Vector3(x[i],0,z[i]);
            }
            yield return Capture("Monsters");
            if(foes.Count!=6 || king==null) {Application.Quit(7);yield break;}
            king.body.position=hero.position+forward*3.8f;
            king.slam=rules.warningTime;
            pitch=34;
            yield return Capture("Boss");
            yield return new WaitForSeconds(.65f);
            if(king.windup>0 || hp.Value>=rules.heroHP) {Application.Quit(8);yield break;}
            Debug.Log("ASTRA_BOSS_OK");
            hp=new Health(rules.heroHP);
            immune=4;
            for(int i=(int)Talent.Volley;i<talents.ranks.Length;i++) talents.ranks[i]=1;
            talents.ranks[(int)Talent.Orbit]=3;
            talents.ranks[(int)Talent.Meteor]=3;
            pitch=23;
            hero.position=forward*11;
            Cast();
            yield return Capture("Modifiers",.32f);
            if(falling.Count==0 || satellitesHero.Count!=3 || rainTimer<=0) {Application.Quit(11);yield break;}
            Debug.Log("ASTRA_MODIFIERS_OK");
            Debug.Log("ASTRA_SMOKE_OK");
            Application.Quit(0);
        }
    }
}

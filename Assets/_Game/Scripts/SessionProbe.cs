using System.Collections;
using System.IO;
using UnityEngine;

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

        IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(.8f);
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
            yield return Capture(choice==0?"Knight":"Mage");
            if(!Build(nearby,choice,0)) { Application.Quit(3); yield break; }
            hero.position=new Vector3(0,0,6);
            Time.timeScale=6;
            yield return new WaitForSeconds(12);
            Debug.Log($"ASTRA hero={choice} foes={foes.Count} kills={match.kills} pending={match.pending}");
            if(foes.Count+match.kills==0) {Application.Quit(4); yield break;}
            if(step++==0){choice=1; Load("Arena_01"); yield break;}
            Time.timeScale=1;
            Cast();
            yield return Capture("Battle");
            match.xp=45;
            CheckLevel();
            yield return Capture("Cards");
            Pick(0);
            Pick(1);
            if(Time.timeScale!=1 || talents.Level!=3) {Application.Quit(5); yield break;}
            Debug.Log("ASTRA_SMOKE_OK");
            Application.Quit(0);
        }
    }
}

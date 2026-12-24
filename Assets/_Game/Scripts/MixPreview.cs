using System.Collections;
using System.IO;
using UnityEngine;

namespace Astra
{
    // Installed on the game's own listener only in the opt-in mix check.
    public sealed class MixPreview : MonoBehaviour
    {
        float[] samples;
        int sampleRate,channels;
        volatile int used;
        public void Begin()
        {
            sampleRate=AudioSettings.outputSampleRate;
            samples=new float[sampleRate*2*18];
        }
        void OnAudioFilterRead(float[] data,int count)
        {
            if(samples==null || used+data.Length>samples.Length) return;
            channels=count;
            System.Array.Copy(data,0,samples,used,data.Length);
            used+=data.Length;
        }

        public void Save()
        {
            int length=used;
            if(length==0) throw new System.InvalidOperationException("No samples at the Unity listener");
            string path=Path.Combine(Application.dataPath,"..","Gameplay.wav");
            using var w=new BinaryWriter(File.Create(path));
            void Chunk(string tag)=>w.Write(System.Text.Encoding.ASCII.GetBytes(tag));
            Chunk("RIFF"); w.Write(36+length*2); Chunk("WAVE"); Chunk("fmt ");
            w.Write(16);w.Write((short)1);w.Write((short)channels);w.Write(sampleRate);
            w.Write(sampleRate*2*channels);w.Write((short)(2*channels));w.Write((short)16);
            Chunk("data");w.Write(length*2);
            float peak=0;
            for(int i=0;i<length;i++)
            {
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
                float fade=Mathf.Clamp01((length-i)/(float)(sampleRate*channels));
                w.Write((short)(32767*Mathf.Clamp(samples[i]*fade,-1,1)));
            }
            Debug.Log($"ASTRA_MIX seconds={length/(float)(sampleRate*channels):F2} peak={peak:F4} channels={channels}");
        }
    }

    public partial class Session
    {
        IEnumerator MixCheck()
        {
            yield return null;
            if(menu){choice=1;Load("Arena_01");yield break;}
            var capture=view.gameObject.AddComponent<MixPreview>();
            capture.Begin();
            yield return new WaitForSecondsRealtime(2.5f);
            int lane=match.Plan.lanes[0];
            Build(plots[lane*3+2],1,0);
            hero.position=routes[lane]*27;
            yaw=lane*90;pitch=19;
            yield return new WaitForSecondsRealtime(2);
            for(int i=0;i<8;i++)
            {
                if(talents.Choosing) Pick(2);
                BeginAttack();
                yield return new WaitForSecondsRealtime(.87f);
            }
            yield return new WaitForSecondsRealtime(2);
            capture.Save();
            Application.Quit(0);
        }
    }
}

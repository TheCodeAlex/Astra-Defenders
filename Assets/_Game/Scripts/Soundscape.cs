using UnityEngine;

namespace Astra
{
    public enum Cue { Slash,Cast,Dash,Fire,Ice,Bolt,Hurt,Build,Gold,Heal,Critical,Tap,Horn,Clear,Level,Alarm,Win,Loss }

    // One voice per cue prevents overlapping copies of the same sound during large waves.
    public sealed class Soundscape
    {
        readonly AudioSource calm,battle;
        readonly AudioSource[] channels=new AudioSource[(int)Cue.Loss+1];
        readonly float[] next=new float[(int)Cue.Loss+1];
        readonly float[] gain=new float[(int)Cue.Loss+1];
        readonly float[] pitch={1,1.08f,1,1.12f,1.14f,1.08f,.82f,1.16f,1,1,1,1.32f,1,1,1,.65f,1,1};
        Phase last=Phase.Waiting;
        Preferences settings;
        float mix,weight;
        int variant;
        public float Blend=>mix;
        public bool Ready { get; private set; }=true;
        public AudioSource Voice(Cue c)=>channels[(int)c];

        public Soundscape(GameObject owner,Preferences prefs)
        {
            AudioSource Make(string id,bool loop)
            {
                var clip=Resources.Load<AudioClip>("Audio/"+id);
                if(!clip){Ready=false; Debug.LogError("Missing game audio "+id);}
                var source=owner.AddComponent<AudioSource>();
                source.clip=clip;
                source.playOnAwake=false;
                source.loop=loop;
                source.spatialBlend=0;
                source.volume=0;
                return source;
            }
            settings=prefs;
            calm=Make("Bastion",true); battle=Make("Siege",true);
            for(int i=0;i<channels.Length;i++)
                channels[i]=Make(((Cue)i).ToString(),false);
            calm.Play();
        }

        public void SetMix(Preferences prefs)
        {
            settings=prefs;
            for(int i=0;i<channels.Length;i++) channels[i].volume=gain[i]*Bus((Cue)i);
            MusicVolume();
        }

        float Bus(Cue c)=>settings.master*((int)c>=(int)Cue.Tap?settings.ui:settings.effects);
        void MusicVolume()
        {
            float vol=settings.master*settings.music*weight;
            calm.volume=vol*(1-mix)*.87f;
            battle.volume=vol*mix*.80f;
        }

        public void Tick(Phase phase,bool quiet,float dt)
        {
            if(last!=phase)
            {
                last=phase;
                Play(phase switch {Phase.Fighting=>Cue.Horn,Phase.Victory=>Cue.Win,
                    Phase.Defeat=>Cue.Loss,_=>Cue.Clear});
                if(phase==Phase.Fighting && !battle.isPlaying) battle.Play();
                if(phase==Phase.Victory || phase==Phase.Defeat)
                    for(int i=0;i<(int)Cue.Tap;i++) channels[i].Stop();
            }
            mix=Mathf.MoveTowards(mix,phase==Phase.Fighting?1:0,dt*.65f);
            float target=phase==Phase.Victory||phase==Phase.Defeat?.16f:quiet?.53f:1;
            weight=Mathf.MoveTowards(weight,target,dt*1.6f);
            MusicVolume();
        }

        public bool Play(Cue cue,float distance=0)
        {
            int i=(int)cue;
            float now=Time.unscaledTime;
            if(next[i]>now || Bus(cue)<=0 || !channels[i].clip) return false;
            bool tower=cue==Cue.Fire || cue==Cue.Bolt || cue==Cue.Ice;
            next[i]=now+(cue==Cue.Critical?.40f:tower?.28f:cue==Cue.Tap?.055f:cue==Cue.Hurt?.34f:cue==Cue.Gold?.12f:.16f);
            var channel=channels[i];
            float level=cue switch {
                Cue.Critical=>.31f,Cue.Tap=>.24f,Cue.Gold=>.22f,Cue.Heal=>.36f,Cue.Alarm=>.51f,
                Cue.Horn=>.38f,Cue.Slash or Cue.Cast=>.39f,Cue.Hurt=>.37f,
                Cue.Win or Cue.Loss=>.64f,_=>tower?.29f:.42f
            };
            gain[i]=level*Mathf.Lerp(1,.17f,Mathf.InverseLerp(6,40,distance));
            channel.volume=gain[i]*Bus(cue);
            channel.pitch=pitch[i]*(tower||cue==Cue.Slash||cue==Cue.Cast||cue==Cue.Critical?1f+((variant++%5)-2)*.026f:1);
            channel.Play();
            return true;
        }
    }
}

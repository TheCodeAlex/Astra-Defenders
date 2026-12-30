using System;
using UnityEngine;

namespace Astra
{
    [Serializable]
    public sealed class Preferences
    {
        public const string Key="Astra.Preferences.v1";
        public const float Near=8.5f,Far=20f;
        public float master=.8f,music=.5f,effects=.78f,ui=.72f,sensitivity=1,zoom=Near;
        public float shake;
        public int width,height,quality=2;
        // Zero in existing JSON when overwritten onto a legacy reader.
        [SerializeField] int qualityVersion=1;
        public bool fullscreen,showFPS;
        public Preferences Copy()=>(Preferences)MemberwiseClone();
        static float Limit(float v,float min,float max,float fallback)=>
            float.IsNaN(v)||float.IsInfinity(v)?fallback:Mathf.Clamp(v,min,max);

        public void Clamp()
        {
            master=Limit(master,0,1,.8f);
            music=Limit(music,0,1,.5f);
            effects=Limit(effects,0,1,.78f);
            ui=Limit(ui,0,1,.72f);
            zoom=Limit(zoom,Near,Far,Near);
            sensitivity=Limit(sensitivity,.25f,2.5f,1);
            shake=Limit(shake,0,1,0);
            quality=Mathf.Clamp(quality,0,QualitySettings.names.Length-1);
            if(width<640 || height<360 || width>16384 || height>16384) width=height=0;
        }

        public static Preferences Read(string key=Key)
        {
            var result=new Preferences();
            if(PlayerPrefs.HasKey(key))
            {
                try
                {
                    result.qualityVersion=0;
                    JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key),result);
                    if(result.qualityVersion==0 && result.quality==1)
                        result.quality=2; // PC used to be the second entry.
                    result.qualityVersion=1;
                }
                catch(ArgumentException){ result=new Preferences(); }
            }
            result.Clamp();
            return result;
        }

        public void Write(string key=Key)
        {
            Clamp();
            PlayerPrefs.SetString(key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static float Scroll(float current,float wheel)
        {
            // Input System reports either steps or native Windows wheel units.
            float steps=Mathf.Abs(wheel)>=120?wheel/120f:Mathf.Clamp(wheel,-1,1);
            return Mathf.Clamp(current-steps,Near,Far);
        }
    }
}

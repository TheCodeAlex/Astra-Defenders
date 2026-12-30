using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Astra
{
    // One world camera serves both the hero stage and the village. The portrait
    // camera renders UI textures and must never inherit the world post effects.
    public partial class Session
    {
        enum Place { Stage, Village, Forest, Pass, Caldera }
        readonly struct LightRig
        {
            public readonly Color sky, horizon, ground, sun, mist;
            public readonly float power, elevation, bearing, near, far, contrast, saturation, bloom;
            public LightRig(uint sky,uint horizon,uint ground,uint sun,float power,float elevation,float bearing,
                uint mist,float near,float far,float contrast,float saturation,float bloom)
            {
                this.sky=Rgb(sky);this.horizon=Rgb(horizon);this.ground=Rgb(ground);
                this.sun=Rgb(sun);this.power=power;this.elevation=elevation;this.bearing=bearing;
                this.mist=Rgb(mist);this.near=near;this.far=far;
                this.contrast=contrast;this.saturation=saturation;this.bloom=bloom;
            }
            static Color Rgb(uint hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        }

        static LightRig LightingFor(Place place)=>place switch
        {
            Place.Stage   => new(0x99b9eb,0x8292ae,0x55475d,0xffedce,1.30f,46,-37,0x162e45,5,31,5,4,.13f),
            Place.Village => new(0xadc9ea,0x9b8e88,0x624b4d,0xffd69a,1.60f,37,-49,0x84a8ae,17,50,7,5,.16f),
            Place.Pass    => new(0xb2d5ff,0x809cc6,0x4c5579,0xcce9ff,1.46f,39,39,0xaacde4,23,85,7,-4,.10f),
            Place.Caldera => new(0x9586ac,0x8c5c67,0x773832,0xffad73,1.62f,32,-62,0x954946,24,83,8,7,.21f),
            _             => new(0xa6c8ee,0x7d978e,0x534940,0xffdfaa,1.62f,41,-38,0x92bdb1,23,91,8,6,.14f)
        };

        readonly System.Collections.Generic.List<ParticleSystem> weather=new(2);
        float ParticleDensity=>activeQuality switch {0=>.36f,1=>.62f,2=>.84f,_=>1f};
        Place activePlace;
        int activeQuality=-1;
        Volume worldVolume;
        VolumeProfile worldProfile;
        ColorAdjustments grade;
        Bloom glare;
        Vignette vignette;

        void ApplyLighting(Place place)
        {
            int quality=QualitySettings.GetQualityLevel();
            if(worldVolume && activePlace==place && activeQuality==quality) return;
            if(!worldVolume)
            {
                worldProfile=ScriptableObject.CreateInstance<VolumeProfile>();
                grade=worldProfile.Add<ColorAdjustments>();
                glare=worldProfile.Add<Bloom>();
                vignette=worldProfile.Add<Vignette>();
                worldProfile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
                worldVolume=gameObject.AddComponent<Volume>();
                worldVolume.isGlobal=true;
                worldVolume.priority=10;
                worldVolume.sharedProfile=worldProfile;
            }
            activeQuality=quality;
            activePlace=place;
            RefreshTownLights();
            foreach(var system in weather)
            {
                var emission=system.emission;
                emission.rateOverTime=(menu?5:Terrain==Battlefield.Pass?165:58)*ParticleDensity;
            }
            var rig=LightingFor(place);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=rig.sky;
            RenderSettings.ambientEquatorColor=rig.horizon;
            RenderSettings.ambientGroundColor=rig.ground;
            RenderSettings.fogColor=view.backgroundColor=rig.mist;
            RenderSettings.fogStartDistance=rig.near;
            RenderSettings.fogEndDistance=rig.far;
            var sun=RenderSettings.sun;
            if(sun)
            {
                sun.transform.rotation=Quaternion.Euler(rig.elevation,rig.bearing,0);
                sun.color=rig.sun;
                sun.intensity=rig.power;
                sun.shadowStrength=place==Place.Pass?.78f:.87f;
            }
            var cameraData=view.GetUniversalAdditionalCameraData();
            bool heat=place==Place.Caldera && quality>=2;
            cameraData.requiresColorTexture=heat;
            if(grove && place==Place.Caldera) grove.SetHeat(quality);
            cameraData.renderPostProcessing=quality>0;
            cameraData.antialiasing=quality>=2?AntialiasingMode.SubpixelMorphologicalAntiAliasing:
                quality==1?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.None;
            cameraData.antialiasingQuality=quality>=3?AntialiasingQuality.High:AntialiasingQuality.Medium;
            grade.contrast.Override(rig.contrast);
            grade.saturation.Override(rig.saturation);
            glare.threshold.Override(1.04f);
            glare.intensity.Override(quality>=2?rig.bloom:0);
            glare.scatter.Override(.46f);
            glare.highQualityFiltering.Override(quality>=3);
            vignette.intensity.Override(place==Place.Stage?.21f:.115f);
            vignette.smoothness.Override(.38f);
            if(place==Place.Village) LightVillage();
        }

        void ReleaseLighting()
        {
            if(windowGlass) Destroy(windowGlass);
            if(windowMap) Destroy(windowMap);
            if(!worldProfile) return;
            if(worldVolume) worldVolume.sharedProfile=null;
            foreach(var component in worldProfile.components) Destroy(component);
            worldProfile.components.Clear();
            Destroy(worldProfile);
        }
    }
}

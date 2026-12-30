Shader "Astra/Glade"
{
    Properties { _Biome("Landscape",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V {float4 p:POSITION;};
            float _Biome;
            struct F {float4 p:SV_POSITION;float3 world:TEXCOORD0;float fog:TEXCOORD1;};
            F Vert(V v)
            {
                F f;f.world=TransformObjectToWorld(v.p.xyz);
                f.p=TransformWorldToHClip(f.world);
                f.fog=ComputeFogFactor(f.p.z);return f;
            }
            float Hash(float2 p)
            {
                float3 t=frac(p.xyx*float3(.1031,.1030,.0973));
                t+=dot(t,t.yzx+33.33);
                return frac((t.x+t.y)*t.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p),u=frac(p);
                u=u*u*(3-2*u);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),u.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),u.x),u.y);
            }
            half4 Frag(F f):SV_Target
            {
                float2 p=f.world.xz;
                float road=min(abs(p.x),abs(p.y));
                float edges=smoothstep(33,50,max(abs(p.x),abs(p.y)));
                float patches=Noise(p*.20)*.69+Noise(p*.77)*.25+Noise(p*2.7)*.06;
                float sun=smoothstep(.35,.7,patches+.09*Noise(p*.32+_Time.y*.045)-edges*.20);
                half3 grass=lerp(half3(.043,.185,.115),half3(.237,.43,.105),sun);
                grass=lerp(grass,half3(.35,.29,.135),1-smoothstep(2.58,3.55+.87*patches,road));
                if(_Biome>1.5)
                {
                    float fissure=abs(Noise(p*.24+patches*.36)-.5);
                    float flow=Noise(p*.11);
                    float heat=(1-smoothstep(.002,.026,fissure))*smoothstep(.38,.62,flow);
                    grass=lerp(half3(.048,.028,.052),half3(.22,.073,.059),sun);
                    // Broken basalt edges with a slow, lighter current in the fissure.
                    float crust=Noise(p*3.8)*.04;
                    float band=1-smoothstep(.016,.09,fissure+crust);
                    float current=Noise(p*.9+float2(0,-_Time.y*.52));
                    grass*=.8+.26*floor(patches*5)*.25;
                    grass+=half3(.58,.066,.013)*band*flow;
                    grass+=lerp(half3(1.35,.105,.006),half3(2.5,.75,.085),current*current)*heat;
                }
                else if(_Biome>.5)
                {
                    // Wind pulls a thin veil of snow over fixed ridges.
                    float ridge=Noise(float2(p.x*.32,p.y*1.35)+patches);
                    float veil=Noise(float2(p.x*.17-_Time.y*.45,p.y*.84)+ridge*.38);
                    grass=lerp(half3(.15,.32,.55),half3(.65,.82,.95),sun);
                    grass+=half3(.095,.12,.14)*smoothstep(.57,.84,veil)*ridge;
                }
                else
                {
                    // Large moving patches of light, independent of the grass texture.
                    float canopy=Noise(p*.105+float2(.026,.013)*_Time.y);
                    float dapple=smoothstep(.32,.68,canopy+Noise(p*.64)*.18);
                    grass*=lerp(half3(.54,.75,.81),half3(1.11,1.02,.87),dapple);
                    float2 q=p-sign(p.x)*float2(16,13);
                    float shore=length(q/float2(4.4,2.95))+.23*(patches-.5);
                    if(shore<1.17)
                    {
                        float t=_Time.y;
                        float rings=length(q-float2(1.5,.4));
                        float wave=sin(p.y*11+t*2+Noise(p*1.4-t*.36)*6);
                        float ripple=sin(22*rings-4*t)*saturate(1-rings*.39);
                        float glint=smoothstep(.84,1.08,wave+.44*ripple)*Noise(p*2+t*.25);
                        float fresnel=1-saturate(GetWorldSpaceNormalizeViewDir(f.world).y);
                        half3 water=lerp(half3(.009,.10,.135),half3(.055,.4,.35),smoothstep(.26,1,shore));
                        water+=half3(.31,.53,.78)*fresnel*fresnel+half3(.48,.81,.82)*glint;
                        water+=half3(.31,.64,.59)*(1-smoothstep(.012,.053,abs(shore-.95+.018*wave)));
                        grass=lerp(water,lerp(half3(.23,.25,.125),grass,smoothstep(1,1.17,shore)),smoothstep(.975,1,shore));
                    }
                }
                Light light=GetMainLight(TransformWorldToShadowCoord(f.world));
                grass*=lerp(half3(.43,.58,.67),half3(1,1,1),light.shadowAttenuation);
                return half4(MixFog(grass,f.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

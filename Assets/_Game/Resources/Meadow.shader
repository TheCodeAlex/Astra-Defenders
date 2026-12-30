Shader "Astra/Meadow"
{
    Properties { _BaseMap("Palette",2D)="white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct V {float4 p:POSITION;float2 uv:TEXCOORD0;};
            struct F {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 info:TEXCOORD1;};
            F Vert(V v)
            {
                F f;
                float3 w=TransformObjectToWorld(v.p.xyz);
                float t=_Time.y;
                float gust=sin(dot(w.xz,float2(.58,.27))-t*2.35);
                float breeze=sin(dot(w.xz,float2(1.7,-.83))-t*3.86);
                float bend=v.uv.y*(.085+.18*gust+.069*breeze);
                w.xz+=float2(bend,bend*.44);
                f.world=w;
                f.p=TransformWorldToHClip(w);
                f.info=float3(v.uv,ComputeFogFactor(f.p.z));
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                half3 col=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,float2(f.info.x,.5)).rgb;
                half tip=saturate(f.info.y*3.1);
                Light sun=GetMainLight(TransformWorldToShadowCoord(f.world));
                half3 light=half3(.34,.44,.47)+sun.color*sun.shadowAttenuation*.59;
                if(f.info.x<.1) col*=lerp(half3(.24,.36,.33),half3(1.22,1.08,.82),tip);
                return half4(MixFog(col*light,f.info.z),1);
            }
            ENDHLSL
        }
    }
}

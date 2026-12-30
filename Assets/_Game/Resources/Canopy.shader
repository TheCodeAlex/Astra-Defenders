Shader "Astra/Canopy"
{
    Properties { _BaseMap("Palette",2D)="white" {} }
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
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct V {float4 p:POSITION;float2 uv:TEXCOORD0;float3 normal:NORMAL;};
            struct F {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 info:TEXCOORD1;half3 n:TEXCOORD2;};
            F Vert(V v)
            {
                F f;
                float3 w=TransformObjectToWorld(v.p.xyz);
                // Only crown vertices have negative V. Coincident vertices share the same offset.
                float gust=sin(dot(w.xz,float2(.19,.09))-_Time.y*1.35);
                float ripple=sin(dot(w.xz,float2(.58,.27))-_Time.y*2.35);
                w.xz+=float2(1,.44)*max(0,-v.uv.y)*(.13*gust+.034*ripple);
                f.world=w;
                f.n=TransformObjectToWorldNormal(v.normal);
                f.p=TransformWorldToHClip(w);
                f.info=float3(v.uv,ComputeFogFactor(f.p.z));
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                half3 col=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,float2(f.info.x,.5)).rgb;
                Light sun=GetMainLight(TransformWorldToShadowCoord(f.world));
                half3 lit=SampleSH(f.n)+sun.color*sun.shadowAttenuation*saturate(dot(f.n,sun.direction));
                return half4(MixFog(col*lit,f.info.z),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

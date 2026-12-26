Shader "Astra/Sightline"
{
    Properties
    {
        _BaseMap("Surface",2D)="white" {}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _Focus("Hero centre",Vector)=(0,1,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Focus;
            CBUFFER_END
            struct V { float4 pos:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct F { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float3 world:TEXCOORD2; };
            F Vert(V v)
            {
                F f;
                f.world=TransformObjectToWorld(v.pos.xyz);
                f.pos=TransformWorldToHClip(f.world);
                f.n=TransformObjectToWorldNormal(v.n);
                f.uv=v.uv;
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                float3 n=normalize(f.n);
                float3 eye=GetWorldSpaceNormalizeViewDir(f.world);
                float rim=pow(1-saturate(dot(eye,n)),3);
                float3 toHero=_Focus.xyz-_WorldSpaceCameraPos;
                float gap=length(cross(eye,toHero));
                float peripheral=smoothstep(1.05,3.8,gap);
                half3 col=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,f.uv).rgb*_BaseColor.rgb;
                col*=.36+.65*saturate(dot(n,float3(.34,.8,-.4)));
                col=lerp(col,half3(.87,.41,1),rim*.73);
                return half4(col,.078+.6*peripheral+.29*rim);
            }
            ENDHLSL
        }
    }
}

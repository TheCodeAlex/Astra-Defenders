Shader "Astra/Heat"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            struct V {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
            struct F {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 shape:TEXCOORD1;};
            F Vert(V v)
            {
                F f; f.world=TransformObjectToWorld(v.p.xyz);
                f.pos=TransformWorldToHClip(f.world);
                f.shape=float4(TransformObjectToWorldNormal(v.n),v.uv.y);
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(f.pos);
                float3 eye=_WorldSpaceCameraPos-f.world;
                float h=f.shape.w;
                float coverage=smoothstep(.0,.13,h)*(1-smoothstep(.24,1,h));
                coverage*=smoothstep(.07,.61,dot(normalize(eye),f.shape.xyz));
                coverage*=smoothstep(2,5,length(eye))*(1-smoothstep(21,38,length(eye)));
                // Keep the construction view, reticle and hero unobstructed.
                coverage*=smoothstep(.11,.23,length(uv-float2(.48,.52)))*(1-unity_OrthoParams.w);
                clip(coverage-.015);
                float t=_Time.y;
                float a=dot(f.world.xz,float2(4.4,2.7));
                float wave=sin(a+sin(a*1.7+h*21-t*7)+h*9-t*3);
                float2 shift=float2(wave*.0024,.0016*cos(h*16-t*4.1+a));
                half3 col=SampleSceneColor(saturate(uv+shift*coverage));
                return half4(col+half3(.085,.012,.001)*(1-h),.69*coverage);
            }
            ENDHLSL
        }
    }
}

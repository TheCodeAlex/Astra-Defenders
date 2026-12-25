Shader "Astra/Ward"
{
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Back Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 p:POSITION;float3 n:NORMAL; float2 uv:TEXCOORD0;};
            struct F {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
            F Vert(V v)
            {
                F f;f.world=TransformObjectToWorld(v.p.xyz);
                f.p=TransformWorldToHClip(f.world);
                f.n=TransformObjectToWorldNormal(v.n);
                f.uv=v.uv;
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                float t=_Time.y;
                float edge=1-saturate(dot(normalize(f.n),GetWorldSpaceNormalizeViewDir(f.world)));
                edge*=edge;
                float2 p=float2(f.uv.x*16+t*.23,f.uv.y*8);
                float2 tiles=abs(frac(p)-.5);
                float grid=1-smoothstep(.01,.038,abs(tiles.x+tiles.y-.5));
                float spark=saturate(1-abs(frac(f.uv.y-t*.48)-.5)*12);
                float alpha=.035+edge*.91+(.08+.45*spark)*grid+.11*spark;
                return half4(1,.57+.31*edge,.12+.4*edge,alpha);
            }
            ENDHLSL
        }
    }
}

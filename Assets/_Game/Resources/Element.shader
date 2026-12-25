Shader "Astra/Element"
{
    Properties { _School("School",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _School;
            CBUFFER_END
            struct V {float4 p:POSITION;float3 n:NORMAL;};
            struct F {float4 p:SV_POSITION;float3 local:TEXCOORD0;float3 normal:TEXCOORD1;float3 world:TEXCOORD2;};
            F Vert(V v)
            {
                F f;f.local=v.p.xyz*2;
                f.world=TransformObjectToWorld(v.p.xyz);
                f.normal=TransformObjectToWorldNormal(v.n);
                f.p=TransformWorldToHClip(f.world);
                return f;
            }
            float cells(float3 p)
            {
                return dot(sin(p),cos(p.yzx))*.3333;
            }
            half4 Frag(F f):SV_Target
            {
                float t=_Time.y;
                float3 p=f.local;
                float3 n=normalize(f.normal);
                float rim=1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(f.world)));
                if(_School<.5)
                {
                    float3 q=p*4+float3(0,t*2,-t*5);
                    float heat=cells(q+cells(q*1.6)*2)+.36*cells(q*2.7-t)+.14*cells(q*5.7+t);
                    float molten=saturate(.58+heat*.86-rim*.23);
                    float3 col=lerp(float3(.82,.024,.002),float3(1.6,.34,.005),smoothstep(.08,.51,molten));
                    col=lerp(col,float3(2,1.35,.43),smoothstep(.54,.96,molten));
                    return half4(col+float3(1,.53,.09)*rim*rim,1);
                }
                if(_School<1.5)
                {
                    float plane=dot(n,normalize(float3(.4,.8,-.52)))*.5+.5;
                    float glint=pow(saturate(1-abs(p.z+.5*sin(5*t))*3),5);
                    return half4(lerp(float3(.006,.17,.62),float3(.37,1.1,1.5),plane)+rim*.51+glint*.56,1);
                }
                float flux=abs(cells(4*p+t)+.24*cells(13*p-5*t));
                float arc=1-smoothstep(.018,.087,flux);
                float3 tint=_School<2.5?float3(.42,.055,1):float3(.94,.01,.095);
                return half4(tint*(.27+rim+1.3*arc)+.9*arc+.54*rim*rim,1);
            }
            ENDHLSL
        }
    }
}

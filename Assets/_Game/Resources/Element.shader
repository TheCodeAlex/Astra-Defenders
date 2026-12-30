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
                // Feather only friendly orbs when they cross the near camera plane.
                float depth=-TransformWorldToView(f.world).z;
                if(_School<2.5 && depth<3.8)
                    clip(smoothstep(.8,3.8,depth)-frac(dot(floor(f.p.xy),float2(.75488,.56984)))-.0001);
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
                    float furrow=abs(cells(q*1.3+heat*2)+cells(q*3.1+t)*.19);
                    float veins=(1-smoothstep(.018,.075,furrow))*smoothstep(.2,.7,molten);
                    col+=float3(.64,.64,.34)*veins;
                    return half4(col+float3(1,.42,.045)*rim*rim,1);
                }
                if(_School<1.5)
                {
                    float plane=dot(n,normalize(float3(.4,.8,-.52)))*.5+.5;
                    float inner=abs(cells(p*3.7+n*.58)+.16*cells(p*9+t));
                    float crack=1-smoothstep(.009,.025+fwidth(inner),inner);
                    float glint=1-smoothstep(.025,.19,abs(p.z+.36*p.y-1.6*sin(3*t)));
                    float3 ice=lerp(float3(.005,.061,.36),float3(.18,.92,1.28),plane*plane);
                    ice+=float3(.74,1,1.3)*(crack*.39+glint*.77+rim*rim*.69);
                    return half4(ice,1);
                }
                float flux=abs(cells(4*p+t)+.24*cells(13*p-5*t));
                float arc=1-smoothstep(.018,.087,flux);
                float3 tint=_School<2.5?float3(.42,.055,1):float3(.94,.01,.095);
                if(_School<2.5)
                {
                    float pulse=.5+.5*sin(11*t);
                    float charge=pow(1-rim,6)*(.35+.37*pulse);
                    tint=lerp(tint,float3(.26,.46,1.5),pulse*.6);
                    return half4(tint*(.25+rim+1.25*arc)+float3(.83,.9,1.27)*(arc+charge),1);
                }
                return half4(tint*(.27+rim+1.3*arc)+.9*arc+.54*rim*rim,1);
            }
            ENDHLSL
        }
    }
}

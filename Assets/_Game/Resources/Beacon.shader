Shader "Astra/Beacon"
{
    Properties
    {
        _Tint("Heart", Color)=(.08,.75,1,1)
        _Stage("Damage stage",Float)=0
        _Hit("Impact",Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Stage, _Hit;
            CBUFFER_END
            struct V {float4 p:POSITION; float3 n:NORMAL;};
            struct F {float4 p:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2;};
            F Vert(V v)
            {
                F f; f.local=v.p.xyz;
                f.world=TransformObjectToWorld(v.p.xyz);
                f.normal=TransformObjectToWorldNormal(v.n);
                f.p=TransformWorldToHClip(f.world);
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                float3 n=normalize(f.normal);
                float3 eye=GetWorldSpaceNormalizeViewDir(f.world);
                float3 p=f.local;
                float t=_Time.y;
                float rim=1-saturate(abs(dot(eye,n)));
                float face=saturate(.38+dot(n,float3(.53,.44,.28)));
                float cut=frac(atan2(p.x,p.z+.00001)*.95493+.5);
                float edge=1-smoothstep(.002,.021,abs(cut-.5));
                float glow=pow(saturate(1-abs(p.y+.17)),3);
                float shimmer=.5+.5*sin(p.y*6+t*(2+_Stage*.6)+dot(n,eye)*4);
                float3 col=_Tint.rgb*(.18+face*.82+.6*glow+shimmer*.25);
                col+=float3(.75,.95,1)*(.35*pow(rim,2)+edge*.37+.2*glow);
                float belt=abs(p.y+.17);
                col=lerp(col,float3(1,.64,.14),1-smoothstep(.011,.026,belt));
                // Damaged facets keep fixed fissures as the crystal rotates.
                if(_Stage>.5)
                {
                    float q=dot(p,float3(5,3,-4));
                    float jag=abs(frac(q*.68)-.5)+.39*abs(frac(q*2.35)-.5);
                    float d=abs(p.y+.23-jag*.48);
                    if(_Stage>1.5) d=min(d,abs(p.z+.23*p.y+.45*jag-.2));
                    if(_Stage>2.5) d=min(d,abs(p.x+.41*p.y-.32*jag));
                    float aa=min(.03,fwidth(d));
                    col*=.22+.78*smoothstep(.02,.04+aa,d);
                    col+=float3(1.7,.78,.23)*(1-smoothstep(.004,.012+aa,d))*(.74+.26*sin(t*7));
                }
                return half4(col+float3(1,.67,.24)*_Hit,1);
            }
            ENDHLSL
        }
    }
}

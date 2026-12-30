Shader "Astra/RawGoods"
{
    Properties { _BaseMap("Palette",2D)="white"{} _Type("Kind",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Type;
            CBUFFER_END
            struct V {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
            struct O {float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
            O Vert(V v)
            {
                O o;
                o.clip=TransformObjectToHClip(v.p.xyz);
                o.p=v.p.xyz;
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                return o;
            }
            float grain(float3 p)
            {
                return sin(p.x*3.1+sin(p.y*1.7)+p.z)+.48*cos(p.y*4.2-p.x)+.26*sin(p.x*8+p.z*6);
            }
            half4 Frag(O i):SV_Target
            {
                float3 n=normalize(i.n);
                float3 p=i.p;
                float3 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                float face=.68+.6*saturate(dot(n,normalize(float3(-.44,.88,-.55))));
                float edge=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(p)))),3);
                if(_Type<.5)
                {
                    float bark=sin(37*(p.y+.36*p.x)+4*grain(float3(p.xy*3,p.z*.7)));
                    float ring=sin(56*length(p.xy-float2(.12,.4))+1.4*grain(p*4));
                    float wood=lerp(bark,ring,step(.69,abs(TransformWorldToObjectNormal(n).z)));
                    c=lerp(c,float3(.64,.26,.075),.17);
                    c*=1.08+.17*wood-.19*step(.81,wood);
                }
                else
                {
                    float veins=abs(grain(p*2.7));
                    float speck=grain(floor(p*32));
                    float seam=1-smoothstep(.04,.12,veins);
                    bool metal=i.uv.x>.16;
                    c=lerp(c,metal?float3(1,.51,.07):float3(.13,.21,.35),.29);
                    c*=1.04+.095*speck;
                    c+=seam*float3(.3,.15,.045);
                    if(metal) c+=pow(saturate(n.y+.18),8)*float3(.36,.25,.13);
                }
                return half4(c*face+.086*edge,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
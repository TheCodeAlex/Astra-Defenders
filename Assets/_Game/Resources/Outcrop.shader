Shader "Astra/Outcrop"
{
    Properties
    {
        _Ice("Glacier",Float)=0
        [HideInInspector] _Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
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
            CBUFFER_START(UnityPerMaterial)
                float _Ice;
            CBUFFER_END
            struct V {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
            struct F {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float3 info:TEXCOORD2;};
            F Vert(V v)
            {
                F f;f.world=TransformObjectToWorld(v.p.xyz);
                f.pos=TransformWorldToHClip(f.world);
                f.n=TransformObjectToWorldNormal(v.n);
                f.info=float3(floor(v.uv.x*64),v.uv.y,ComputeFogFactor(f.pos.z));
                return f;
            }
            half4 Frag(F f):SV_Target
            {
                float3 n=normalize(f.n);
                float3 p=f.world;
                float t=_Time.y;
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                float light=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                float3 col;
                if(_Ice>.5)
                {
                    float h=f.info.y;
                    float3 eye=GetWorldSpaceNormalizeViewDir(p);
                    float edge=pow(1-saturate(dot(n,eye)),3);
                    float3 cold=lerp(float3(.018,.075,.29),float3(.025,.43,.69),h);
                    float3 ice=lerp(cold,float3(.65,1.12,1.41),smoothstep(.35,1,h));
                    float layer=p.y+.17*p.x-.24*p.z;
                    float fold=abs(frac(layer*1.35+.095*abs(frac(layer*5)-.5))-.5);
                    float vein=1-smoothstep(.008,.025+min(.09,fwidth(fold)),fold);
                    float flash=pow(saturate(.5+.5*sin(layer*2.7-t*1.3)),28);
                    col=ice*(.68+light*.64)+float3(.32,.68,.94)*(edge*.72+vein*(.15+.34*flash));
                    col+=float3(.64,.89,1)*flash*smoothstep(.46,1,h)*.47;
                    if(n.y>.92 && p.y<.21) col=float3(.59,.82,.93)*(.54+light);
                }
                else
                {
                    float2 x=p.xz*2.3;
                    float r=sin(x.x+.54*sin(x.y*1.72+t)) + cos(x.y+.62*cos(x.x*.71-t*.71));
                    float heat=saturate(.55+.26*r+.09*sin(r*4-t));
                    float3 fire=lerp(float3(1.34,.066,.002),float3(2.6,.89,.068),heat*heat);
                    if(f.info.x>30)
                    {
                        float crust=1-smoothstep(.09,.27,abs(r-.55*sin(t*.4)));
                        col=fire*(1-.64*crust);
                    }
                    else
                    {
                        float split=abs(frac(dot(p,float3(.53,.19,-.66))+.041*sin(13*p.y))-.5);
                        float crack=1-smoothstep(.004,.023,split);
                        float reflected=exp(-2.2*max(0,p.y-.15));
                        col=float3(.073,.047,.085)*(.66+light+.13*r);
                        col+=fire*(reflected*(.23+crack*.61)+crack*.074);
                    }
                }
                return half4(MixFog(col,f.info.z),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

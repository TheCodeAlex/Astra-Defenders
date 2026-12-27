Shader "Astra/StrikeField"
{
    SubShader
    {
        Tags { "Queue"="Transparent+7" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Circles[8];   // target XZ, lock radius, wind-up progress
                float4 _Attackers[8]; // source XZ, reach (zero for arrows), currently in range
                float _StrikeCount;
            CBUFFER_END
            struct V {float4 pos:POSITION;};
            struct F {float4 pos:SV_POSITION;float2 world:TEXCOORD0;};
            F Vert(V v)
            {
                F o;
                float3 w=TransformObjectToWorld(v.pos.xyz);
                o.pos=TransformWorldToHClip(w);
                o.world=w.xz;
                return o;
            }
            half4 Frag(F f):SV_Target
            {
                float aa=clamp(length(fwidth(f.world))*.66,.006,.052);
                float edge=100, rush=0, reticle=0, heat=0, danger=0;
                [loop] for(int i=0;i<(int)_StrikeCount;i++)
                {
                    float4 c=_Circles[i],a=_Attackers[i];
                    float2 p=f.world-c.xy;
                    float d=length(p)-c.z;
                    // A strike must be inside BOTH circles. Merge overlapping silhouettes.
                    if(a.z>0) d=max(d,length(f.world-a.xy)-a.z);
                    else
                    {
                        float spoke=min(abs(p.x),abs(p.y));
                        reticle=max(reticle,(1-smoothstep(.027,.027+aa,spoke))*smoothstep(-.45,-.32,d));
                    }
                    edge=min(edge,d);
                    rush=max(rush,1-smoothstep(.017,.017+aa,abs(d+.82*(1-c.w))));
                    if(d<.05) { heat=max(heat,c.w); danger=max(danger,a.w); }
                }
                clip(.075-edge);
                float rim=1-smoothstep(.024,.024+aa,abs(edge));
                float glow=1-smoothstep(.035,.19,abs(edge));
                float fill=1-smoothstep(-aa,aa,edge);
                float stripe=smoothstep(.46,.51,frac((f.world.x+f.world.y)*2.65));
                float light=saturate(max(rim,reticle*fill)+rush*.68);
                float3 base=lerp(float3(.64,.065,.016),float3(1,.018,.036),danger);
                float3 rgb=lerp(base,float3(1,.49+.36*heat,.15),light);
                float alpha=fill*(.11+heat*.10+stripe*.062)+glow*.52+light;
                return half4(rgb,saturate(alpha)*lerp(.65,1,danger));
            }
            ENDHLSL
        }
    }
}

Shader "Astra/Rift"
{
    Properties
    {
        _Charge("Wind-up",Range(0,1))=0
        _After("Seconds after impact, normalized",Float)=-1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+9" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Charge, _After;
            CBUFFER_END
            struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct F {float4 pos:SV_POSITION;float2 p:TEXCOORD0;};
            F Vert(V v)
            {
                F o;o.pos=TransformObjectToHClip(v.pos.xyz);o.p=v.uv*2-1;return o;
            }
            float contour(float d,float w,float aa){return 1-smoothstep(w,w+aa,abs(d));}
            half4 Frag(F f):SV_Target
            {
                float2 p=f.p;
                float r=length(p);
                float aa=clamp(fwidth(r),.001,.025);
                float turn=atan2(p.y,p.x+.00001)*.15915494+.5;
                clip(1-r);
                if(_After<0)
                {
                    float arm=abs(frac(turn*12)-.5);
                    float chevron=contour(r-.73+.29*arm,.025,aa)*step(arm,.29);
                    float ticks=contour(r-.934,.021,aa)*step(.18,frac(turn*60));
                    float progress=contour(r-.873,.021,aa)*step(turn,_Charge);
                    float band=contour(r-.98,.008,aa);
                    float sweep=contour(r-_Charge,.009,aa);
                    float light=saturate(.91*progress+chevron+.72*ticks+band+sweep);
                    float3 rgb=lerp(float3(.82,.015,.045),float3(1,.75,.30),light);
                    float alpha=.18+.2*step(r,_Charge)+.06*sin(23*_Charge)+light;
                    return half4(rgb,saturate(alpha));
                }
                // Independent angular cells fork out from the impact point.
                float t=saturate(_After);
                float spoke=floor(turn*19);
                float k=frac(turn*19)-.5;
                float zig=.19*sin(spoke*43+r*23)+.09*sin(57*r+spoke*11);
                float crack=contour(k-zig,.047,aa*3);
                float branch=contour(k-zig*.4-1.6*(r-.52),.027,aa*3)*smoothstep(.48,.57,r);
                float edge=1-smoothstep(.70,1,r);
                float front=1-(1-t)*(1-t)*(1-t);
                float wave=contour(r-front,.026,aa);
                float ember=saturate(crack+branch)*smoothstep(.11,.29,r)*step(r,front);
                float3 color=lerp(float3(.15,.021,.022),float3(1,.37,.036),ember);
                color+=float3(1,.81,.45)*wave;
                return half4(color,saturate((.27+ember)*edge+wave)*(1-t));
            }
            ENDHLSL
        }
    }
}

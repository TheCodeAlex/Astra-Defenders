Shader "Astra/Rune"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Kind ("Shape", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Kind;
            CBUFFER_END
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            F Vert(V v)
            {
                F f; f.pos=TransformObjectToHClip(v.vertex.xyz); f.uv=v.uv; return f;
            }
            half4 Frag(F f) : SV_Target
            {
                float2 p=f.uv*2-1;
                float r=length(p);
                float t=_Time.y;
                float3 tint=_Tint.rgb;
                if(_Kind<.5)
                {
                    float d=abs(p.y);
                    float hot=1-smoothstep(.02,.32,d);
                    return half4(lerp(tint,1,hot*.85),_Tint.a*(1-smoothstep(.20,1,d)));
                }
                clip(1-r);
                if(_Kind<1.5)
                {
                    float halo=pow(saturate(1-r),2.1);
                    return half4(lerp(tint,1,smoothstep(.52,.98,halo)),halo*_Tint.a);
                }
                float aa=max(.005,fwidth(r));
                float a=atan2(p.y,p.x+.00001);
                float edge=1-smoothstep(.013,.013+aa,abs(r-.977));
                float arc=1-smoothstep(.004,.004+aa,abs(r-.835));
                float dots=smoothstep(.54,.82,cos(32*a-2*t));
                float sweep=1-smoothstep(.017,.017+aa,abs(r-.91));
                float pulse=.5+.5*sin(6*t);
                float sides=cos(4*a+t*.55);
                float pip=1-smoothstep(.085,.085+aa,abs(r-.71)+sqrt(max(0,1-sides))*.24);
                float runes=arc*.70+sweep*dots+pip;
                if(_Kind>4.5)
                {
                    float flow=sin(21*r-3*t+sin(5*a+2*t)*.85);
                    float filaments=pow(saturate(.5+.5*flow),6);
                    float light=saturate(edge+pip+arc+sweep*dots+.3*filaments);
                    float4 portal=lerp(float4(.037,.015,.096,.76),float4(tint,1),.26*r+.11*pulse);
                    return lerp(portal,float4(lerp(tint,1,pip*.85),1),light);
                }
                float alpha=edge+runes;
                if(_Kind<2.5) alpha+=.20+.18*pulse+.13*r;
                else if(_Kind<3.5) alpha=.74*alpha+.045;
                else alpha=alpha*.94;
                return half4(lerp(tint,1,saturate(.49*edge+.7*pip)),saturate(alpha)*_Tint.a);
            }
            ENDHLSL
        }
    }
}

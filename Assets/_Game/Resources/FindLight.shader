Shader "Astra/FindLight"
{
    Properties { [HDR]_Tint("Grade",Color)=(1,1,1,1) _Mode("Style",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Mode;
            CBUFFER_END
            struct V {float4 p:POSITION;float2 uv:TEXCOORD0;};
            struct O {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
            O Vert(V v)
            {
                O o;
                o.clip=TransformObjectToHClip(v.p.xyz);
                o.uv=v.uv;
                return o;
            }
            half4 Frag(O i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                if(_Mode>2.5)
                {
                    if(IS_FRONT_VFACE(face,true,false)) discard;
                    return half4(_Tint.rgb,.79);
                }
                float phase=_Time.y*2;
                float a;
                if(_Mode<.5)
                {
                    float d=abs(i.uv.y-.5);
                    a=(.82*(1-smoothstep(.024,.068,d))+.39*exp(-d*7))*(.92+.08*sin(phase*2+i.uv.x*25.13));
                }
                else
                {
                    float y=i.uv.y;
                    float rays=pow(saturate(cos(i.uv.x*31.416-phase+.3*sin(y*8))),12);
                    float pulse=pow(frac(y*2-_Time.y*.52),8);
                    a=(_Mode>1.5?.6:.08+rays*.19+pulse*.11)*(1-smoothstep(.18,1,y));
                }
                return half4(_Tint.rgb,saturate(a));
            }
            ENDHLSL
        }
    }
}
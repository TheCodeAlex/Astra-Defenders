Shader "Astra/Core fractures"
{
    Properties
    {
        _Strikes ("North east south west",Vector)=(0,0,0,0)
        _Stage ("Damage stage",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Offset -1,-1
            ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Strikes;
                float _Stage;
            CBUFFER_END
            struct V {float4 p:POSITION;};
            struct F {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
            F Vert(V v)
            {
                F f;f.world=TransformObjectToWorld(v.p.xyz);
                f.pos=TransformWorldToHClip(f.world);
                return f;
            }
            float fracture(float3 p)
            {
                float u=dot(p,float3(1,.51,.73));
                float jag=abs(frac(u*1.35)-.5)*.24+abs(frac(u*3.7)-.5)*.093;
                float path=dot(p,float3(.43,.64,-.23))+jag;
                float main=abs(frac(path)-.5);
                float fork=abs(frac(u*.68+path*.41-jag)-.5);
                return min(main,fork+max(0,main-.2));
            }
            half4 Frag(F f):SV_Target
            {
                float3 p=f.world;
                float2 d=normalize(p.xz+float2(.0001,0));
                float4 sides=saturate(float4(d.y,d.x,-d.y,-d.x));
                float hit=saturate(dot(sides*sides*sides*sides,_Strikes));
                float seam=fracture(p);
                float aa=min(.026,fwidth(seam));
                float band=1-smoothstep(.021,.039+aa,seam);
                float hot=1-smoothstep(.005,.012+aa,seam);
                float spread=1-smoothstep(.31*_Stage,.31*_Stage+.14,abs(p.y-2.25)*.41+.1*sin(p.x*7+p.z));
                float damage=spread*step(.5,_Stage);
                float pulse=.77+.23*sin(_Time.y*(2+_Stage)+p.y*2);
                float3 color=lerp(float3(.036,.008,.014),float3(2.4,.51,.06)*pulse,hot);
                color+=float3(1.7,.34,.025)*hit;
                return half4(color,saturate(band*damage+.56*hit*(.53+hot)));
            }
            ENDHLSL
        }
    }
}

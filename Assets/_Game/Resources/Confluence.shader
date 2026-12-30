Shader "Astra/Confluence"
{
    Properties
    {
        _Kind("Reaction",Float)=1
        _Life("Life remaining",Range(0,1))=1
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
                float _Life, _Kind;
            CBUFFER_END
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            F Vert(V v)
            {
                F f; f.pos=TransformObjectToHClip(v.vertex.xyz); f.uv=v.uv; return f;
            }

            half4 Frag(F f) : SV_Target
            {
                float2 p=2*f.uv-1;
                float r=length(p);
                clip(1-r);
                float t=1-_Life;
                float a=atan2(p.y,p.x+.00001);
                float aa=min(.05,.009+fwidth(r)*.75);
                float d=1, glow=0;
                float3 tint;
                if(_Kind<1.5)
                {
                    // Opposed warm and cold sweeping crescents with a white collision front.
                    float phase=a-4*t+2.25*r;
                    float blade=abs(sin(phase));
                    float spine=.72-.36*blade;
                    float edge=abs(r-spine)-.115*blade;
                    d=min(edge,abs(r-.85)-.017);
                    glow=.58*exp(-7*abs(r-spine));
                    tint=lerp(float3(.04,.77,1.42),float3(1.65,.32,.035),smoothstep(-.05,.05,sin(phase)));
                }
                else if(_Kind<2.5)
                {
                    // Six branching arcs connecting two outward-moving blast fronts.
                    float sector=frac(a*.95493+.5)-.5;
                    float zig=.068*sin(r*21+4*t)+.028*sin(44*r+8*t);
                    float ray=abs(sector*r-zig)-.016;
                    float ring=abs(r-.94)-.026;
                    d=min(ring,min(abs(r-.73-.085*sin(12*a))-.015,max(ray,.25-r)));
                    glow=.66*exp(-6*abs(r-.73));
                    tint=lerp(float3(1.6,.41,.035),float3(.82,.22,1.65),smoothstep(.72,.87,r));
                }
                else
                {
                    // Fractured hexagonal seal. A second unbroken seal denotes full freeze.
                    float angle=frac(a*.95493+.5)-.5;
                    float hex=r*cos(1.0472*angle);
                    float spine=r*abs(angle);
                    float seam=abs(spine-.08*abs(sin(12*r)))-.012;
                    float rim=abs(hex-.76)-.022;
                    d=min(rim,abs(hex-.56)-.012);
                    if(_Kind<3.5) d=min(max(d,.048-spine),max(seam,r-.74));
                    else d=min(d,max(spine-.013,r-.76));
                    glow=.44*exp(-5*abs(hex-.65));
                    tint=lerp(float3(.04,1.05,1.55),float3(.68,.21,1.42),step(_Kind,3.5)*smoothstep(.48,.73,hex));
                }
                float core=1-smoothstep(0,aa,d);
                float opacity=(core+glow)*smoothstep(0,.40,_Life);
                return half4(lerp(tint,1.52,core*.43),saturate(opacity));
            }
            ENDHLSL
        }
    }
}
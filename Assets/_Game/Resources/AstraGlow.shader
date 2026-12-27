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
                F f; f.pos=TransformObjectToHClip(v.vertex.xyz); f.uv=v.uv;
                if(_Kind>=6 && _Kind<8.5)
                {
                    // Orient the plume in the projected direction of the 3D projectile.
                    float3 center=TransformObjectToWorld(float3(0,0,0));
                    float3 axis=TransformObjectToWorldDir(float3(0,0,1));
                    float2 vel=mul((float3x3)UNITY_MATRIX_V,axis).xy;
                    float speed=length(vel);
                    float2 dir=speed<.01?float2(1,0):vel/max(.01,speed);
                    float2 p=v.vertex.xy;
                    p.x=(p.x-.43)*(.52+.48*speed);
                    float size=length(mul((float3x3)unity_ObjectToWorld,float3(1,0,0)));
                    float3 view=TransformWorldToView(center);
                    view.xy+=size*(dir*p.x+float2(-dir.y,dir.x)*p.y*.58);
                    f.pos=mul(UNITY_MATRIX_P,float4(view,1));
                }
                return f;
            }
            half4 Frag(F f) : SV_Target
            {
                float2 p=f.uv*2-1;
                float r=length(p);
                float t=_Time.y;
                float3 tint=_Tint.rgb;
                if(_Kind>11.5)
                {
                    float2 q=abs(p);
                    float d=max(min(q.x,q.y)-.135,max(q.x,q.y)-.53);
                    float symbol=1-smoothstep(0,.045+fwidth(d),d);
                    float halo=saturate(1-r);
                    return half4(lerp(float3(.04,1,.29),1,symbol*.86),saturate(symbol+halo*halo));
                }
                // Tower auras share a single quad with the halo, no extra particle systems.
                if(_Kind>8.5)
                {
                    clip(1-r);
                    float a=atan2(p.y,p.x+.0001);
                    float light=pow(saturate(1-r),2.25);
                    float spark=0;
                    if(_Kind<9.5)
                    {
                        float y=p.y+.18;
                        float x=p.x+.09*sin(y*9-6*t);
                        float flame=sin(21*x+sin(11*y-7*t)*1.6)+sin(9*x+12*y-10*t);
                        spark=smoothstep(.04,.23,.5-abs(x)-y*.48+flame*.08)*smoothstep(0,.35,y);
                        tint=lerp(float3(1,.08,.006),float3(1,.71,.04),saturate(.88-y+.2*flame));
                    }
                    else if(_Kind<10.5)
                    {
                        float ray=pow(saturate(.5+.5*cos(a*6+t)),24);
                        float diamond=abs(r-.64)+sqrt(saturate(1-cos(a*6+t)))*.21;
                        spark=ray*.42+(1-smoothstep(.036,.058,diamond))*.87;
                        tint=lerp(tint,1,spark*.76);
                    }
                    else
                    {
                        float k=floor(t*13);
                        float zig=sin(8*a+k)*.08+sin(19*a-k)*.039+sin(37*a+2*k)*.022;
                        float arc=abs(r-.58+zig);
                        spark=(1-smoothstep(.008,.028,arc))*smoothstep(-.4,.6,sin(a*3+5*t));
                        tint=lerp(tint,float3(1,.85,.39),spark);
                    }
                    return half4(lerp(tint,1,light*.65),saturate(light*.86+spark*(1-smoothstep(.55,.99,r))));
                }
                if(_Kind>=6)
                {
                    p=float2((p.x-.43)*6,p.y*3.48);
                    float d=length(p);
                    float a=atan2(p.y,p.x+.0001);
                    float x=max(0,-p.x);
                    float glow=saturate(1-d/3.3);
                    float fall=saturate(1-x/7.9);
                    float flicker=sin(p.x*3+13*t+sin(p.y*6+t*7))+sin(7*p.x+p.y*9+t*19)*.36;
                    float tail=abs(p.y+.15*flicker*x*.27);
                    float body=saturate(1-d*.64);
                    float alpha=glow*glow*.84;
                    if(_Kind<6.5)
                    {
                        float flame=(fall*(1.36+.36*flicker)-tail)*2;
                        float tips=smoothstep(.08,.65,flame)*smoothstep(.2,1.1,x);
                        float flare=smoothstep(.0,.28,1.35-d+.14*sin(9*a+7*t)+.1*flicker);
                        float sparks=smoothstep(.96,1,sin(p.x*6+t*29)*sin(p.y*8+p.x*4+t*8))*fall*step(1.0,x)*saturate(2.6-tail);
                        alpha+=tips*.94+flare+sparks;
                        tint=lerp(float3(1.4,.038,.002),float3(1.7,.74,.05),saturate(body*1.5+flame*.28+sparks));
                    }
                    else if(_Kind<7.5)
                    {
                        float star=pow(saturate(.5+.5*cos(a*6+t*2)),13)*saturate(1-d*.5);
                        float streak=1-smoothstep(.02,.11,abs(tail-.4*fall));
                        alpha+=star*1.65+streak*step(.5,x)*fall;
                        tint=lerp(float3(.026,.57,1.4),1.25,star*1.5);
                    }
                    else
                    {
                        float zig=sin(7*a+floor(t*17))*.16+sin(19*a+t*7)*.09;
                        float arc=1-smoothstep(.025,.11,abs(d-1.26+zig));
                        float spark=1-smoothstep(.02,.13,abs(p.y+.28*flicker));
                        float wire=arc+spark*fall*step(.5,x);
                        alpha+=wire;
                        tint=lerp(tint,1.35,wire*.75);
                    }
                    return half4(tint,saturate(alpha)*smoothstep(0,.6,fall));
                }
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

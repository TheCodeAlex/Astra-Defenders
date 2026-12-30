Shader "Astra/Rune"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Kind ("Shape", Float) = 0
        _Focus ("Protected centre", Vector) = (0,0,0,0)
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
                float4 _Focus;
                float _Kind;
            CBUFFER_END
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; half4 color:COLOR; };
            struct F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float phase:TEXCOORD1; float3 ray:TEXCOORD2; half3 ash:COLOR; };
            F Vert(V v)
            {
                F f; f.pos=TransformObjectToHClip(v.vertex.xyz); f.uv=v.uv;
                f.phase=0;
                f.ash=v.color.rgb;
                f.ray=_Kind<-.5?TransformObjectToWorld(v.vertex.xyz)-_WorldSpaceCameraPos:0;
                if(_Kind>12.5 && _Kind<14.5)
                {
                    float3 centre=TransformObjectToWorld(float3(0,0,0));
                    f.phase=dot(centre.xz,float2(1.347,2.218));
                    if(_Kind>13.5)
                    {
                        // Keep the fire planted in the bowl when the camera pitches.
                        float scale=length(TransformObjectToWorldDir(float3(1,0,0),false));
                        float3 side=UNITY_MATRIX_V[0].xyz;
                        f.pos=TransformWorldToHClip(centre+scale*(side*v.vertex.x+float3(0,v.uv.y*1.86,0)));
                    }
                }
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
                    f.ray.z=-view.z;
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
                if(_Kind>14.5)
                {
                    float heat=smoothstep(.22,.85,f.ash.r);
                    float flake=1-smoothstep(.25,.68,abs(p.x+p.y*.41)+abs(p.y));
                    return half4(f.ash*(.45+1.85*heat),saturate(flake+.38*heat*saturate(1-r)));
                }
                if(_Kind>13.5)
                {
                    float y=f.uv.y;
                    float time=t*4.6+f.phase;
                    float x=p.x+y*(.11*sin(8*y-time)+.065*sin(17*y-time*1.4));
                    float waves=.055*sin(18*x+7*y-time)+.045*sin(29*x-12*y+time*1.7);
                    float fuel=.42-abs(x)-y*.55+waves;
                    float body=smoothstep(-.04,.04,fuel)*smoothstep(0,.085,y);
                    float heat=smoothstep(.02,.31,fuel+.07-y*.11);
                    float3 fire=lerp(float3(1.75,.095,.006),float3(2.4,1.52,.34),heat);
                    float spark=0;
                    [unroll] for(int i=0;i<5;i++)
                    {
                        float age=frac(time*.21+i*.382);
                        float2 d=float2(p.x-.32*sin(i*7.1+age*3)-age*.11,y-.09-age*.87);
                        spark+=saturate(1-length(d*float2(58,30)))*(1-age);
                    }
                    float haze=saturate(1-length(float2(p.x*1.48,(y-.21)*1.6)));
                    return half4(fire+spark,saturate(body+spark+ .42*haze*haze*smoothstep(0,.1,y)));
                }
                if(_Kind>12.5)
                {
                    float glow=saturate(1-r);
                    float rays=pow(saturate(1-min(abs(p.x),abs(p.y))*17),3);
                    float pulse=.93+.07*sin(3*t+f.phase);
                    return half4(1.7,.74,.15,pulse*glow*(.67*glow+.17*rays));
                }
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
                        float shred=.27*sin(x*5.2+t*18+p.y*7)+.18*sin(x*12+t*8);
                        float tips=smoothstep(.11,.79,flame+shred)*smoothstep(.2,1.1,x);
                        float flare=smoothstep(.0,.28,1.35-d+.14*sin(9*a+7*t)+.1*flicker);
                        float sparks=smoothstep(.96,1,sin(p.x*6+t*29)*sin(p.y*8+p.x*4+t*8))*fall*step(1.0,x)*saturate(2.6-tail);
                        alpha+=tips*.94+flare+sparks;
                        float hot=saturate(body*1.2+flame*.3+shred*.53+sparks);
                        tint=lerp(float3(1.26,.025,.002),float3(2,.76,.045),hot);
                        tint+=float3(.26,.57,.45)*smoothstep(.8,1,hot);
                    }
                    else if(_Kind<7.5)
                    {
                        float star=pow(saturate(.5+.5*cos(a*6+t*2)),13)*saturate(1-d*.5);
                        float streak=1-smoothstep(.02,.11,abs(tail-.4*fall));
                        float shards=abs(frac(x*.68+t*2.7)-.5)*.49+abs(tail-.79*fall);
                        float flakes=(1-smoothstep(.052,.15,shards))*step(1.1,x)*fall;
                        alpha+=star*1.65+streak*step(.5,x)*fall+flakes;
                        tint=lerp(float3(.026,.57,1.4),1.25,star*1.5);
                        tint=lerp(tint,1.5,flakes);
                    }
                    else
                    {
                        float zig=sin(7*a+floor(t*13))*.16+sin(19*a+t*7)*.09;
                        float arc=(1-smoothstep(.025,.11,abs(d-1.26+zig)))*smoothstep(-.8,.12,cos(3*a+t*5));
                        float spark=1-smoothstep(.02,.13,abs(p.y+.28*flicker));
                        float wire=arc+spark*fall*step(.5,x);
                        alpha+=wire;
                        tint=lerp(tint,1.35,wire*.75);
                    }
                    return half4(tint,saturate(alpha)*smoothstep(0,.6,fall)*smoothstep(.8,3.8,f.ray.z));
                }
                if(_Kind<.5)
                {
                    float d=abs(p.y);
                    if(_Kind<-.5)
                    {
                        float gap=length(cross(normalize(f.ray),_Focus.xyz-_WorldSpaceCameraPos));
                        float visibility=1-.86*_Focus.w*(1-smoothstep(.55,1.58,gap));
                        float core=1-smoothstep(.05,.29,d);
                        return half4(lerp(tint,float3(1.35,1.17,1.8),core),
                            visibility*(core+.54*(1-core)*(1-smoothstep(.18,1,d))));
                    }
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

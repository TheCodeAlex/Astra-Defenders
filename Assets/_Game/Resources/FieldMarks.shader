Shader "Astra/FieldMarks"
{
    Properties
    {
        _Kind("Field type",Float)=0
        _Life("Life remaining",Range(0,1))=1
        _Strikes("Impacts NESW",Vector)=(0,0,0,0)
        _Tint("Ring tint",Color)=(.12,.8,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
                float _Life;
                float4 _Strikes, _Tint;
            CBUFFER_END
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            F Vert(V v)
            {
                F f; f.pos=TransformObjectToHClip(v.vertex.xyz); f.uv=v.uv; return f;
            }

            // Y is distance from the keep. Follow the road instead of projecting over its bends.
            half4 Route(float2 uv)
            {
                float boss=step(.5,_Kind);
                float3 tint=lerp(float3(1,.51,.035),float3(1,.045,.02),boss);
                float x=abs(2*uv.x-1);
                float y=uv.y+_Time.y*4.4;
                float phase=frac((y-x*1.1)/5.5+.5)-.5;
                float d=abs(phase)*5.5;
                float aa=min(.27,max(.012,fwidth(y)*.55));
                float tip=1-smoothstep(.22,.22+aa,d);
                float border=1-smoothstep(.31,.38+aa,d);
                float beam=exp(-5*x*x)*(.16+.09*sin(y*1.1424));
                float fade=smoothstep(5,8,uv.y)*(1-smoothstep(42,45,uv.y));
                float3 rgb=lerp(float3(.12,.026,.008),tint,tip);
                rgb=lerp(rgb,1,.70*tip*(1-smoothstep(.01,.18,d)));
                return half4(lerp(tint,rgb,border),fade*(1-smoothstep(.75,1,x))*saturate(.93*border+beam));
            }

            half4 Frag(F f) : SV_Target
            {
                if(_Kind<1.5) return Route(f.uv);
                float2 p=f.uv*2-1;
                float r=length(p);
                clip(1-r);
                float a=atan2(p.y,p.x+.0001);
                float t=1-_Life;
                float aa=max(.009,fwidth(r));
                float3 tint;
                float hot;
                float haze;
                if(_Kind>4.5)
                {
                    // Fixed north at +Y. Dividing the base into quarters also shows health from above.
                    float turn=frac(atan2(p.x,p.y+.00001)*.15915494+1);
                    float q=frac(turn*4+.5);
                    float seam=smoothstep(.01,.025,min(q,1-q));
                    float band=1-smoothstep(.022,.026+aa,abs(r-.876));
                    float inside=1-smoothstep(.004,.006+aa,abs(r-.805));
                    float pip=1-smoothstep(.02,.03+aa,abs(r-.693)+abs(q-.5)*1.6);
                    float live=step(turn,_Life);
                    float3 col=lerp(float3(.025,.055,.085),_Tint.rgb,live);
                    float glint=pow(saturate(.5+.5*cos(turn*25.13274-_Time.y*2)),18);
                    col+=glint*live*.45;
                    float strike=turn<.125||turn>=.875?_Strikes.x:turn<.375?_Strikes.y:turn<.625?_Strikes.z:_Strikes.w;
                    float alarm=strike*smoothstep(.51,.68,r)*(1-smoothstep(.86,.95,r));
                    return half4(lerp(col,float3(1,.038,.006),strike),seam*saturate(band+.67*inside+pip+.62*alarm));
                }
                if(_Kind<2.5)
                {
                    // Scalloped flame front surrounding a bed of hot embers.
                    float noise=sin(9*a+5*t)*.058+sin(17*a-2*t)*.045+sin(27*a+3*t)*.024;
                    float d=abs(r-.78-noise);
                    hot=1-smoothstep(.022,.068+aa,d);
                    hot+=.55*smoothstep(.56,.94,sin(21*r+noise*19-9*t))*(1-smoothstep(.45,.84,r));
                    haze=saturate(1-r+.24*noise)+.46*(1-smoothstep(.01,.24,d));
                    tint=lerp(float3(.79,.014,.002),float3(1.7,.5,.015),saturate(hot));
                }
                else if(_Kind<3.5)
                {
                    // Six arms with two tiers of branches, like a split ice crystal.
                    float theta=abs(frac(a*.95493+.5)-.5)*1.0472;
                    float2 q=r*float2(cos(theta),sin(theta));
                    float spine=abs(q.y);
                    float forks=min(abs(q.x-q.y-.32),abs(q.x-q.y-.57));
                    float d=min(spine,max(forks,q.y-.19));
                    hot=1-smoothstep(.015,.035+aa,d);
                    haze=.25+(1-smoothstep(.04,.12,d))*.43;
                    tint=lerp(float3(.02,.53,1),float3(.74,1,1.35),hot);
                }
                else
                {
                    // Jagged violet arcs and a short yellow-white core.
                    float k=floor(7*t);
                    float d=abs(r-.69+.09*sin(7*a+k)+.055*cos(13*a-k)+.04*sin(25*a+k));
                    float spoke=abs(sin(a*3+sin(r*18+k)*.28+sin(r*36)*.17))*.29;
                    d=min(d,max(spoke,r-.58));
                    hot=1-smoothstep(.019,.046+aa,d);
                    hot+=pow(saturate(1-r),4)*2;
                    haze=1.1*(1-smoothstep(.035,.22,d))+.24*(1-r);
                    tint=lerp(float3(.38,.022,1),float3(1.6,1.3,.55),saturate(hot));
                }
                float fade=(1-smoothstep(.84,1,r))*smoothstep(0,.54,_Life);
                return half4(tint,fade*saturate(hot+haze*.62));
            }
            ENDHLSL
        }
    }
}

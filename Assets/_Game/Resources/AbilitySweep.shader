Shader "Astra/AbilitySweep"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Remaining ("Remaining", Range(0,1)) = 0
        _Flash ("Ready pulse", Range(0,1)) = 0
        _Tint ("Accent", Color) = (1,1,1,1)
    }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 position:SV_POSITION; float2 p:TEXCOORD0; };
            Varyings vert(appdata_img input)
            {
                Varyings o;
                o.position=UnityObjectToClipPos(input.vertex);
                o.p=input.texcoord.xy*2-1;
                return o;
            }

            float _Remaining, _Flash;
            half4 _Tint;
            half4 frag(Varyings i):SV_Target
            {
                float r=length(i.p);
                float aa=max(fwidth(r),.001);
                // Sweep clockwise from noon. The moving edge and the fixed rim are separate.
                float turn=frac(atan2(i.p.x,i.p.y+1e-6)*.159154943+1);
                float empty=step(1-_Remaining,turn);
                float dim=empty*.68*(1-smoothstep(.86-aa,.86+aa,r));
                float edgeDistance=abs(turn-(1-_Remaining))*r*6.283185;
                float edge=(1-smoothstep(0,.042+aa,edgeDistance))*step(.05,r)*step(r,.9)*step(.001,_Remaining);
                float ring=(1-smoothstep(.018,.018+aa,abs(r-.9)))*(1-empty);
                float sheen=_Flash*(.38+.55*smoothstep(.62,.86,r))*(1-smoothstep(.94,.98,r));
                float glow=max(sheen,max(edge,ring*.75));
                return half4(lerp(half3(.003,.009,.035),_Tint.rgb,saturate(glow*2)),max(dim,glow));
            }
            ENDCG
        }
    }
}

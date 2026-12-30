Shader "BigBattle/AdditiveAura"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (.3,.8,1.2,1)
        _Intensity ("Intensity", Range(0,4)) = 1
        _Mode ("Mode (0 glow,1 beam,2 mist,3 ring)", Float) = 0
        _NoiseScale ("Noise Scale", Float) = 1
        _Scroll ("Scroll", Float) = 1
        _Feather ("Feather", Range(.1,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct a { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float3 world:TEXCOORD1; };
            fixed4 _Color; half _Intensity,_Mode,_NoiseScale,_Scroll,_Feather;
            v vert(a i)
            {
                v o; o.pos=UnityObjectToClipPos(i.vertex); o.uv=i.uv; o.color=i.color; o.world=mul(unity_ObjectToWorld,i.vertex).xyz; return o;
            }
            float h21(float2 p){ p=frac(p*float2(127.1,311.7)); p+=dot(p,p+34.5); return frac(p.x*p.y); }
            float n2(float2 p)
            {
                float2 i=floor(p),f=frac(p); f=f*f*(3.-2.*f);
                return lerp(lerp(h21(i),h21(i+float2(1,0)),f.x),lerp(h21(i+float2(0,1)),h21(i+float2(1,1)),f.x),f.y);
            }
            float fbm2(float2 p){ float v=0,a=.5; for(int k=0;k<3;k++){ v+=a*n2(p); p=p*2.07+float2(5.3,1.9); a*=.5; } return v; }
            fixed4 frag(v i):SV_Target
            {
                float2 p=i.uv*2.0-1.0;
                float t=_Time.y*_Scroll;
                float alpha=0; float3 col=_Color.rgb*_Intensity;
                if(_Mode<.5)
                {
                    float d=length(p);
                    float core=pow(saturate(1.0-d),_Feather*1.8);
                    float n=.72+.28*fbm2(p*2.4*_NoiseScale+float2(t*.2,0));
                    alpha=core*n; col*= (.65+core*.9);
                }
                else if(_Mode<1.5)
                {
                    float x=p.x;
                    float edge=pow(saturate(1.0-abs(x)),_Feather*1.6);
                    float v=smoothstep(0.0,.16,i.uv.y)*(1.0-smoothstep(.5,1.0,i.uv.y));
                    float streak=fbm2(float2(i.uv.x*4.0*_NoiseScale, i.uv.y*2.2+t*.35));
                    float shimmer=.62+.38*sin(i.uv.y*10.0-t*2.0+streak*6.0);
                    alpha=edge*v*(.35+streak*.65)*shimmer;
                    col*= (.7+v*.8);
                }
                else if(_Mode<2.5)
                {
                    float edge=pow(saturate(1.0-abs(p.x)),_Feather)*pow(saturate(1.0-abs(p.y)),_Feather);
                    float cloud=fbm2(p*1.9*_NoiseScale+float2(t*.22,t*.08));
                    float wisps=fbm2(p*3.4*_NoiseScale+float2(-t*.15,cloud*1.5));
                    alpha=edge*smoothstep(.32,.8,cloud*.62+wisps*.55);
                    col*= (.55+cloud*.75);
                }
                else
                {
                    float d=length(p);
                    float ring=exp(-pow((d-.78)*9.0*_Feather,2.0));
                    float n=.65+.35*fbm2(float2(atan2(p.y,p.x)*1.6, d*3.0+t*.3));
                    alpha=ring*n; col*=.8+ring*.9;
                }
                alpha=saturate(alpha*i.color.a*max(i.color.r,i.color.g));
                return fixed4(col,alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}

Shader "BigBattle/RealisticPbr"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .5
        _DetailScale ("Detail Scale", Float) = 7
        _DetailStrength ("Detail Strength", Range(0,1)) = .22
        _RoughNoise ("Smoothness Noise", Range(0,.6)) = .22
        _Snow ("Snow Dusting", Range(0,1)) = 0
        _SnowColor ("Snow Color", Color) = (.9,.94,1,1)
        _Wear ("Wear Darkness", Range(0,1)) = .16
        _Stripes ("Hazard Stripes", Range(0,1)) = 0
        _StripeColor ("Stripe Color", Color) = (.95,.62,.12,1)
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionStrength ("Emission Strength", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.5
        sampler2D _MainTex;
        fixed4 _Color,_SnowColor,_StripeColor,_EmissionColor;
        half _Metallic,_Glossiness,_DetailScale,_DetailStrength,_RoughNoise,_Snow,_Wear,_Stripes,_EmissionStrength;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; };
        float h31(float3 p){ p=frac(p*float3(.1031,.1030,.0973)); p+=dot(p,p.yzx+33.33); return frac((p.x+p.y)*p.z); }
        float n3(float3 p)
        {
            float3 i=floor(p), f=frac(p); f=f*f*(3.-2.*f);
            float a=h31(i), b=h31(i+float3(1,0,0)), c=h31(i+float3(0,1,0)), d=h31(i+float3(1,1,0));
            float e=h31(i+float3(0,0,1)), g=h31(i+float3(1,0,1)), h=h31(i+float3(0,1,1)), k=h31(i+float3(1,1,1));
            return lerp(lerp(lerp(a,b,f.x),lerp(c,d,f.x),f.y),lerp(lerp(e,g,f.x),lerp(h,k,f.x),f.y),f.z);
        }
        float fbm3(float3 p){ return n3(p)*.58+n3(p*2.13+7.7)*.28+n3(p*4.31+3.1)*.14; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex=tex2D(_MainTex,IN.uv_MainTex);
            half3 base=tex.rgb*_Color.rgb;
            float3 wp=IN.worldPos*_DetailScale;
            float n=fbm3(wp);
            float n2=n3(wp*2.7+13.1);
            float3 an=abs(IN.worldNormal);
            // Long brushed streaks along vertical faces, grime blotches on all faces.
            float streak=n3(float3(IN.worldPos.x*11.0,IN.worldPos.y*1.6,IN.worldPos.z*11.0));
            half3 col=base*(.84f+.30f*n);
            col*=lerp(1.0,.86f+streak*.24f,saturate(an.y*1.4f)*_DetailStrength*2.0f);
            col*=1.0-saturate((n2-.62f)*2.2f)*_Wear;
            // Thin brighter edge chips in noise peaks.
            col+=base*saturate((n2-.76f)*4.0f)*_Wear*.35f;
            if(_Stripes>.001)
            {
                float band=frac((IN.worldPos.x+IN.worldPos.z)*1.15+IN.worldPos.y*.2);
                float stripe=smoothstep(.42,.47,band)*(1.0-smoothstep(.90,.95,band));
                float wear=saturate((n-.34f)*3.0f);
                col=lerp(col,_StripeColor.rgb*(.8f+.3f*n)*wear,_Stripes*stripe*step(an.y,.6f));
            }
            float3 wn=normalize(IN.worldNormal);
            float snowNoise=(n2-.5f)*.38f+(n-.5f)*.2f;
            float snowMask=saturate((wn.y-(.66f-_Snow*.68f+snowNoise))*5.2f)*_Snow;
            col=lerp(col,_SnowColor.rgb*(.86f+.2f*n),snowMask);
            o.Albedo=col;
            o.Metallic=lerp(_Metallic,0.0f,snowMask);
            o.Smoothness=clamp(_Glossiness+(n2-.5f)*_RoughNoise-snowMask*.22f,0.03f,.97f);
            float pulse=.86f+.14f*sin(_Time.y*2.2f+IN.worldPos.x*1.7f+IN.worldPos.z*1.3f);
            o.Emission=_EmissionColor.rgb*_EmissionStrength*pulse;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}

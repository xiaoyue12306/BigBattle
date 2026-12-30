Shader "Hidden/BigBattle/CinematicPost"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
        _DofTex ("Depth Blur", 2D) = "black" {}
        _Threshold ("Bloom Threshold", Float) = 1.05
        _BloomIntensity ("Bloom Intensity", Float) = .55
        _DofStrength ("Tilt Shift Strength", Range(0,1)) = .5
        _DofFocus ("Tilt Focus Band", Range(0,.5)) = .26
        _DofRange ("Tilt Range", Range(.01,.5)) = .22
        _Vignette ("Vignette", Range(0,1)) = .42
        _Grain ("Grain", Range(0,.2)) = .022
        _Chroma ("Chromatic", Range(0,.05)) = .006
        _Exposure ("Exposure", Range(.2,3)) = 1.05
        _Contrast ("Contrast", Range(.5,1.6)) = 1.07
        _Saturation ("Saturation", Range(0,2)) = 1.12
        _ShadowTint ("Shadow Tint", Color) = (.86,.93,1.08,1)
        _HighlightTint ("Highlight Tint", Color) = (1.04,1.02,.98,1)
        _Lift ("Fog Lift", Color) = (.008,.02,.04,0)
        _Direction ("Blur Direction", Vector) = (0,0,0,0)
        _Clock ("Unscaled Clock", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex,_BloomTex,_DofTex;
        float4 _MainTex_TexelSize;
        fixed4 _ShadowTint,_HighlightTint,_Lift;
        half _Threshold,_BloomIntensity,_DofStrength,_DofFocus,_DofRange,_Vignette,_Grain,_Chroma,_Exposure,_Contrast,_Saturation,_Clock;
        float4 _Direction;
        half3 SampleBox(sampler2D tex,float2 uv,float2 off)
        {
            return (tex2D(tex,uv+off).rgb+tex2D(tex,uv-off).rgb+tex2D(tex,uv+float2(off.x,-off.y)).rgb+tex2D(tex,uv+float2(-off.x,off.y)).rgb)*.25;
        }
        half3 ACES(half3 x)
        {
            x=max(x,0);
            return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 off=_MainTex_TexelSize.xy;
                half3 c=SampleBox(_MainTex,i.uv,off);
                half br=max(c.r,max(c.g,c.b));
                half k=smoothstep(_Threshold*.65,_Threshold*1.35,br);
                half3 bright=c*(k*max(0.0,br-_Threshold*.55)/max(br,.0001));
                return fixed4(bright,1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 d=_MainTex_TexelSize.xy*_Direction.xy;
                half3 c=tex2D(_MainTex,i.uv).rgb*.227027;
                c+=(tex2D(_MainTex,i.uv+d*1.384615).rgb+tex2D(_MainTex,i.uv-d*1.384615).rgb)*.316216;
                c+=(tex2D(_MainTex,i.uv+d*3.230769).rgb+tex2D(_MainTex,i.uv-d*3.230769).rgb)*.070270;
                return fixed4(c,1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 off=_MainTex_TexelSize.xy*2.2;
                half3 c=SampleBox(_MainTex,i.uv,off);
                return fixed4(c,1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 uv=i.uv;
                float2 centered=uv-.5;
                float r2=dot(centered,centered);
                float2 ca=centered*r2*_Chroma*6.0;
                half3 scene;
                scene.r=tex2D(_MainTex,uv+ca).r;
                scene.g=tex2D(_MainTex,uv).g;
                scene.b=tex2D(_MainTex,uv-ca).b;
                half3 dof=tex2D(_DofTex,uv).rgb;
                float band=abs(uv.y-.5)+abs(centered.x)*.42;
                float mask=smoothstep(_DofFocus,_DofFocus+max(_DofRange,.001),band)*_DofStrength;
                scene=lerp(scene,dof,saturate(mask));
                half3 bloom=tex2D(_BloomTex,uv).rgb;
                scene+=bloom*_BloomIntensity;
                scene*=_Exposure;
                scene=ACES(scene);
                half luma=dot(scene,half3(.2126,.7152,.0722));
                scene=lerp(half3(luma,luma,luma),scene,_Saturation);
                scene=(scene-.5)*_Contrast+.5;
                half sh=saturate(1.0-luma*1.9);
                half hi=saturate((luma-.42)*1.8);
                scene*=lerp(half3(1,1,1),_ShadowTint.rgb,sh);
                scene*=lerp(half3(1,1,1),_HighlightTint.rgb,hi);
                scene+=_Lift.rgb*(1.0-saturate(luma*1.25));
                float vig=pow(saturate(1.0-r2*(1.15+_Vignette*.6)),1.35);
                scene*=lerp(1.0,vig,_Vignette);
                float g=frac(sin(dot(uv*_ScreenParams.xy+_Clock*61.7,half2(12.9898,78.233)))*43758.5453)-.5;
                scene+=g*_Grain;
                return fixed4(saturate(scene),1);
            }
            ENDCG
        }
    }
    FallBack Off
}

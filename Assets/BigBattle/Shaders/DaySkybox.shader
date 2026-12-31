Shader "BigBattle/DaySkybox"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (.045,.14,.4,1)
        _Mid ("Mid Sky", Color) = (.16,.36,.72,1)
        _Horizon ("Horizon", Color) = (.52,.7,.9,1)
        _Ground ("Ground Haze", Color) = (.46,.58,.74,1)
        _SunColor ("Sun Color", Color) = (1,.94,.82,1)
        _SunDir ("Sun Direction", Vector) = (.45,.5,.55,0)
        _Exposure ("Exposure", Range(.2,2)) = 1.05
        _Clouds ("Cloud Cover", Range(0,1)) = .52
        _Aurora ("Aurora", Range(0,1)) = .38
        _Night ("Night Mode", Range(0,1)) = 0
        _Stars ("Stars", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Zenith,_Mid,_Horizon,_Ground,_SunColor; float4 _SunDir;
            half _Exposure,_Clouds,_Aurora,_Night,_Stars;
            struct a { float4 vertex:POSITION; };
            struct v { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
            v vert(a i){ v o; o.pos=UnityObjectToClipPos(i.vertex); o.dir=i.vertex.xyz; return o; }
            float h21(float2 p){ p=frac(p*float2(127.1f,311.7f)); p+=dot(p,p+34.5f); return frac(p.x*p.y); }
            float n2(float2 p)
            {
                float2 i=floor(p), f=frac(p); f=f*f*(3.f-2.f*f);
                return lerp(lerp(h21(i),h21(i+float2(1,0)),f.x),lerp(h21(i+float2(0,1)),h21(i+float2(1,1)),f.x),f.y);
            }
            float fbm(float2 p){ return n2(p)*.5f+n2(p*2.02f+5.3f)*.27f+n2(p*4.07f+1.7f)*.15f+n2(p*8.1f+8.2f)*.08f; }
            fixed4 frag(v i):SV_Target
            {
                float3 d=normalize(i.dir);
                float y=d.y;
                if(_Night>.5f)
                {
                    // Moonlit night sky: deep indigo gradient, stars, big moon with mottled maria and thin clouds.
                    half3 nsky=lerp(_Horizon.rgb,_Mid.rgb,smoothstep(0.f,.34f,y));
                    nsky=lerp(nsky,_Zenith.rgb,smoothstep(.30f,.92f,y));
                    half3 nbelow=lerp(_Horizon.rgb,_Ground.rgb,smoothstep(0.f,-.30f,y));
                    half3 ncol=y>0?nsky:nbelow;
                    float3 moon=normalize(_SunDir.xyz);
                    float sdot=saturate(dot(d,moon));
                    ncol+=_SunColor.rgb*pow(sdot,10.f)*.10f;
                    ncol+=_SunColor.rgb*pow(sdot,120.f)*.26f;
                    ncol+=_SunColor.rgb*pow(sdot,1200.f)*.55f;
                    float disc=smoothstep(.99935f,.99972f,sdot);
                    if(y>-.02f)
                    {
                        float2 mp=d.xz*260.f;
                        float mott=.80f+.20f*fbm(mp*1.7f+3.1f);
                        ncol+=_SunColor.rgb*disc*3.0f*mott;
                    }
                    if(y>.02f&&_Stars>.01f)
                    {
                        float2 sp=d.xz/max(d.y+.32f,.12f)*95.f;
                        float2 cell=floor(sp);
                        float h=h21(cell);
                        float star=step(.9925f,h);
                        float tw=.62f+.38f*sin(_Time.y*(1.3f+h*5.f)+h*40.f);
                        float d2=length(frac(sp)-.5f);
                        star*=smoothstep(.42f,.05f,d2);
                        half3 sc=lerp(half3(.75f,.85f,1.f),half3(1.f,.95f,.82f),frac(h*17.f));
                        ncol+=sc*star*tw*_Stars*2.4f*smoothstep(.02f,.16f,y);
                    }
                    if(y>.015f)
                    {
                        float2 cp=d.xz/max(d.y+.16f,.08f)*1.35f;
                        float warp=fbm(cp*.6f+float2(_Time.y*.006f,3.2f));
                        float c=fbm(cp*1.45f+float2(warp*1.2f+_Time.y*.004f,0.f));
                        float cover=smoothstep(.52f-.30f*_Clouds,.80f-.16f*_Clouds,c)*smoothstep(.015f,.14f,y);
                        half3 cloudCol=lerp(half3(.09f,.12f,.21f),half3(.30f,.36f,.52f),saturate(c*1.15f));
                        cloudCol+=_SunColor.rgb*pow(sdot,6.f)*.30f;
                        ncol=lerp(ncol,cloudCol,cover*.70f);
                    }
                    return fixed4(ncol*_Exposure,1);
                }
                float3 sky=lerp(_Horizon.rgb,_Mid.rgb,smoothstep(0.f,.32f,y));
                sky=lerp(sky,_Zenith.rgb,smoothstep(.28f,.92f,y));
                // Below-horizon haze and distant ice sheet.
                float3 below=lerp(_Horizon.rgb,_Ground.rgb,smoothstep(0.f,-.25f,y));
                below=lerp(below,half3(.72f,.79f,.88f),smoothstep(-.08f,-.55f,y));
                half3 col=y>0?sky:below;
                float3 sun=normalize(_SunDir.xyz);
                float sdot=saturate(dot(d,y));
                // Warm horizon scattering around sun.
                float sunHaze=pow(sdot,6.f)*(1.f-smoothstep(0.f,.42f,y));
                col+=half3(1.f,.82f,.6f)*sunHaze*.38f;
                float halo=pow(sdot,96.f);
                col+=_SunColor.rgb*halo*.55f;
                float disc=smoothstep(.9992f,.99965f,sdot);
                col+=_SunColor.rgb*disc*6.f;
                if(y>.015f)
                {
                    float2 cp=d.xz/max(d.y+.16f,.08f)*1.35f;
                    float warp=fbm(cp*.6f+float2(_Time.y*.008f,3.2f));
                    float c=fbm(cp*1.45f+float2(warp*1.2f+_Time.y*.005f,0.f));
                    float cover=smoothstep(.50f-.32f*_Clouds,.78f-.18f*_Clouds,c)*smoothstep(.015f,.16f,y);
                    half3 cloudCol=lerp(half3(.62f,.72f,.86f),half3(1.f,.98f,.95f),saturate(c*1.25f));
                    cloudCol+=_SunColor.rgb*pow(sdot,4.f)*.35f;
                    col=lerp(col,cloudCol,cover*.82f);
                }
                // Faint high-altitude aurora ribbons toward the north sky.
                if(_Aurora>.01f && y>.12f)
                {
                    float az=atan2(d.x,d.z);
                    float band=sin(az*3.2f+sin(az*7.f+1.3f)*.7f+_Time.y*.05f);
                    float curtain=smoothstep(.15f,.75f,band)*smoothstep(.06f,.3f,y)*smoothstep(.85f,.4f,y);
                    float wisps=fbm(float2(az*5.f+_Time.y*.03f,y*11.f));
                    half3 aur=lerp(half3(.2f,1.f,.72f),half3(.55f,.42f,1.f),saturate(fbm(float2(az*2.6f,1.7f))*1.4f));
                    col+=aur*curtain*smoothstep(.35f,.8f,wisps)*_Aurora*.42f;
                }
                return fixed4(col*_Exposure,1);
            }
            ENDCG
        }
    }
    FallBack Off
}

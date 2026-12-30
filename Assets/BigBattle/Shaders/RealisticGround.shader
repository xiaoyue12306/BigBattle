Shader "BigBattle/RealisticGround"
{
    Properties
    {
        _BaseColor ("Deck Color", Color) = (.32,.35,.39,1)
        _BaseColor2 ("Deck Color B", Color) = (.22,.25,.29,1)
        _SnowColor ("Snow", Color) = (.74,.8,.9,1)
        _SnowAmount ("Snow Amount", Range(0,1)) = 1
        _LineColor ("Guide Line Color", Color) = (.95,.62,.12,1)
        _AccentColor ("Ring Color", Color) = (.85,.9,.96,1)
        _Metallic ("Metallic", Range(0,1)) = .15
        _Glossiness ("Smoothness", Range(0,1)) = .42
        _SnowSize ("Arena Half X,Z", Vector) = (22,34,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.5
        fixed4 _BaseColor,_BaseColor2,_SnowColor,_LineColor,_AccentColor; float4 _SnowSize;
        half _SnowAmount,_Metallic,_Glossiness;
        struct Input { float3 worldPos; };
        float h21(float2 p){ p=frac(p*float2(127.1f,311.7f)); p+=dot(p,p+34.5f); return frac(p.x*p.y); }
        float n2(float2 p)
        {
            float2 i=floor(p), f=frac(p); f=f*f*(3.f-2.f*f);
            return lerp(lerp(h21(i),h21(i+float2(1,0)),f.x),lerp(h21(i+float2(0,1)),h21(i+float2(1,1)),f.x),f.y);
        }
        float fbm(float2 p){ return n2(p)*.55f+n2(p*2.1f+11.3f)*.3f+n2(p*4.3f+4.7f)*.15f; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p=IN.worldPos.xz;
            float n=fbm(p*.35f);
            float fine=n2(p*4.2f)*.6f+n2(p*13.0f)*.4f;
            // 4m deck panels with recessed seams.
            float2 cell=floor(p*.25f);
            float2 f=frac(p*.25f);
            float seam=min(min(f.x,1.f-f.x),min(f.y,1.f-f.y));
            half3 col=lerp(_BaseColor.rgb,_BaseColor2.rgb,h21(cell)*.65f+n*.25f);
            col*=.82f+.32f*fine;
            col*=lerp(.55f,1.f,smoothstep(0.f,.022f,seam));
            // Steel drainage strips every 8 metres along X.
            float strip=abs(frac(p.y*.125f)-.5f);
            float stripMask=1.f-smoothstep(.035f,.05f,abs(frac(p.x*.125f+.125f)-.5f));
            col=lerp(col,col*.72f,stripMask*.7f);
            // Distance to arena edges and centre.
            float edgeX=_SnowSize.x-abs(p.x);
            float edgeZ=_SnowSize.y-abs(p.y);
            float edge=min(edgeX,edgeZ);
            float snowDrift=smoothstep(2.2f,-.6f,edge+(n-.5f)*3.2f);
            float patches=smoothstep(.68f,.82f,n2(p*.22f+9.1f))*.38f*smoothstep(1.5f,9.f,edge);
            float snow=saturate(snowDrift+patches)*_SnowAmount;
            // Ice sheen on concrete.
            float iceMask=smoothstep(.55f,.75f,n2(p*.5f+3.3f));
            col=lerp(col,col*.88f+half3(.02f,.025f,.03f),iceMask*.4f);
            // Centre control pad: lighter circle, outer ring and tick marks.
            float r=length(p);
            float pad=smoothstep(7.3f,7.12f,r);
            half3 padCol=lerp(_BaseColor.rgb*1.18f,half3(.46f,.49f,.52f),.35f)*(.86f+.2f*fine);
            // Radial panel seams inside pad.
            float ang=atan2(p.y,p.x);
            float radial=smoothstep(.96f,1.f,abs(sin(ang*6.f)));
            padCol*=1.f-radial*.22f;
            col=lerp(col,padCol,pad);
            float ring=exp(-pow((r-7.35f)*9.f,2.f));
            float inner=exp(-pow((r-2.2f)*16.f,2.f));
            col=lerp(col,_AccentColor.rgb,ring*.85f);
            col=lerp(col,_AccentColor.rgb,inner*.5f);
            float ticks=(step(.5f,frac(ang*12.f/6.28318f))*.5f+.5f)*smoothstep(.18f,.08f,abs(r-7.9f));
            col=lerp(col,_LineColor.rgb,ticks*.85f*step(.3f,pad));
            // Hazard stripes along approach lanes x = +-10.
            float lane=smoothstep(.5f,.38f,abs(abs(p.x)-10.f))*(1.f-pad)*smoothstep(15.f,12.5f,abs(p.y));
            float diag=frac((p.x+p.y)*.75f);
            float stripes=smoothstep(.42f,.46f,diag)*(1.f-smoothstep(.88f,.92f,diag));
            col=lerp(col,lerp(col,_LineColor.rgb*.85f,stripes*.8f),lane*.35f*smoothstep(.4f,.65f,fine));
            // Snow covers paint.
            col=lerp(col,_SnowColor.rgb*(.86f+.2f*fine),snow);
            o.Albedo=col;
            o.Metallic=lerp(_Metallic,0.02f,snow);
            o.Smoothness=clamp(lerp(lerp(_Glossiness,.72f,iceMask),.22f,snow),.05f,.95f);
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}

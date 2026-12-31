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
        _Garden ("Garden Mode", Range(0,1)) = 0
        _MossColor ("Moss Color", Color) = (.035,.062,.03,1)
        _WaterColor ("Water Color", Color) = (.012,.035,.05,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.5
        fixed4 _BaseColor,_BaseColor2,_SnowColor,_LineColor,_AccentColor,_MossColor,_WaterColor; float4 _SnowSize;
        half _SnowAmount,_Metallic,_Glossiness,_Garden;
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
            if(_Garden>.5f)
            {
                // JADE TERRACE night courtyard: bluestone slabs, lotus medallion pad, koi pond ring, timber lanes.
                float2 p=IN.worldPos.xz;
                float r=length(p);
                float n=fbm(p*.30f);
                float fine=n2(p*4.6f)*.6f+n2(p*14.0f)*.4f;
                float ang=atan2(p.y,p.x);
                float edge=min(_SnowSize.x-abs(p.x),_SnowSize.y-abs(p.y));
                half3 col; half gloss;
                if(edge<-0.15f)
                {
                    float bank=smoothstep(.35f,.7f,n2(p*.16f+4.1f));
                    col=lerp(_MossColor.rgb,_WaterColor.rgb,bank);
                    gloss=lerp(.42f,.88f,bank);
                }
                else
                {
                    float2 q=p/0.92f;
                    q.x+=floor(q.y)*.5f;
                    float2 cell=floor(q);
                    float2 f=frac(q);
                    float seam=min(min(f.x,1.f-f.x),min(f.y,1.f-f.y));
                    half3 slab=lerp(_BaseColor.rgb,_BaseColor2.rgb,h21(cell)*.8f+n*.2f);
                    slab*=.86f+.26f*fine;
                    half3 mossJ=lerp(_MossColor.rgb,half3(.022f,.04f,.02f),n2(p*3.1f));
                    col=lerp(slab,mossJ,1.f-smoothstep(.012f,.055f,seam));
                    gloss=lerp(.30f,.52f,h21(cell)*.6f+n2(p*2.3f)*.4f);
                    // koi pond ring around the central pad
                    float pr=smoothstep(8.80f,8.96f,r)*(1.f-smoothstep(11.46f,11.64f,r));
                    float ripple=fbm(p*1.6f+float2(0.f,_Time.y*.06f));
                    half3 water=lerp(_WaterColor.rgb,_WaterColor.rgb*2.1f+n2(p*2.6f+_Time.y*.08f)*.45f,ripple*.55f);
                    float2 lq=p*1.15f;
                    float2 lc=floor(lq);
                    float lh=h21(lc+7.7f);
                    float2 lf=frac(lq)-.5f;
                    float padMask=step(.72f,lh)*smoothstep(.26f,.21f,length(lf)+.05f*sin(atan2(lf.y,lf.x)*5.f+lh*20.f));
                    half3 lily=lerp(half3(.035f,.085f,.035f),half3(.06f,.13f,.05f),n2(p*6.f));
                    col=lerp(col,water,pr);
                    col=lerp(col,lily,padMask*pr*.92f);
                    gloss=lerp(gloss,.92f,pr);
                    float rim=smoothstep(.15f,.05f,abs(r-8.88f))+smoothstep(.15f,.05f,abs(r-11.56f));
                    col=lerp(col,_AccentColor.rgb*(.55f+.25f*fine),saturate(rim)*.85f);
                    gloss=lerp(gloss,.38f,saturate(rim));
                    float pad=smoothstep(8.54f,8.36f,r);
                    half3 padCol=lerp(_BaseColor.rgb*1.45f,half3(.33f,.32f,.29f),.45f)*(.88f+.18f*fine);
                    float petals=abs(sin(ang*8.f));
                    float petalMask=smoothstep(.12f,.55f,petals)*smoothstep(2.4f,3.2f,r)*(1.f-smoothstep(6.1f,6.9f,r));
                    padCol=lerp(padCol,padCol*.76f,petalMask*.55f);
                    padCol*=1.f-smoothstep(.965f,1.f,abs(sin(ang*12.f)))*.16f;
                    float ring1=exp(-pow((r-7.35f)*10.f,2.f));
                    float ring2=exp(-pow((r-2.2f)*18.f,2.f));
                    float ring3=exp(-pow((r-5.35f)*14.f,2.f))*.55f;
                    padCol=lerp(padCol,_LineColor.rgb,saturate(ring1+ring2+ring3)*.8f);
                    float spoke=smoothstep(.3f,.9f,abs(sin(ang*4.f)))*smoothstep(2.35f,2.55f,r)*(1.f-smoothstep(6.9f,7.25f,r));
                    padCol=lerp(padCol,_LineColor.rgb*.8f,spoke*.38f);
                    col=lerp(col,padCol,pad);
                    gloss=lerp(gloss,.30f,pad);
                    float lane=smoothstep(.80f,.64f,abs(abs(p.x)-10.1f))*smoothstep(27.5f,25.5f,abs(p.y))*(1.f-pad)*(1.f-pr);
                    float plankFrac=frac(p.y*1.1f);
                    float plankSeam=smoothstep(.05f,.0f,min(plankFrac,1.f-plankFrac));
                    float woodTone=lerp(.72f,1.15f,h21(float2(floor(p.y*1.1f),floor(p.x*2.f))));
                    half3 wood=half3(.16f,.098f,.056f)*woodTone;
                    wood=lerp(wood,wood*.32f,plankSeam);
                    wood*=1.f-.25f*smoothstep(.55f,.75f,n2(p*3.f));
                    col=lerp(col,wood,lane*.92f);
                    gloss=lerp(gloss,.34f,lane);
                }
                o.Albedo=col;
                o.Metallic=lerp(.12f,.04f,gloss);
                o.Smoothness=clamp(gloss,.05f,.95f);
                o.Alpha=1;
                return;
            }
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

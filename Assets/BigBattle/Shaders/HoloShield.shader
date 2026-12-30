Shader "BigBattle/HoloShield"
{
    Properties
    {
        [HDR] _Color ("Base Color", Color) = (.2,.7,1,1)
        [HDR] _HexColor ("Hex Color", Color) = (.6,.9,1,1)
        _Alpha ("Alpha", Range(0,2)) = .85
        _HexScale ("Hex Scale", Float) = 5
        _Flash ("Hit Flash", Range(0,1)) = 0
        _ScanSpeed ("Scan Speed", Float) = 1.2
        _Fresnel ("Fresnel", Range(0,3)) = 1.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Color,_HexColor; half _Alpha,_HexScale,_Flash,_ScanSpeed,_Fresnel;
            struct a { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; float3 view:TEXCOORD3; };
            v vert(a i)
            {
                v o; o.pos=UnityObjectToClipPos(i.vertex); o.uv=i.uv;
                o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(i.normal);
                o.view=normalize(_WorldSpaceCameraPos-o.world);
                return o;
            }
            float hexDist(float2 p)
            {
                p=abs(p);
                return max(dot(p,normalize(float2(1,1.7320508))),p.x);
            }
            float hexEdge(float2 uv)
            {
                float2 r=float2(1.0,1.7320508);
                float2 h=r*.5;
                float2 a=floor(uv/r);
                float2 b=floor((uv-h)/r)+.5;
                float2 gv=frac(uv/r)-.5;
                float2 ga=frac((uv-h)/r)-.5;
                float ea=hexDist(ga), eb=hexDist(gv);
                return abs(ea<eb?ea:eb);
            }
            fixed4 frag(v i):SV_Target
            {
                float2 uv=i.uv;
                float2 hp=uv*float2(_HexScale*1.8f,_HexScale);
                // Two offset hex lattices blended for continuous cells.
                float e1=hexEdge(hp);
                float e2=hexEdge(hp+float2(.5f,.866f));
                float edge=min(e1,e2);
                float lines=1.f-smoothstep(.015f,.085f,edge);
                float cell=smoothstep(.02f,.14f,edge);
                float scan=pow(.5f+.5f*sin(i.world.y*7.0f-_Time.y*_ScanSpeed*4.f+uv.x*8.f),8.f);
                float border=pow(saturate(1.f-abs(uv.y*2.f-1.f)),1.3f)*pow(saturate(1.f-abs(uv.x*2.f-1.f)),6.f);
                float3 n=normalize(i.normal);
                half fres=pow(1.f-saturate(dot(n,normalize(i.view))),2.2f)*_Fresnel;
                // Subtle horizontal ripple across surface.
                float wave=.86f+.14f*sin((uv.x*16.f+uv.y*4.f)+_Time.y*2.2f);
                half3 col=_Color.rgb*(.28f+cell*.38f+scan*.35f)+_HexColor.rgb*lines*1.5f+half3(1,1,1)*_Flash*2.2f+_Color.rgb*border*.6f;
                half alpha=(.10f+lines*.65f+scan*.25f+border*.45f+fres*.55f)*_Alpha+_Flash*1.2f;
                alpha=saturate(alpha*wave);
                return fixed4(col,alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}

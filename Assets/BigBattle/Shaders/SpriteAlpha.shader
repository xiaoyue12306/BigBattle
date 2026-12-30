Shader "BigBattle/SpriteAlpha"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color;
            struct a { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v vert(a i){ v o; o.pos=UnityObjectToClipPos(i.vertex); o.uv=TRANSFORM_TEX(i.uv,_MainTex); o.color=i.color*_Color; return o; }
            fixed4 frag(v i):SV_Target { fixed4 t=tex2D(_MainTex,i.uv); return fixed4(t.rgb*i.color.rgb,t.a*i.color.a); }
            ENDCG
        }
    }
    FallBack Off
}

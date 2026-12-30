Shader "BigBattle/SoftShadow"
{
    Properties { _Color ("Shadow", Color) = (.01,.02,.05,.62) }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Offset -1,-1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct a { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v vert(a i){ v o; o.pos=UnityObjectToClipPos(i.vertex); o.uv=i.uv; return o; }
            fixed4 frag(v i):SV_Target
            {
                float2 p=i.uv*2.0-1.0; float d=length(p);
                float a=pow(saturate(1.0-d),1.5);
                return fixed4(_Color.rgb,_Color.a*a);
            }
            ENDCG
        }
    }
    FallBack Off
}

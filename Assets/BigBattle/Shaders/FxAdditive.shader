Shader "BigBattle/FxAdditive"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 1
        _Flicker ("Flicker", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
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
            sampler2D _MainTex; float4 _MainTex_ST;
            fixed4 _Color; half _Intensity,_Flicker;
            struct a { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float3 world:TEXCOORD1; };
            v vert(a i)
            {
                v o; o.pos=UnityObjectToClipPos(i.vertex); o.uv=TRANSFORM_TEX(i.uv,_MainTex); o.color=i.color;
                o.world=mul(unity_ObjectToWorld,i.vertex).xyz; return o;
            }
            fixed4 frag(v i):SV_Target
            {
                fixed4 tex=tex2D(_MainTex,i.uv);
                fixed4 c=tex*i.color*_Color;
                if(_Flicker>.001f)
                {
                    half f=1.f-_Flicker*.5f*(1.f+sin(_Time.y*43.f+i.world.x*7.f+i.world.z*5.f));
                    c.rgb*=f;
                }
                return fixed4(c.rgb*_Intensity,c.a);
            }
            ENDCG
        }
    }
    FallBack Off
}

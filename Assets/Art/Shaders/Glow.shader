// 加色发光：光门、光屑、光柱、粒子都用它。支持 UV 滚动与顶点色。
Shader "Fish/Glow"
{
    Properties
    {
        _MainTex ("贴图", 2D) = "white" {}
        _Color ("颜色", Color) = (0.6,1,1,1)
        _Intensity ("强度", Float) = 1
        _ScrollX ("UV 滚动X", Float) = 0
        _ScrollY ("UV 滚动Y", Float) = 0
        _SoftFade ("Y向柔化", Range(0,1)) = 0
        _NearFade ("贴近淡出", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Intensity;
            float _ScrollX;
            float _ScrollY;
            float _SoftFade;
            float _NearFade;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 uvy : TEXCOORD1;
                float3 world : TEXCOORD3;
                fixed4 color : COLOR;
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) + float2(_ScrollX, _ScrollY) * _Time.y;
                o.uvy = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color * _Color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 c = tex * i.color * _Intensity;
                c.a *= 1.0 - _SoftFade * saturate(i.uvy.y);
                if (_NearFade > 0.001) { float d = distance(_WorldSpaceCameraPos, i.world); c *= saturate((d - _NearFade) / max(_NearFade * 1.2, 0.01)); }
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    FallBack "Unlit/Transparent"
}

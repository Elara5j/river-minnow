// 水面：透明带色、菲涅尔亮边、波光闪烁，两岸用 UV 柔化，不会出现硬边矩形。
Shader "Fish/Water"
{
    Properties
    {
        _Shallow ("浅色", Color) = (0.55,0.88,0.92,1)
        _Deep ("深色", Color) = (0.05,0.35,0.45,1)
        _FresnelColor ("菲涅尔色", Color) = (0.8,1,1,1)
        _Alpha ("基础透明度", Range(0,1)) = 0.26
        _FresnelPower ("菲涅尔锐度", Range(0.5,8)) = 3.5
        _WaveHeight ("波高", Float) = 0.16
        _WaveScale ("波密度", Float) = 0.55
        _WaveSpeed ("波速", Float) = 1.0
        _Smoothness ("高光柔度", Range(0,1)) = 0.85
        _RippleTex ("波光贴图", 2D) = "gray" {}
        _RippleTiling ("波光密度", Float) = 0.16
        _RippleStrength ("波光强度", Float) = 0.6
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _RippleTex;
            fixed4 _Shallow;
            fixed4 _Deep;
            fixed4 _FresnelColor;
            half _Alpha;
            half _FresnelPower;
            float _WaveHeight;
            float _WaveScale;
            float _WaveSpeed;
            half _Smoothness;
            float _RippleTiling;
            float _RippleStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                float edge : TEXCOORD3;
            };

            v2f vert (appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y * _WaveSpeed;
                float w = sin(wp.x * _WaveScale + t) * 0.6
                        + sin(wp.z * _WaveScale * 1.37 + t * 1.31) * 0.4
                        + sin((wp.x + wp.z) * _WaveScale * 0.61 - t * 0.77) * 0.28;
                v.vertex.y += w * _WaveHeight;

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = WorldSpaceViewDir(v.vertex);
                // uv.x 为横跨河道的 0~1，靠岸处透明度归零，避免硬边
                o.edge = saturate(min(v.uv.x, 1.0 - v.uv.x) / 0.10);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 V = normalize(i.viewDir);
                float t = _Time.y * _WaveSpeed;
                float nx = sin(i.worldPos.x * 1.9 + t * 1.3) * cos(i.worldPos.z * 1.6 + t * 0.9);
                float nz = cos(i.worldPos.z * 2.1 - t * 1.1) * sin(i.worldPos.x * 1.7 + t);
                float3 N = normalize(float3(nx * 0.12, 1.0, nz * 0.12));

                float facing = dot(V, N);                 // >0 在水上看，<0 在水下仰视
                half up = saturate(facing);
                half fres = pow(1.0 - up, _FresnelPower);

                float2 ruv = i.worldPos.xz * _RippleTiling;
                float r1 = tex2D(_RippleTex, ruv + float2(_Time.y * 0.010, _Time.y * 0.013)).r;
                float r2 = tex2D(_RippleTex, ruv * 1.7 - float2(_Time.y * 0.016, _Time.y * 0.009)).r;
                float sparkle = saturate(r1 * r2 * 2.4);

                half3 col;
                half a;
                if (facing < 0)
                {
                    // 水下仰视：当作一层暗青色"水面天花板"，只有细碎波光透光
                    col = _Deep.rgb * 1.25 + _FresnelColor.rgb * sparkle * 0.22;
                    a = _Alpha * 1.05 + sparkle * 0.07;
                }
                else
                {
                    col = lerp(_Deep.rgb, _Shallow.rgb, 0.45);
                    col += _FresnelColor.rgb * fres * 0.45;
                    col += _FresnelColor.rgb * sparkle * _RippleStrength;
                    a = _Alpha + fres * 0.40 + sparkle * 0.14;
                }

                a *= i.edge;
                return fixed4(col, saturate(a));
            }
            ENDCG
        }
    }
    FallBack Off
}

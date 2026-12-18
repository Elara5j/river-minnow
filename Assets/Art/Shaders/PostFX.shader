// 水下后期：轻微水波扭曲 + 暗角 + 冷调分级 + 颗粒。内置管线 OnRenderImage 使用。
Shader "Fish/PostFX"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _Tint ("色调", Color) = (0.82, 0.96, 1.0, 1)
        _Saturation ("饱和度", Range(0,2)) = 1.05
        _Vignette ("暗角", Range(0,2)) = 0.55
        _Wave ("水波扭曲", Range(0,0.02)) = 0.0022
        _Grain ("颗粒", Range(0,0.2)) = 0.02
        _DepthTint ("深度压暗", Range(0,1)) = 0.25
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Tint;
            half _Saturation;
            half _Vignette;
            half _Wave;
            half _Grain;
            half _DepthTint;

            float hash21 (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x += sin(uv.y * 34.0 + _Time.y * 1.7) * _Wave;
                uv.y += cos(uv.x * 28.0 + _Time.y * 1.3) * _Wave;

                fixed3 col = tex2D(_MainTex, uv).rgb;

                half luma = dot(col, half3(0.299, 0.587, 0.114));
                col = lerp(half3(luma, luma, luma), col, _Saturation);
                col *= _Tint.rgb * (1.0 - _DepthTint * (1.0 - luma));

                float2 d = uv - 0.5;
                half vig = saturate(1.0 - dot(d, d) * _Vignette * 2.2);
                col *= vig;

                half g = (hash21(uv * _ScreenParams.xy + _Time.y) - 0.5) * _Grain;
                col += g;

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}

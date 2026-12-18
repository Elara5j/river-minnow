// 水下天幕：按视角方向做纵向渐变，制造"望向上方更亮"的深度感。
Shader "Fish/SkyGradient"
{
    Properties
    {
        _TopColor ("顶部色", Color) = (0.35,0.72,0.82,1)
        _MidColor ("中部色", Color) = (0.09,0.36,0.46,1)
        _BottomColor ("底部色", Color) = (0.02,0.10,0.15,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Front
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _TopColor;
            fixed4 _MidColor;
            fixed4 _BottomColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(mul((float3x3)unity_ObjectToWorld, v.vertex.xyz));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float h = i.dir.y * 0.5 + 0.5;
                fixed3 c = lerp(_BottomColor.rgb, _MidColor.rgb, saturate(h * 2.0));
                c = lerp(c, _TopColor.rgb, saturate((h - 0.5) * 2.0));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    FallBack "Skybox/Procedural"
}

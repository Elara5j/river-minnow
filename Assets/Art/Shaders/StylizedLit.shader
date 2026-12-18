// 卡通水下光照：包裹式半兰伯特 + 边缘光 + 环境球谐，支持顶点色与顶点风摆。
Shader "Fish/StylizedLit"
{
    Properties
    {
        _Color ("染色", Color) = (1,1,1,1)
        _MainTex ("贴图", 2D) = "white" {}
        _Smoothness ("高光柔度", Range(0,1)) = 0.35
        _SpecStrength ("高光强度", Range(0,2)) = 0.3
        _Wrap ("包裹光照", Range(0,1)) = 0.45
        _RimColor ("边缘光颜色", Color) = (0.45,0.85,1,1)
        _RimStrength ("边缘光强度", Range(0,2)) = 0.35
        _RimPower ("边缘光锐度", Range(0.5,8)) = 3.5
        _EmissionColor ("自发光", Color) = (0,0,0,1)
        _Emission ("自发光强度", Range(0,3)) = 0
        _Sway ("摆动强度", Range(0,2)) = 0
        _SwaySpeed ("摆动速度", Float) = 1.2
        _Tint2 ("暗部补色", Color) = (0.35,0.55,0.65,1)
        _AmbientBoost ("环境补光", Range(0,2)) = 1
        _CausticTex ("焦散图", 2D) = "black" {}
        _CausticStrength ("焦散强度", Range(0,3)) = 0
        _CausticTiling ("焦散密度", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Stylized vertex:vert addshadow fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _RimColor;
        fixed4 _EmissionColor;
        fixed4 _Tint2;
        half _Smoothness;
        half _SpecStrength;
        half _Wrap;
        half _RimStrength;
        half _RimPower;
        half _Emission;
        half _AmbientBoost;
        float _Sway;
        float _SwaySpeed;
        sampler2D _CausticTex;
        half _CausticStrength;
        float _CausticTiling;

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
            float3 viewDir;
            float3 worldNormal;
            float3 worldPos;
        };

        void vert (inout appdata_full v)
        {
            if (_Sway > 0.001)
            {
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float phase = wp.x * 0.85 + wp.z * 0.55;
                float mask = v.texcoord.y * v.texcoord.y;
                float t = _Time.y * _SwaySpeed;
                float s = sin(t + phase) * 0.6 + sin(t * 1.73 + phase * 2.1) * 0.4;
                v.vertex.xyz += float3(s * 0.28, 0.0, s * 0.16) * mask * _Sway;
            }
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            half4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color * IN.color;
            o.Albedo = tex.rgb;
            o.Gloss = _Smoothness;
            o.Specular = _SpecStrength;
            o.Alpha = 1;

            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal)));
            o.Emission = _RimColor.rgb * pow(rim, _RimPower) * _RimStrength
                       + _EmissionColor.rgb * _Emission;

            if (_CausticStrength > 0.001)
            {
                float2 cuv = IN.worldPos.xz * 0.045 * _CausticTiling + _Time.y * float2(0.021, 0.013);
                half3 ca = tex2D(_CausticTex, cuv).rgb;
                half up = saturate(normalize(IN.worldNormal).y);
                // 只有水面以下才吃焦散，岸上不受影响
                half underWater = saturate(-IN.worldPos.y * 1.6 + 0.1);
                o.Emission += ca * _CausticStrength * up * underWater;
            }
        }

        // 包裹式半兰伯特 + 冷色暗部 + 高光
        half4 LightingStylized (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half ndl = dot(s.Normal, lightDir);
            half wrapped = saturate((ndl + _Wrap) / (1.0 + _Wrap));
            half3 ambient = ShadeSH9(half4(s.Normal, 1.0)) * _AmbientBoost;

            half3 h = normalize(lightDir + viewDir);
            half spec = pow(saturate(dot(s.Normal, h)), lerp(64.0, 8.0, s.Gloss)) * s.Specular * atten;

            half3 diffuse = s.Albedo * _LightColor0.rgb * (wrapped * atten);
            half3 shadeTint = lerp(_Tint2.rgb, half3(1,1,1), wrapped);
            half3 col = diffuse * shadeTint + s.Albedo * ambient + _LightColor0.rgb * spec;

            half4 c;
            c.rgb = col;
            c.a = s.Alpha;
            return c;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

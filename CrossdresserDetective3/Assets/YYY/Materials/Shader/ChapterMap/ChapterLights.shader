Shader "FTGirl/Chapter Map/Lights"
{
    Properties { _Daylight ("Daylight", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _UnscaledTime, _Daylight;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 color : COLOR;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityWorldToClipPos(o.world);
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.uv = v.texcoord;
                o.color = v.color.rgb;
                if (v.texcoord.z < 0.5)
                {
                    // 灯晕面向相机，限制远近镜头下的屏幕半径。
                    float radius = v.color.a * abs(UNITY_MATRIX_P._m11) / max(o.pos.w, 0.01);
                    float minRadius = v.texcoord.w < 0 ? 0.006 : 0.042 * min(1, v.color.a);
                    minRadius *= 1 - 0.42 * smoothstep(105, 240, o.pos.w);
                    float2 offset = (v.texcoord.xy * 2 - 1) * clamp(radius, minRadius, 0.092);
                    offset.x *= _ScreenParams.y / _ScreenParams.x;
                    o.pos.xy += offset * o.pos.w;
                }
                if (v.texcoord.w >= 0)
                {
                    float phase = frac(_UnscaledTime * (0.67 + v.texcoord.w * 0.15) + v.texcoord.w);
                    float pulse = 1 - smoothstep(0.04, 0.24, abs(phase - 0.5));
                    o.color *= 0.34 + pulse * 1.18;
                }
                o.color *= 1 - 0.44 * smoothstep(115, 265, o.pos.w);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv.xy;
                float2 xy = uv * 2 - 1;
                float shape = i.uv.z;
                if (shape < 0.5)
                {
                    float r = length(xy);
                    half core = 1 - smoothstep(0.043, 0.125, r);
                    half glow = exp2(-4.6 * r) * saturate(1 - r);
                    half streak = exp2(-abs(xy.y) * 52 - abs(xy.x) * 4);
                    if (_Daylight > 0.5)
                    {
                        // 亮天空上保留有色灯芯，缩小光晕，避免叠加成白点。
                        half lens = 1 - smoothstep(0.05, 0.145, r);
                        return half4(i.color * (lens + 0.38 * glow + 0.13 * streak), lens * 0.94);
                    }
                    return half4(i.color * (core + glow + 0.38 * streak) + core * i.color.r * 0.2, 0);
                }
                if (shape < 1.5) return half4(i.color, 1);
                if (shape < 2.5)
                {
                    // 船侧灯光沿水面拉开，被横向细波打散。
                    float t = _UnscaledTime;
                    float x = uv.x + 0.016 * sin(uv.y * 155 + t * 1.4);
                    float ripple = sin(uv.y * 247 + sin(x * 26 + t) * 1.8 - t * 2);
                    ripple += sin(uv.y * 586 + x * 9 + t * 2.7);
                    half fade = (1 - uv.y) * smoothstep(0, 0.13, min(x, 1 - x));
                    half bands = 0.56 + 0.26 * sin(x * 50) + 0.18 * cos(x * 117);
                    half3 tint = lerp(half3(0.04, 0.38, 0.65), i.color, bands);
                    return half4(tint * fade * fade * (0.11 + 0.57 * smoothstep(0.47, 1.9, ripple)), 0);
                }
                if (shape < 3.5)
                {
                    half facing = abs(dot(normalize(UnityWorldSpaceViewDir(i.world)), normalize(i.normal)));
                    return half4(i.color * facing * (0.32 - 0.23 * uv.y), 0);
                }
                return half4(i.color * 0.36 * (1 - smoothstep(0.02, 1, dot(xy, xy))), 0);
            }
            ENDCG
        }
    }
}

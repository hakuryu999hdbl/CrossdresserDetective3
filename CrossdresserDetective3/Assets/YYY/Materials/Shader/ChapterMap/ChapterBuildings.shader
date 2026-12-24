Shader "FTGirl/Chapter Map/Buildings"
{
    Properties
    {
        _MainTex ("Facade", 2D) = "white" {}
        _Illum ("Window mask", 2D) = "black" {}
        _Roof ("Roof height", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Illum;
            float _Roof, _UnscaledTime;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 wall = tex2D(_MainTex, i.uv).rgb;
                half lit = tex2D(_Illum, i.uv).a;
                half halo = tex2Dbias(_Illum, float4(i.uv, 0, 2.6)).a;
                float3 p = i.world;
                float y = p.y;
                half vertical = saturate(1 - abs(i.normal.y));
                half moon = saturate(dot(i.normal, half3(-0.45, 0.78, -0.44)));
                half3 rgb = wall * (half3(0.16, 0.19, 0.28) + 0.10 * moon);

                // 用低频色块给不同街区染色，窗格形状沿用原模型的自发光遮罩。
                float block = dot(p.xz, float2(0.31, 0.17));
                half warm = smoothstep(-0.5, 0.55, sin(block + 0.6 * y) + 0.14 * sin(2.9 * y));
                half3 window = lerp(half3(0.47, 0.78, 1.0), half3(1.0, 0.65, 0.31), warm);
                half variation = 0.92 + 0.08 * sin(1.25 * _UnscaledTime + block + y * 4);
                rgb += window * (lit * (0.24 + wall * 0.65) + halo * 0.18) * variation;

                // 屋檐灯带及向下衰减的泛光。两款高楼在机房下方走灯带。
                float edge = _Roof > 23 ? 20.53 : _Roof > 21 ? 20.87 : _Roof - 0.11;
                float h = abs(y - edge);
                float aa = max(0.01, fwidth(y));
                half strip = saturate((0.025 - h) / aa + 0.5);
                half strength = _Roof > 12 ? 1.0 : smoothstep(0.08, 0.8, sin(_Roof * 3.1));
                strength *= lerp(_Roof > 12 ? 0.29 : 0, 1, smoothstep(4, 22, distance(p, _WorldSpaceCameraPos)));
                half3 neon = lerp(half3(0.04, 0.68, 1.0), half3(1, 0.07, 0.26),
                    smoothstep(-0.5, 0.5, sin(block * 0.44 + _Roof)));
                half spill = exp2(-h * 2.2) * 0.34 + exp2(-h * 0.38) * 0.12;
                rgb += neon * (strip * 0.88 + spill) * strength * vertical;
                rgb += (half3(0.18, 0.07, 0.025) + 0.23 * neon) * exp2(-max(y, 0) * 0.43) * vertical;
                return half4(rgb, 1);
            }
            ENDCG
        }
    }
}

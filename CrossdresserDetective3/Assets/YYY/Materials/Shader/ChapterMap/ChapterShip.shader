Shader "FTGirl/Chapter Map/Ship"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ship", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        // 船体边缘保留抗锯齿，避免 RawImage 在轮廓处透出主菜单。
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _UnscaledTime;

            half4 frag(v2f_img i) : SV_Target
            {
                half4 hull = tex2D(_MainTex, i.uv);
                // 以原图像素为单位，对齐舷窗、甲板栏杆和驾驶台。
                float2 p = float2(i.uv.x, 1 - i.uv.y) * float2(2131, 540);
                half3 gold = half3(1, 0.59, 0.21);
                half3 cyan = half3(0.08, 0.66, 1);
                half3 rgb = hull.rgb * half3(0.24, 0.29, 0.43);
                float2 cell = (p - float2(220, 226)) / float2(19, 23);
                float2 id = floor(cell);
                float seed = frac(sin(dot(id, float2(71.3, 17.1))) * 437.58);
                half deck = step(226, p.y) * step(p.y, 340) * step(249 - (p.y - 226) * 0.56, p.x) * step(p.x, 1769);
                float2 d = abs(frac(cell) - 0.5);
                half pane = (1 - smoothstep(0.21, 0.42, d.x)) * (1 - smoothstep(0.17, 0.42, d.y));
                half on = smoothstep(0.18, 0.68, seed + 0.085 * sin(_UnscaledTime * 0.9 + id.x + id.y));
                half3 tint = lerp(gold, half3(0.5, 0.86, 1), step(0.83, seed));
                rgb += deck * tint * (0.08 + (0.18 + pane * 0.69) * on);

                float upper = abs(p.y - 219);
                float lower = abs(p.y - 344);
                rgb += gold * exp2(-upper * 0.1) * step(180, p.x);
                rgb += cyan * exp2(-lower * 0.13) * step(p.x, 1570);
                rgb += gold * exp2(-abs(p.y - 154) * 0.08) * (step(290, p.x) * step(p.x, 977) + step(1290, p.x));
                rgb += hull.rgb * half3(0.72, 0.18, 0.11) * exp2(-length((p - float2(740, 114)) / float2(104, 82)));
                rgb += cyan * 0.36 * exp2(-abs(p.y - 492) * 0.05);
                return half4(rgb, hull.a);
            }
            ENDCG
        }
    }
}

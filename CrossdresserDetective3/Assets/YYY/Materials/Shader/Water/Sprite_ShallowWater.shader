Shader "FTGirl/Sprite Shallow Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _SurfaceColor ("Surface Tint", Color) = (0.55,0.73,0.75,0.14)
        _DeepColor ("Bottom Tint", Color) = (0.27,0.45,0.48,0.26)
        _EdgeColor ("Waterline Tint", Color) = (0.76,0.89,0.89,0.32)
        _WaterLevel ("Water Level", Range(0,1)) = 0.94
        _WaveHeight ("Wave Height", Range(0,0.15)) = 0.018
        _WaveCount ("Waves Across Sprite", Range(0.5,16)) = 3
        _WaveSpeed ("Wave Speed", Range(0,3)) = 0.75
        _EdgeWidth ("Waterline Width", Range(0,0.1)) = 0.019
        [Toggle(WATER_WORLD_DEPTH)] _WorldDepth ("Deep Water (World Units)", Float) = 0
        _FadeDepth ("Deep Water Fade Depth", Float) = 1.7
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SpriteVert
            #pragma fragment WaterFrag
            #pragma shader_feature_local _ WATER_WORLD_DEPTH
            #include "UnitySprites.cginc"

            half4 _SurfaceColor;
            half4 _DeepColor;
            half4 _EdgeColor;
            float _WaterLevel;
            float _WaveHeight;
            float _WaveCount;
            float _WaveSpeed;
            float _EdgeWidth;
            float _FadeDepth;

            half4 WaterFrag(v2f input) : SV_Target
            {
                float phase = input.texcoord.x * (_WaveCount * 6.2831853);
                float time = _Time.y * _WaveSpeed;
                float wave = 0.7 * sin(phase - time) + 0.3 * sin(1.73 * phase + 0.63 * time);
                #if defined(WATER_WORLD_DEPTH)
                    // Recover sprite height from UV derivatives even when sprites are batched.
                    float2 uvGradient = float2(ddx(input.texcoord.y), ddy(input.texcoord.y));
                    float unitsPerPixel = 2.0 / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11) * input.vertex.w);
                    float spriteHeight = unitsPerPixel / max(length(uvGradient), 1e-7);
                    // Keep crests inside the sprite when Water Level is 1.
                    float depth = (_WaterLevel - input.texcoord.y) * spriteHeight + (wave - 1.0) * 0.5 * _WaveHeight;
                    float fadeDepth = _FadeDepth;
                #else
                    float level = saturate(_WaterLevel + wave * _WaveHeight);
                    float depth = level - input.texcoord.y;
                    float fadeDepth = level;
                #endif
                float pixel = max(fwidth(depth), 0.0001);
                float coverage = saturate(depth / pixel + 0.5);
                float waterline = saturate((_EdgeWidth - max(depth, 0)) / pixel);

                half4 tint = lerp(_SurfaceColor, _DeepColor, saturate(depth / max(fadeDepth, 0.0001)));
                tint = lerp(tint, _EdgeColor, waterline);
                tint *= input.color;
                tint.a *= coverage * SampleSpriteTexture(input.texcoord).a;
                tint.rgb *= tint.a;
                return tint;
            }
            ENDCG
        }
    }
}

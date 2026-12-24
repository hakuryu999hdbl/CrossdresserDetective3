Shader "FTGirl/Chapter Map/Daylight"
{
    Properties
    {
        _MapTex ("City and sea", 2D) = "white" {}
        _ShipTex ("Ship", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest LEqual
        // RawImage 还会合成一次地图，水面和海鸥混色时不能降低底图的 Alpha。
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        float _UnscaledTime;
        ENDCG

        Pass
        {
            Name "Water"
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _MapTex, _ShipTex;
            float3 _Ship, _ShipRight, _ShipSize;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = smoothstep(0, 1, frac(p));
                return lerp(lerp(hash(cell), hash(cell + float2(1,0)), f.x),
                            lerp(hash(cell + float2(0,1)), hash(cell + 1), f.x), f.y);
            }

            half4 frag(v2f i) : SV_Target
            {
                // 地图上只有海域呈深蓝色，沿现有岸线遮罩，不改变建筑和陆地。
                half3 map = tex2D(_MapTex, i.uv).rgb;
                half water = smoothstep(0.045, 0.14, map.b - map.r);
                clip(water - 0.01);
                float2 right = _ShipRight.xz;
                float2 forward = float2(-right.y, right.x);
                float2 delta = i.world.xz - _Ship.xz;
                float2 p = float2(dot(delta, right), dot(delta, forward));
                float t = _UnscaledTime;
                float3 view = _WorldSpaceCameraPos - i.world;
                float dist = length(view);
                // 远处的细波小于一像素时，逐渐改用大尺度起伏。
                float footprint = fwidth(p.y);
                float nearWater = 1 - smoothstep(0.048, 0.19, footprint);
                float broad = noise(p * float2(0.13, 0.48) + t * float2(-0.07, 0.23));
                float swell = noise(p * float2(0.9, 3.1) + t * float2(0.12, 0.45));
                swell = lerp(swell, broad, smoothstep(0.19, 0.8, footprint));
                float wave = noise(p * float2(4.3, 21) + float2(t * 0.51, swell * 2 - t * 1.3));
                float glitter = noise(p * float2(8, 37) + float2(swell - t * 0.58, t * 1.7));
                float sun = saturate(1 - abs(view.x / dist - 0.10) * 1.8);
                half3 sea = lerp(half3(0.018, 0.23, 0.34), half3(0.30, 0.54, 0.64),
                    saturate(0.32 - view.y / dist + (swell - 0.4) * 0.42));
                sea += (wave - 0.5) * 0.11 * nearWater;

                // 将视线延长到水下的镜像船体，用波纹打散倒影。
                float depth = dot(view.xz, forward);
                float ratio = p.y * sign(depth) / max(0.001, abs(depth));
                float2 mirror = float2(p.x - ratio * dot(view.xz, right), ratio * view.y + i.world.y - _Ship.y);
                mirror += float2(wave - 0.5, swell + 0.25 * glitter - 0.625) * (0.06 + abs(p.y) * 0.17);
                float2 uv = mirror / _ShipSize.xy + 0.5;
                half4 hull = tex2D(_ShipTex, saturate(uv));
                float inHull = step(0, ratio) * step(max(abs(uv.x - 0.5), abs(uv.y - 0.5)), 0.5);
                sea = lerp(sea, hull.rgb * half3(0.29, 0.38, 0.44),
                    hull.a * inHull * 0.72 * exp2(-abs(p.y) * 0.68) * nearWater);
                half glint = smoothstep(0.70, 0.94, wave * 0.63 + glitter * 0.37);
                half farGlint = smoothstep(0.73, 0.95, swell) * (1 - smoothstep(1.5, 4, footprint));
                sea += half3(1.0, 0.95, 0.8) * lerp(0.33 * farGlint, glint, nearWater) * (0.10 + sun * 0.85);
                return half4(sea, water * 0.84);
            }
            ENDCG
        }

        Pass
        {
            Name "Gulls"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct v2f
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
            };

            v2f vert(appdata_base v)
            {
                float3 p = v.vertex.xyz;
                float phase = v.texcoord.w;
                float t = _UnscaledTime;
                float flap = smoothstep(0.12, 0.75, sin(t * 1.4 + phase));
                float stroke = sin(t * (12.0 + phase * 0.44) + phase);
                float span = abs(p.x);
                p.y += span * (0.12 + 0.48 * flap * stroke);
                p.x *= 1 - 0.12 * flap * stroke * stroke;
                p += v.texcoord.xyz;
                p.y += 0.34 * sin(t * 1.12 + phase);
                p.x += 0.46 * cos(t * 0.78 + phase);
                v2f o;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                half light = 0.28 + span * 0.24 - 0.22 * step(0.8, span);
                o.color = half4(light * half3(0.87, 0.94, 1), 1 - smoothstep(65, 112, o.pos.w));
                return o;
            }

            half4 frag(v2f i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}

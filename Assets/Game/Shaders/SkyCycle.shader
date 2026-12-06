Shader "NycGame/SkyCycle"
{
    // The golden-hour HDRI (same mapping as Skybox/Panoramic, 360 lat-long) with a dusk layer on top:
    // the HDRI is rotated down so its sun sets with the scene's, dimmed and tinted, then a blue-hour
    // gradient and a western afterglow are added. With _HdriScale white, _Sink 0 and black gradient
    // colours it renders exactly what Skybox/Panoramic renders. NycGame.Look.DayCycle drives it.
    Properties
    {
        [NoScaleOffset] _MainTex ("Spherical (HDR)", 2D) = "grey" {}
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
        // Linear values, set with SetVector so Unity does not gamma-convert them.
        _HdriScale ("HDRI Scale", Vector) = (1, 1, 1, 1)
        _Zenith ("Added Zenith", Vector) = (0, 0, 0, 0)
        _Horizon ("Added Horizon", Vector) = (0, 0, 0, 0)
        _Glow ("Afterglow", Vector) = (0, 0, 0, 0)
        _SunDir ("Horizontal Direction To Sun", Vector) = (1, 0, 0, 0)
        _Sink ("Sun Sink (radians)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            float4 _HdriScale, _Zenith, _Horizon, _Glow;
            float4 _SunDir;
            float _Sink;

            // Night sky globals from NycGame.Look.DayCycle (_NycStarLevel) and NycGame.Look.NightSky (the rest).
            float _NycStarLevel;
            float4 _NycConstStars[40];   // xyz direction, w brightness
            float4 _NycConstLines[64];   // pairs of end directions
            float4 _NycConstCounts;      // x stars, y lines
            float4 _NycMeteors[12];      // per meteor: (from, brightness), (to, progress), (tail, -, -, -)
            float4 _NycMeteorMask;       // a firework message in front of the sky: xyz forward, w strength
            float4 _NycMeteorMaskRight;  // xyz right, w half width as a tangent
            float4 _NycMeteorMaskUp;     // xyz up, w half height as a tangent

            // Shooting stars sit far behind the fireworks, so where a message burns they only glimmer through.
            half MeteorVisibility(float3 w)
            {
                if (_NycMeteorMask.w <= 0) return 1;
                float fw = dot(w, _NycMeteorMask.xyz);
                if (fw <= 0) return 1;
                float2 q = abs(float2(dot(w, _NycMeteorMaskRight.xyz), dot(w, _NycMeteorMaskUp.xyz))) / fw;
                float outside = max(q.x - _NycMeteorMaskRight.w, q.y - _NycMeteorMaskUp.w);
                return 1 - (1 - smoothstep(-0.006, 0.006, outside)) * _NycMeteorMask.w * 0.92;
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // A point light of angular radius `size`, widened to at least a pixel with its energy kept, so it neither
            // vanishes nor sparkles as the view moves.
            float Spot(float d, float size, float pixel)
            {
                float r = max(size, pixel);
                return exp(-d * d / (r * r)) * (size * size) / (r * r);
            }

            // Procedural stars: some cells of a grid wrapped over the sphere hold one star, kept inside its cell.
            half3 StarLayer(float3 w, float cells, float chance, float size, float pixel, float bright)
            {
                float3 cell = floor(w * cells);
                float h = Hash13(cell);
                if (h >= chance) return 0;
                float3 dir = normalize(cell + 0.25 + 0.5 * Hash33(cell + 17.0));
                if (any(floor(dir * cells) != cell)) return 0;
                float rnd = h / chance;
                float twinkle = 0.7 + 0.3 * sin(_Time.y * (1.3 + 4.0 * rnd) + rnd * 40.0);
                half3 tint = lerp(half3(0.72, 0.83, 1.0), half3(1.0, 0.86, 0.68), frac(rnd * 7.31));
                return tint * Spot(length(w - dir), size, pixel) * (0.3 + pow(rnd, 4.0) * bright) * twinkle;
            }

            half3 NightSky(float3 w, float h)
            {
                float pixel = length(fwidth(w));
                half3 col = 0;
                float above = smoothstep(0.02, 0.22, h);
                if (above > 0)
                {
                    col += StarLayer(w, 95.0, 0.05, 0.0011, pixel, 2.0);
                    col += StarLayer(w, 37.0, 0.05, 0.0016, pixel, 5.0);

                    int starCount = (int)_NycConstCounts.x, lineCount = (int)_NycConstCounts.y;
                    for (int i = 0; i < 40; i++)
                    {
                        if (i >= starCount) break;
                        float4 s = _NycConstStars[i];
                        float d = length(w - s.xyz);
                        float twinkle = 0.85 + 0.15 * sin(_Time.y * 2.7 + i * 1.7);
                        col += half3(1.0, 0.95, 0.86) * s.w * twinkle * (Spot(d, 0.0019, pixel) * 6.0 + exp(-d * d * 1.2e5) * 0.25);
                    }
                    for (int j = 0; j < 32; j++)
                    {
                        if (j >= lineCount) break;
                        float3 a = _NycConstLines[j * 2].xyz, b = _NycConstLines[j * 2 + 1].xyz;
                        float3 n = normalize(cross(a, b));
                        if (dot(cross(a, w), n) <= 0 || dot(cross(w, b), n) <= 0) continue;
                        float perp = dot(w, n), width = pixel * 0.8;
                        float gap = smoothstep(0.003, 0.0065, min(length(w - a), length(w - b)));
                        col += half3(0.45, 0.62, 1.0) * 0.07 * exp(-perp * perp / (width * width)) * gap;
                    }
                    col *= above;
                }

                half shown = MeteorVisibility(w);
                for (int m = 0; m < 4; m++)
                {
                    float4 from = _NycMeteors[m * 3], to = _NycMeteors[m * 3 + 1];
                    if (from.w <= 0) continue;
                    float tail = _NycMeteors[m * 3 + 2].x, p = to.w;
                    float total = max(acos(clamp(dot(from.xyz, to.xyz), -1.0, 1.0)), 1e-3);
                    float3 n = normalize(cross(from.xyz, to.xyz));
                    float3 t = cross(n, from.xyz);
                    float s = atan2(dot(w, t), dot(w, from.xyz)) / total;
                    float head = min(p, 1.0), behind = head - s;
                    float fade = saturate((1.0 + tail - p) / tail) * saturate(p * 6.0);
                    float perp = dot(w, n);
                    half3 meteor = 0;
                    if (behind >= 0 && behind <= tail)
                    {
                        float along = 1.0 - behind / tail;
                        float width = max(pixel * 0.7, 0.0011 * from.w) * (0.35 + 0.65 * along);
                        meteor += half3(1.0, 0.9, 0.72) * along * along * exp(-perp * perp / (width * width)) * 1.8;
                    }
                    if (p < 1.0)
                    {
                        float3 at = from.xyz * cos(head * total) + t * sin(head * total);
                        meteor += half3(1.0, 0.97, 0.9) * Spot(length(w - at), 0.0018 * from.w, pixel) * 5.0;
                    }
                    col += meteor * from.w * fade * smoothstep(-0.02, 0.06, h) * shown;
                }
                return col * _NycStarLevel;
            }

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;   // world-space view direction (skybox rotation applied)
            };

            float3 RotateY(float3 v, float degrees)
            {
                float s, c;
                sincos(radians(degrees), s, c);
                float2x2 m = float2x2(c, -s, s, c);
                return float3(mul(m, v.xz), v.y).xzy;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 rotated = RotateY(input.positionOS.xyz, _Rotation);
                o.positionCS = TransformObjectToHClip(rotated);
                o.direction = rotated;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 w = normalize(input.direction);
                float3 lifted = w;
                if (_Sink > 0)
                {
                    // Sample from higher up toward the sun (lower on the opposite side): the HDRI sun sinks by _Sink.
                    float3 axis = normalize(cross(_SunDir.xyz, float3(0, 1, 0)));
                    float s, c;
                    sincos(_Sink, s, c);
                    lifted = w * c + cross(axis, w) * s + axis * dot(axis, w) * (1 - c);
                    lifted.y = lerp(lifted.y, max(lifted.y, 0.0), saturate(_Sink * 20.0));
                }
                float3 t = normalize(RotateY(lifted, -_Rotation));
                float2 uv = float2(0.5, 1.0) - float2(atan2(t.z, t.x), acos(clamp(t.y, -1.0, 1.0))) * float2(0.5 / PI, 1.0 / PI);
                half4 tex = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                half alpha = max(_MainTex_HDR.w * (tex.a - 1.0) + 1.0, 0.0);
                half decode = _MainTex_HDR.x > 0 ? _MainTex_HDR.x * pow(alpha, _MainTex_HDR.y) : 1.0;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    const half colorSpaceDouble = 2.0;
                #else
                    const half colorSpaceDouble = 4.59479380;
                #endif
                half3 color = tex.rgb * decode * _Tint.rgb * colorSpaceDouble * _Exposure * _HdriScale.rgb;

                float h = w.y;
                // Once sinking, nothing of the HDRI shows below the horizon: its sun sets there instead of
                // glaring through the gap between the far clip and the sky. At _Sink 0 this is a no-op.
                color *= lerp(1.0, saturate(1.0 + h * 30.0), saturate(_Sink * 20.0));
                half3 gradient = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(h), 0.45)) * saturate(1.0 + h * 4.0);
                float2 flat = w.xz / max(length(w.xz), 1e-4);
                half toSun = saturate(dot(flat, _SunDir.xz) * 0.5 + 0.5);
                half3 glow = _Glow.rgb * pow(toSun, 5.0) * exp2(-abs(h) * 9.0);
                half3 night = _NycStarLevel > 0 ? NightSky(w, h) : 0;
                return half4(color + gradient + glow + night, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

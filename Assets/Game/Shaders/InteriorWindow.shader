Shader "NycGame/InteriorWindow"
{
    // One material for every window. UV0 spans the glass 0–1; UV2 = (room 0–15, lit 0 off / 1 warm / 2 cool,
    // blind 0–1, room depth in metres; negative adds painted people from _People at that depth, and then the blind
    // slot holds the 0–1 seed that picks them instead).
    // The room is ray-cast as a box behind the glass (interior mapping).
    // At night (NycNight.hlsl globals) more windows switch on, picked by a hash of the window's centre.
    Properties
    {
        _Rooms ("Room Atlas", 2D) = "grey" {}
        _Palette ("Room Palette", 2D) = "white" {}
        [NoScaleOffset] _People ("People Atlas", 2D) = "black" {}
        _LitStrength ("Lit Strength", Float) = 1.6
        _WindowWidth ("Assumed Window Width (m)", Float) = 1.4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_Rooms);   SAMPLER(sampler_Rooms);
        TEXTURE2D(_Palette);
        TEXTURE2D(_People);  SAMPLER(sampler_People);

        CBUFFER_START(UnityPerMaterial)
            float4 _Rooms_ST;
            float _LitStrength;
            float _WindowWidth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _INTERIOR_OFF
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NycNight.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 data : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 data : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float4 tangentWS : TEXCOORD4;
                float fog : TEXCOORD5;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.uv = input.uv;
                o.data = input.data;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half3 PaletteColor(int room, int row) { return LOAD_TEXTURE2D(_Palette, int2(room, row)).rgb; }

            float2 CellUV(int room, float2 local)
            {
                float2 cell = float2(room % 4, room / 4);
                return (cell + clamp(local, 0.004, 0.996)) * 0.25;
            }

            half3 Interior(Varyings input, int room, float depthM, float3 viewTS, out float hitDepth,
                           bool people, float seed, float2 sizeM, float floorM)
            {
                // Room box in window units: x, y in [0,1], z from 0 (glass) to -depth.
                float depth = max(depthM, 0.5) / _WindowWidth;
                float3 p = float3(input.uv, 0);
                float3 d = viewTS;
                d.z = min(d.z, -1e-3);
                float tx = d.x > 0 ? (1 - p.x) / max(d.x, 1e-4) : p.x / max(-d.x, 1e-4);
                float ty = d.y > 0 ? (1 - p.y) / max(d.y, 1e-4) : p.y / max(-d.y, 1e-4);
                float tz = depth / -d.z;
                float t = min(tz, min(tx, ty));
                float3 hit = p + d * t;
                hitDepth = saturate(-hit.z / depth);

                float2 du = ddx(input.uv) * 0.25, dv = ddy(input.uv) * 0.25;
                half3 color;
                if (t == tz)
                    color = SAMPLE_TEXTURE2D_GRAD(_Rooms, sampler_Rooms, CellUV(room, hit.xy), du, dv).rgb;
                else if (t == tx)
                    color = PaletteColor(room, 0) * 0.75;
                else
                    color = d.y < 0 ? PaletteColor(room, 1) : PaletteColor(room, 2);
                color *= lerp(1.0, 0.55, hitDepth);

                // Furniture silhouettes on a plane part-way into the room.
                float tf = depth * 0.55 / -d.z;
                if (tf < t)
                {
                    float2 pf = (p + d * tf).xy;
                    if (all(pf >= 0) && all(pf <= 1))
                    {
                        half mask = SAMPLE_TEXTURE2D_GRAD(_Rooms, sampler_Rooms, CellUV(room, pf), du, dv).a;
                        color = lerp(color, PaletteColor(room, 1) * 0.3, mask);
                    }
                }

                // People standing on two planes nearer than the furniture, picked by the glass's own seed from its vertex data; the far one first.
                // Atlas cells are 1 m x 2 m (8 x 2 of 256 x 512 texels); sampling stays 4 texels inside a cell so
                // coarse mips don't bleed in the neighbour or wrap the bottom row into the top.
                float2 gx = ddx(input.uv) * sizeM * float2(0.125, 0.25), gy = ddy(input.uv) * sizeM * float2(0.125, 0.25);
                if (people)
                {
                    const float2 inset = float2(4.0 / 256.0, 4.0 / 512.0);
                    [unroll] for (int k = 1; k >= 0; k--)
                    {
                        float h = frac(seed * (7.31 + k * 3.17) + k * 0.37);
                        if (h > 0.62) continue;
                        float plane = depth * (0.22 + 0.2 * k);
                        float tp = plane / -d.z;
                        if (tp >= t) continue;
                        float2 pp = (p + d * tp).xy;
                        float cx = 0.18 + 0.64 * frac(h * 13.7);
                        float2 local = float2((pp.x - cx) * sizeM.x + 0.5, (pp.y * sizeM.y + floorM) * 0.5);
                        if (pp.y < 0 || any(local < 0) || any(local > 1)) continue;
                        if (frac(h * 5.3) > 0.5) local.x = 1 - local.x;
                        uint cell = (uint)(frac(h * 31.7) * 16);
                        float2 uvP = (float2(cell % 8u, cell / 8u) + clamp(local, inset, 1 - inset)) * float2(0.125, 0.5);
                        half4 person = SAMPLE_TEXTURE2D_GRAD(_People, sampler_People, uvP, gx, gy);
                        color = lerp(color, person.rgb * lerp(1.0, 0.55, plane / depth), person.a);
                    }
                }
                return color;
            }

            // World-space centre of this window quad, the same for every pixel on it: UV0 is affine over
            // the glass rectangle, so screen derivatives give the metres per UV unit along each axis.
            float3 WindowCenter(float3 positionWS, float2 uv, out float2 sizeM)
            {
                float3 dpx = ddx(positionWS), dpy = ddy(positionWS);
                float2 dux = ddx(uv), duy = ddy(uv);
                float det = dux.x * duy.y - dux.y * duy.x;
                det = abs(det) < 1e-10 ? (det < 0 ? -1e-10 : 1e-10) : det;
                float3 pu = (dpx * duy.y - dpy * dux.y) / det;
                float3 pv = (dpy * dux.x - dpx * duy.x) / det;
                sizeM = float2(length(pu), length(pv));
                return positionWS - pu * (uv.x - 0.5) - pv * (uv.y - 0.5);
            }

            half4 frag(Varyings input) : SV_Target
            {
                int room = (int)round(input.data.x);
                int built = (int)round(input.data.y);
                float depthM = input.data.w != 0 ? abs(input.data.w) : 3.5;
                bool people = input.data.w < 0;
                float blind = people ? 0 : input.data.z;

                float3 N = normalize(input.normalWS);
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = cross(N, T) * input.tangentWS.w;
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 viewTS = float3(dot(-V, T), dot(-V, B), dot(-V, N));

                // Night: windows are at least 1.4 m apart, so a 1 m grid gives each its own hash. The odd
                // offset keeps centres laid out on round numbers away from the grid's rounding edges.
                float2 sizeM;
                float3 center = WindowCenter(input.positionWS, input.uv, sizeM);
                float3 cell = round(center + float3(0.2371, 0.4129, 0.3317));
                float pick = NycHash(cell + room * 0.37);
                float2 ignite = NycIgnite(center, NycHash(cell.zxy + 17.0));
                float share = ignite.x > 0 ? _NycLit.w : _NycLit.z;
                int lit = built > 0 ? built : (pick < share ? (frac(pick * 7.13) < 0.65 ? 1 : 2) : 0);
                half glow = ignite.x > 0 ? ignite.y * (1.0 + _NycLit.y) : 1.0 - _NycLit.x;

                half3 tint = lit == 2 ? half3(0.6, 0.7, 0.85) : PaletteColor(room, 3);
                half3 litLight = tint * (_LitStrength * glow);
                half3 light = lit > 0 ? litLight : SampleSH(N) * 0.2 + 0.015;

                half3 inside;
                #if defined(_INTERIOR_OFF)
                    inside = lit > 0 ? litLight * 0.7 : half3(0.04, 0.05, 0.06);
                #else
                    float hitDepth;
                    inside = Interior(input, room, depthM, viewTS, hitDepth, people, input.data.z, sizeM, room >= 12 ? 0.5 : 0.1) * light;
                #endif

                if (input.uv.y > 1 - blind)
                {
                    half slat = frac(input.uv.y * 24) < 0.2 ? 0.8 : 1.0;
                    inside = half3(0.86, 0.82, 0.74) * slat * (lit > 0 ? litLight * 0.8 : SampleSH(N) * 0.6 + 0.05);
                }

                // Painted sash frame and meeting rail.
                float2 uv = input.uv;
                bool frame = uv.x < 0.05 || uv.x > 0.95 || uv.y < 0.04 || uv.y > 0.96 || abs(uv.y - 0.53) < 0.02;
                Light mainLight = GetMainLight();
                if (frame)
                {
                    half3 frameColor = half3(0.8, 0.78, 0.73);
                    half3 c = frameColor * (mainLight.color * saturate(dot(N, mainLight.direction)) + SampleSH(N));
                    return half4(MixFog(c, input.fog), 1);
                }

                half NoV = saturate(dot(N, V));
                half fresnel = 0.12 + 0.7 * pow(1 - NoV, 4);
                half3 reflection = GlossyEnvironmentReflection(reflect(-V, N), 0.08, 1);
                float3 H = normalize(mainLight.direction + V);
                half3 spec = mainLight.color * pow(saturate(dot(N, H)), 200) * 0.8;
                half3 color = lerp(inside, reflection, fresnel) + spec;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}

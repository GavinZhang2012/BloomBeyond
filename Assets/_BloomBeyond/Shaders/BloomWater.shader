// Bloom Beyond stylised water (URP, unlit, opaque, cheap enough for integrated GPUs: no depth or opaque texture).
//   - Deep colour straight down, fading to a brighter horizon colour at grazing angles (fake fresnel / sky reflection).
//   - Two scrolling layers of soft "cell" ripples in world space give drifting glint lines, like moonlight on a marsh.
//   - A slow broad swell tints big patches, so a 300 m plane never reads as one flat colour.
//   - Fog applies, so the far water melts into the scene's horizon.
Shader "BloomBeyond/Water"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.03, 0.10, 0.12, 1)
        _HorizonColor ("Horizon Color", Color) = (0.10, 0.30, 0.34, 1)
        [HDR] _GlintColor ("Glint Color", Color) = (0.35, 1.1, 1.0, 1)
        _GlintAmount ("Glint Amount", Range(0, 2)) = 0.55
        _RippleScale ("Ripple Scale (m)", Float) = 2.2
        _Speed ("Speed", Float) = 0.25
        _SwellAmount ("Swell Tint", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor;
            half4 _HorizonColor;
            half4 _GlintColor;
            half _GlintAmount;
            float _RippleScale;
            float _Speed;
            half _SwellAmount;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Distance to the nearest and second-nearest moving cell point: their difference makes soft web lines.
            float Cells(float2 uv, float t)
            {
                float2 i = floor(uv), f = frac(uv);
                float d1 = 8.0, d2 = 8.0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y);
                    float2 h = Hash2(i + g);
                    float2 pt = g + 0.5 + 0.42 * sin(t + 6.2831 * h);
                    float d = length(pt - f);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                }
                return d2 - d1;
            }

            float Value(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash2(i).x, b = Hash2(i + float2(1, 0)).x, c = Hash2(i + float2(0, 1)).x, d = Hash2(i + float2(1, 1)).x;
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half graze = 1.0 - saturate(view.y);                 // 0 looking straight down, 1 at the horizon
                half3 col = lerp(_DeepColor.rgb, _HorizonColor.rgb, graze * graze);

                float t = _Time.y * _Speed;
                float2 w = i.positionWS.xz / max(_RippleScale, 0.05);
                half swell = Value(w * 0.07 + t * 0.05);
                col *= lerp(1.0 - _SwellAmount * 0.5, 1.0 + _SwellAmount * 0.5, swell);

                // Ripples are stretched sideways (wind across the water) and only sparkle in drifting patches.
                float2 ws = w * float2(0.6, 1.4);
                float c1 = Cells(ws + float2(t * 0.6, t * 0.25), t * 2.0);
                float c2 = Cells(ws * 1.7 - float2(t * 0.35, t * 0.5), t * 2.6 + 1.7);
                half lines = (1.0 - smoothstep(0.0, 0.045, c1)) * 0.7 + (1.0 - smoothstep(0.0, 0.035, c2)) * 0.4;
                lines *= smoothstep(0.45, 0.85, Value(w * 0.22 + float2(t * 0.15, -t * 0.1)));
                // Glints thin out near the camera (no noisy pattern under your feet) and in the far distance (no shimmer).
                float dist = distance(i.positionWS, GetCameraPositionWS());
                lines *= smoothstep(2.0, 8.0, dist) * (1.0 - smoothstep(60.0, 120.0, dist)) * (0.55 + 0.45 * swell);
                col += _GlintColor.rgb * lines * _GlintAmount;

                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}

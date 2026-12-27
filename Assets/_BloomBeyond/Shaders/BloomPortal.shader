// Bloom Beyond doorway portal (URP, unlit, additive-looking but opaque: cheap and sorts cleanly).
// A slow swirl of light bands spiralling into a darker heart, with a bright rim. Uses the mesh UVs (0..1 on the
// front face of a cube or a quad). _BaseColor is HDR so the rim blooms.
Shader "BloomBeyond/Portal"
{
    Properties
    {
        [HDR] _BaseColor ("Color", Color) = (1.2, 0.9, 0.6, 1)
        _CoreColor ("Heart Color", Color) = (0.05, 0.04, 0.08, 1)
        _Swirl ("Swirl", Float) = 3.0
        _Speed ("Speed", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _CoreColor;
            float _Swirl;
            float _Speed;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(1.0, 1.35);       // doorways are tall: squash the swirl to fit
                float r = length(p) * 2.0;
                float a = atan2(p.y, p.x);
                float t = _Time.y * _Speed;
                // Thin, crisp spiral arms (not a soft smear): two counter-turning sets, sharpened to ribbons.
                float arms = sin(a * 3.0 + r * _Swirl * 4.0 - t * 4.0);
                float arms2 = sin(a * 5.0 - r * _Swirl * 2.5 + t * 2.7);
                float ribbon = smoothstep(0.82, 0.98, arms) + 0.55 * smoothstep(0.88, 0.99, arms2);
                // Depth: rings rushing inward, fading into the dark heart.
                float rings = smoothstep(0.9, 1.0, sin(r * 18.0 + t * 6.0)) * 0.35;
                float depth = smoothstep(0.08, 0.75, r);
                float glow = saturate(ribbon + rings) * depth;
                // A soft inner haze so the doorway never reads as a flat card.
                float haze = (1.0 - smoothstep(0.0, 1.1, r)) * 0.22 + depth * 0.12;
                // Sparkle motes drifting toward the centre.
                float2 cell = floor(float2(a * 4.0, r * 10.0 + t * 2.0));
                float rnd = frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                float2 f = frac(float2(a * 4.0, r * 10.0 + t * 2.0)) - 0.5;
                float mote = step(0.86, rnd) * smoothstep(0.18, 0.0, length(f)) * depth;
                float edge = max(abs(i.uv.x - 0.5) * 2.0, abs(i.uv.y - 0.5) * 2.0);
                float rim = smoothstep(0.8, 0.99, edge) + 0.35 * smoothstep(0.55, 0.8, edge);
                half3 col = _CoreColor.rgb + _BaseColor.rgb * haze * 0.35;
                col += _BaseColor.rgb * glow * 0.55;
                col += _BaseColor.rgb * mote * 0.9;
                col += _BaseColor.rgb * rim * 0.75;
                col += _BaseColor.rgb * 0.06 * (0.5 + 0.5 * sin(t * 2.0));          // a slow breathing pulse
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

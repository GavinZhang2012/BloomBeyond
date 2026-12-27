// Bloom Beyond 2D-arena sky (URP, unlit, no fog, no depth write): a painted vertical gradient (zenith -> horizon band
// -> low sky) with a soft sun/moon glow and faint horizontal haze streaks. Drawn on one big quad parented to the arena
// camera, far behind everything, so it replaces the flat clear colour for one draw call. Uses the quad's UVs.
Shader "BloomBeyond/SkyGradient"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.3, 0.5, 0.85, 1)
        _Horizon ("Horizon", Color) = (0.85, 0.9, 1, 1)
        _Bottom ("Low Sky", Color) = (0.55, 0.7, 0.95, 1)
        _HorizonY ("Horizon Height (uv)", Range(0, 1)) = 0.42
        _HorizonWidth ("Horizon Width", Range(0.02, 0.6)) = 0.22
        [HDR] _Glow ("Sun Glow", Color) = (1.2, 1.1, 0.9, 1)
        _GlowPos ("Sun Glow Position (uv)", Vector) = (0.7, 0.62, 0, 0)
        _GlowSize ("Sun Glow Size", Range(0.02, 1)) = 0.28
        _Haze ("Haze Streaks", Range(0, 0.2)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry-100" }
        ZWrite Off
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Horizon, _Bottom, _Glow;
                float4 _GlowPos;
                float _HorizonY, _HorizonWidth, _GlowSize, _Haze;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float y = i.uv.y;
                // Above the horizon: horizon -> zenith (eased); below: horizon -> low sky.
                float up = saturate((y - _HorizonY) / max(1e-3, 1 - _HorizonY));
                float down = saturate((_HorizonY - y) / max(1e-3, _HorizonY));
                half3 c = lerp(_Horizon.rgb, _Top.rgb, smoothstep(0, 1, sqrt(up)));
                c = lerp(c, _Bottom.rgb, smoothstep(0, 1, down));
                // A soft bright band right at the horizon.
                float band = exp(-pow((y - _HorizonY) / _HorizonWidth, 2));
                c = lerp(c, _Horizon.rgb * 1.08, band * 0.5);
                // Faint horizontal haze streaks (cheap sines), strongest near the horizon.
                float streak = sin(y * 63.0 + sin(i.uv.x * 3.1) * 1.7) * sin(y * 23.0 - i.uv.x * 1.3);
                c += _Horizon.rgb * streak * _Haze * band;
                // Sun / moon glow: a tight core plus a wide halo (aspect-corrected for the 2:1 quad).
                float2 d = (i.uv - _GlowPos.xy) * float2(2.0, 1.0);
                float r = length(d) / _GlowSize;
                c += _Glow.rgb * (exp(-r * r * 6.0) * 0.55 + exp(-r * 1.6) * 0.25);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

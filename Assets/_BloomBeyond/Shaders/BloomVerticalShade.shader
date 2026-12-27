// Bloom Beyond vertical shade / light shaft (URP, unlit, transparent, no fog): a colour whose alpha ramps from 0 at the
// top of the quad (uv.y = 1) to _Color.a, over the first _Ramp of its height, then holds.
//  * As a SHADE (alpha blend): laid over the front face of a 2D stage so the ground fades into shadow instead of
//    reading as a flat painted band.
//  * As a LIGHT SHAFT (additive, soft sides, quad flipped so the bright end is at the top): god rays falling through
//    gaps, cheap enough for integrated GPUs (a handful of quads, no volumetrics).
Shader "BloomBeyond/VerticalShade"
{
    Properties
    {
        _Color ("Color (alpha = strength at the bottom)", Color) = (0.05, 0.04, 0.06, 0.8)
        _Power ("Ramp Power", Range(0.3, 4)) = 1.4
        _Ramp ("Ramp Length (fraction of the quad, from the top)", Range(0.05, 1)) = 1
        _SoftSides ("Soft Sides", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        ZWrite Off
        Cull Off
        Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Power;
                float _Ramp;
                float _SoftSides;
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
                float a = pow(saturate((1 - i.uv.y) / _Ramp), _Power) * _Color.a;
                a *= lerp(1.0, pow(sin(saturate(i.uv.x) * 3.14159), 1.5), _SoftSides);
                return half4(_Color.rgb, a);
            }
            ENDHLSL
        }
    }
}

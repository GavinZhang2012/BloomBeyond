// Bloom Beyond toon shader, TEXTURED (URP): the same cel look as BloomBeyond/Toon (crisp light/shade step,
// sky ambient, icy rim, ink outline), for models that carry their colors in a texture (TRELLIS / AI-made
// characters). Base Color tints the texture. "Glow From Texture" makes the bright parts of the texture that
// match Glow Key (e.g. a cyan visor, glowing core bars) emissive, since TRELLIS bakes no emission map.
Shader "BloomBeyond/ToonTextured"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Texture", 2D) = "white" {}
        _GlowKey ("Glow Key", Color) = (0.3, 1, 1, 1)
        _GlowFromTexture ("Glow From Texture", Range(0, 4)) = 0
        _ShadeColor ("Shade Tint", Color) = (0.42, 0.5, 0.66, 1)
        _ShadeStep ("Shade Step", Range(-1, 1)) = 0.05
        _ShadeSoft ("Shade Softness", Range(0.001, 0.5)) = 0.05
        _Ambient ("Sky Ambient", Range(0, 2)) = 0.55
        _HighlightColor ("Highlight Color", Color) = (1, 1, 1, 1)
        _HighlightSize ("Highlight Size", Range(0, 0.3)) = 0.0
        _RimColor ("Rim Color", Color) = (0.49, 0.91, 1, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.2
        _RimStrength ("Rim Strength", Range(0, 4)) = 0.7
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _OutlineColor ("Outline Color", Color) = (0.03, 0.05, 0.08, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.05)) = 0.005
        _LightTint ("Scene Light Tint", Range(0, 1)) = 0.35
        _PointInfluence ("Point Light Strength", Range(0, 1)) = 0.45
        _KeyMin ("Key Brightness Min", Range(0, 2)) = 0.85
        _KeyMax ("Key Brightness Max", Range(0, 3)) = 1.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half4 _GlowKey;
            half _GlowFromTexture;
            half4 _ShadeColor;
            half4 _HighlightColor;
            half4 _RimColor;
            half4 _EmissionColor;
            half4 _OutlineColor;
            half _ShadeStep;
            half _ShadeSoft;
            half _Ambient;
            half _HighlightSize;
            half _RimPower;
            half _RimStrength;
            half _OutlineWidth;
            half _LightTint;
            half _PointInfluence;
            half _KeyMin;
            half _KeyMax;
        CBUFFER_END
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                float2 uv : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            // Characters keep their true colors: scene light only tints them (_LightTint), and its brightness is held in
            // a readable band (_KeyMin.._KeyMax), so a green marsh or a lava glow sets the mood without repainting them.
            half3 Tame(half3 c)
            {
                half lum = max(dot(c, half3(0.299, 0.587, 0.114)), 1e-4);
                half3 tinted = lerp(half3(lum, lum, lum), c, _LightTint);
                return tinted / lum * clamp(lum, _KeyMin, _KeyMax);
            }

            half Step(half ndl)
            {
                return smoothstep(_ShadeStep - _ShadeSoft, _ShadeStep + _ShadeSoft, ndl);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 albedo = tex * _BaseColor.rgb;
                // Bright texels close in hue to Glow Key light up (visors, core bars).
                half texMax = max(tex.r, max(tex.g, tex.b));
                half hue = dot(normalize(tex + 1e-4), normalize(_GlowKey.rgb + 1e-4));
                half3 texGlow = tex * _GlowFromTexture * smoothstep(0.93, 0.985, hue) * smoothstep(0.45, 0.85, texMax);

                // Sun: one crisp step, with the shadow map banded the same way.
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                half lit = Step(dot(n, sun.direction));
                lit = min(lit, smoothstep(0.35, 0.65, sun.shadowAttenuation));
                half3 key = Tame(sun.color);
                half3 col = lerp(albedo * _ShadeColor.rgb, albedo, lit) * key;

                // A small hard highlight (off by default).
                if (_HighlightSize > 0.001)
                {
                    float3 h = normalize(sun.direction + v);
                    half spec = smoothstep(1.0 - _HighlightSize, 1.0 - _HighlightSize + 0.02, dot(n, h)) * lit;
                    col += _HighlightColor.rgb * spec * key;
                }

                // Sky ambient keeps the shade side colorful.
                half3 sky = SampleSH(n);
                half skyLum = max(dot(sky, half3(0.299, 0.587, 0.114)), 1e-4);
                col += albedo * lerp(half3(skyLum, skyLum, skyLum), sky, _LightTint) * min(skyLum, 0.9) / skyLum * _Ambient;

                // Point and spot lights, banded.
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = v;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    half b = Step(dot(n, l.direction));
                    // A warm or cold accent from lava, crystals and torches, not a flood.
                    half3 lc = l.color * min(l.distanceAttenuation, 1.5);
                    half lcl = max(dot(lc, half3(0.299, 0.587, 0.114)), 1e-4);
                    lc = lerp(half3(lcl, lcl, lcl), lc, 0.6) * (min(lcl, 1.2) / lcl);
                    col += albedo * lc * lerp(0.15, 1.0, b) * _PointInfluence;
                LIGHT_LOOP_END
                #endif

                // Rim light: an icy edge, brighter on the lit side.
                half rim = pow(saturate(1.0 - saturate(dot(n, v))), _RimPower) * _RimStrength;
                col += _RimColor.rgb * rim * lerp(0.35, 1.0, lit);

                col += _EmissionColor.rgb + texGlow;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // Ink outline: the back faces, pushed out along the normals. Width stays about the same on screen.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = normalize(TransformObjectToWorldNormal(v.normalOS));
                float dist = distance(posWS, GetCameraPositionWS());
                posWS += nWS * _OutlineWidth * clamp(dist * 0.16, 0.7, 3.0);
                o.positionCS = TransformWorldToHClip(posWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDir));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformObjectToHClip(v.positionOS.xyz);
            }

            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(normalize(i.normalWS), 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

Shader "SampleGame/DroneArmor" {
    Properties {
        [MainTexture] _BaseMap("機体", 2D) = "white" {}
        [MainColor] _BaseColor("識別色", Color) = (1, 0.32, 0.04, 1)
        _Pulse("発光強度", Range(0, 2)) = 0
        _Flash("被弾", Range(0, 1)) = 0
    }

    SubShader {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Pulse;
            half _Flash;
        CBUFFER_END
        ENDHLSL

        Pass {
            Name "Armor"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input) {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 normal = normalize(input.normalWS);
                half3 eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half facing = saturate(dot(normal, sun.direction));
                half rim = pow(1.0h - saturate(dot(normal, eye)), 3.0h);
                half specular = pow(saturate(dot(normal, SafeNormalize(eye + sun.direction))), 24.0h);
                // 共通テクスチャの暖色の塗装部と輪郭を機種ごとの識別色にする
                half mask = smoothstep(0.025h, 0.18h, albedo.r - albedo.b);
                half3 shell = albedo * (half3(0.52h, 0.63h, 0.8h) + facing * sun.color) + specular * 0.4h;
                half3 color = lerp(shell, _BaseColor.rgb * (0.7h + albedo.r * 1.6h), mask);
                color += _BaseColor.rgb * (rim * 0.78h + 0.04h) + _Flash;
                half charge = 0.5h + 0.5h * sin(_Time.y * 5.0h);
                color += _BaseColor.rgb * (rim + mask) * _Pulse * charge;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}

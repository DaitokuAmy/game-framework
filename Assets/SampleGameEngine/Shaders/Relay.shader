Shader "SampleGame/Relay" {
    Properties {
        [HDR] _SignalColor("通信光", Color) = (0.04, 0.85, 1, 1)
        [HDR] _WarningColor("危険時の通信光", Color) = (1, 0.09, 0.012, 1)
        _Integrity("中継機耐久率", Range(0, 1)) = 1
    }

    SubShader {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _SignalColor;
            half4 _WarningColor;
            half _Integrity;
        CBUFFER_END
        ENDHLSL

        Pass {
            Name "Relay"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 surface : TEXCOORD2;
                half3 paint : COLOR;
            };

            Varyings Vert(Attributes input) {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.paint = SRGBToLinear(input.color.rgb);
                output.surface = float2(input.uv.x, input.positionOS.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target {
                // カメラが中継機に接近したときは、射線を隠す手前の外装から透過する。
                float distanceToEye = distance(input.positionWS, _WorldSpaceCameraPos);
                clip(smoothstep(1.4, 3.2, distanceToEye) - InterleavedGradientNoise(input.positionCS.xy, 0));

                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                half facing = saturate(dot(normalWS, sun.direction));
                half edge = 1.0h - saturate(dot(normalWS, viewDirWS));
                half rim = edge * edge * edge;
                half gloss = pow(saturate(dot(normalWS, SafeNormalize(viewDirWS + sun.direction))), 36.0h);
                half3 color = input.paint * (half3(0.29h, 0.36h, 0.5h) + sun.color * facing);
                color += 0.4h * gloss + rim * half3(0.12h, 0.18h, 0.24h);

                half warning = 1.0h - smoothstep(0.25h, 0.55h, _Integrity);
                half3 signal = lerp(_SignalColor.rgb, _WarningColor.rgb, warning);
                half pulse = sin(_Time.y * (3.0h + warning * 6.0h));
                float height = input.surface.y;
                // UV.x は外装、導光帯、送信コア、アンテナ灯の順に 0.25 刻み。
                if (input.surface.x > 0.625) {
                    color = half3(1.8h, 0.47h, 0.04h) * (1.0h + 0.5h * pulse);
                }
                else if (input.surface.x > 0.375) {
                    half band = pow(saturate(1.0h - abs(frac(height * 0.75 - _Time.y * 0.65) - 0.5) * 2.0h), 6.0h);
                    half lines = smoothstep(0.78h, 0.96h, sin(height * 97.0));
                    color = signal * (0.55h + 1.2h * rim + 0.15h * pulse + 0.32h * lines);
                    color += 0.95h * band + 0.4h * rim;
                }
                else if (input.surface.x > 0.125) {
                    color = signal * (1.85h + 0.5h * pulse) + 0.25h;
                }
                else {
                    half3 inward = SafeNormalize(TransformObjectToWorld(float3(0, 1.8, 0)) - input.positionWS);
                    color += signal * saturate(dot(normalWS, inward)) * 0.3h;
                }
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}

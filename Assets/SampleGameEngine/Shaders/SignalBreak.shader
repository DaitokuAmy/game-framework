Shader "SampleGame/SignalBreak" {
    SubShader {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass {
            Name "Defense"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes {
                float3 positionOS : POSITION;
                float2 offset : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 flare : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input) {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                float radius = abs(input.offset.x);
                output.flare = float3(input.offset / max(radius, 0.0001), radius);
                if (radius > 0.0) {
                    float3 center = output.positionWS - float3(input.offset, 0.0);
                    output.positionWS = center + mul((float3x3)UNITY_MATRIX_I_V, float3(input.offset, 0.0));
                }
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell) {
                float3 p = frac(float3(cell.xyx) * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 Frag(Varyings input) : SV_Target {
                if (input.flare.z > 0.0) {
                    half r2 = dot(input.flare.xy, input.flare.xy);
                    half falloff = saturate(1.0h - r2);
                    half3 glow = input.color.rgb * exp2(-6.0h * r2) + exp2(-36.0h * r2);
                    return half4(glow * falloff, 0.0h);
                }
                float3 normal = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
                half light = 0.43h + 0.65h * saturate(dot(normal, half3(-0.42h, 0.78h, -0.46h)));
                half3 color = input.color.rgb * lerp(1.6h, light, input.color.a);
                float3 p = input.positionWS;
                float eyeDistance = distance(p, _WorldSpaceCameraPos);
                if (eyeDistance < 2.85 && input.color.a < 0.01 && input.color.g > 0.76) {
                    clip(saturate((eyeDistance - 1.4) / 1.45) - Hash(floor(input.positionCS.xy)));
                }
                half mist = smoothstep(36.0, 100.0, eyeDistance);
                return half4(lerp(color, half3(0.28h, 0.43h, 0.57h), mist * 0.85h), 1.0h);
            }
            ENDHLSL
        }
    }
}

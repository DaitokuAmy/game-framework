Shader "SampleGame/SignalBreak" {
    SubShader {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass {
            Name "Defense"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input) {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell) {
                float3 p = frac(float3(cell.xyx) * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half3 Deck(float2 p) {
                float2 grid = p / 3.0;
                float2 uv = abs(frac(grid) - 0.5);
                float tileEdge = max(uv.x, uv.y);
                float aa = min(fwidth(tileEdge) + 0.001, 0.1);
                half3 panel = half3(0.12h, 0.17h, 0.215h) * (0.82 + Hash(floor(grid)) * 0.24);
                panel += (Hash(floor(p * 72.0)) - 0.5) * 0.025;
                panel *= 1.0 - 0.55 * smoothstep(0.492 - aa, 0.492 + aa, tileEdge);
                panel += 0.07 * (1.0 - smoothstep(0.0, 0.006 + aa, abs(tileEdge - 0.478)));
                float lane = min(abs(p.x), abs(p.y));
                float edge = abs(lane - 4.35);
                float mark = max(step(edge, 0.045), step(abs(edge - 0.18), 0.045) * step(0.48, frac((p.x + p.y) * 0.6)));
                panel = lerp(panel, half3(0.85h, 0.43h, 0.075h), mark);
                if (min(uv.x, uv.y) > 0.442 && tileEdge < 0.465) {
                    panel = half3(0.025h, 0.044h, 0.062h);
                }
                return panel;
            }

            half4 Frag(Varyings input) : SV_Target {
                float3 normal = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
                half light = 0.43h + 0.65h * saturate(dot(normal, half3(-0.42h, 0.78h, -0.46h)));
                half3 color = input.color.rgb * lerp(1.6h, light, input.color.a);
                float3 p = input.positionWS;
                float eyeDistance = distance(p, _WorldSpaceCameraPos);
                if (eyeDistance < 2.85 && input.color.a < 0.01 && input.color.g > 0.76) {
                    clip(saturate((eyeDistance - 1.4) / 1.45) - Hash(floor(input.positionCS.xy)));
                }
                if (abs(input.color.a - 0.5h) < 0.01h) {
                    color = Deck(p.xz);
                }
                else if (input.color.a > 0.9h && length(p.xz) > 43.0 && abs(normal.y) < 0.3) {
                    float2 grid = float2((p.x + p.z) * 1.15, p.y * 0.87);
                    float2 uv = frac(grid);
                    float lit = Hash(floor(grid));
                    color *= 0.34h + 0.24h * uv.y;
                    if (uv.x > 0.18 && uv.y > 0.24 && uv.y < 0.6) {
                        color = lit > 0.87 ? half3(1.0h, 0.68h, 0.28h) : half3(0.08h, 0.20h, 0.29h) * lit;
                    }
                }
                half mist = smoothstep(36.0, 100.0, eyeDistance);
                return half4(lerp(color, half3(0.28h, 0.43h, 0.57h), mist * 0.85h), 1.0h);
            }
            ENDHLSL
        }
    }
}

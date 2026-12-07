Shader "BrewRush/Lakeside Sky"
{
    Properties
    {
        _UpperSky ("Upper sky", Color) = (0.24, 0.43, 0.65, 1)
        _Horizon ("Horizon", Color) = (0.77, 0.84, 0.89, 1)
        _Cloud ("Cloud", Color) = (1, 0.96, 0.89, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _UpperSky;
            float4 _Horizon;
            float4 _Cloud;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.direction = position.xyz;
                return output;
            }

            float Hash(float2 coordinate)
            {
                return frac(sin(dot(coordinate, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 local = frac(coordinate);
                local = local * local * (3.0 - 2.0 * local);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), local.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), local.x), local.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float rise = saturate(direction.y);
                float3 sky = lerp(_Horizon.rgb, _UpperSky.rgb, sqrt(rise));
                float2 cloudPosition = direction.xz / max(.12, rise + .25);
                cloudPosition *= float2(2.0, 3.1);
                cloudPosition.x += _Time.y * .015;
                float cloud = .66 * Noise(cloudPosition) + .24 * Noise(cloudPosition * 2.25)
                              + .1 * Noise(cloudPosition * 4.3);
                float coverage = smoothstep(.56, .76, cloud) * smoothstep(.006, .10, rise);
                return half4(lerp(sky, _Cloud.rgb, .84 * coverage), 1);
            }
            ENDHLSL
        }
    }
}

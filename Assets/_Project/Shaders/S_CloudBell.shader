Shader "Soulvail/Cloud Bell"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 tint : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION, half4 morning : COLOR)
            {
                // Only banner cloth has weight. Pole, crossbar and stone stay fixed.
                if (morning.a > 0)
                    position.x += morning.a * 0.075 * sin(_Time.y * 1.35 + position.y + position.z);

                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.tint = SRGBToLinear(morning.rgb);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.tint, 1);
            }
            ENDHLSL
        }
    }
}

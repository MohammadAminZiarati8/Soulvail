Shader "Soulvail/Arena alpha"
{
    Properties { _MainTex ("Mask", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION, half4 color : COLOR, float4 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.color = color;
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                // Preserve both the double-sided warning quads and the single-sided skins.
                if (input.uv.w > 0.5 && !IS_FRONT_VFACE(face, true, false))
                    discard;
                half4 tint = input.color;
                if (input.uv.z > 0.5)
                    tint *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv.xy);
                return tint;
            }
            ENDHLSL
        }
    }
}

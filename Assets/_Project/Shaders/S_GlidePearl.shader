Shader "Soulvail/Glide Pearl"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; half edge : TEXCOORD0; };
            Varyings Vert(float4 position : POSITION, float3 normal : NORMAL)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(position.xyz);
                float3 outward = TransformObjectToWorldNormal(normal);
                output.position = TransformWorldToHClip(world + outward * 0.036);
                output.edge = abs(dot(GetWorldSpaceNormalizeViewDir(world), outward));
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return half4(lerp(half3(0.19,0.92,1), half3(1,1,1), smoothstep(0.02,0.32,input.edge)),0.96);
            }
            ENDHLSL
        }
    }
}

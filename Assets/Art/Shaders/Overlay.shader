// Sis örtüsü, inşa hayaleti ve menzil dairesi için saydam, ışıksız yüzey.
Shader "ZombieDefense/Overlay"
{
    Properties { _BaseMap ("Doku", 2D) = "white" {} _BaseColor ("Renk", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor;
            CBUFFER_END
            struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o; }
            half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor; }
            ENDHLSL
        }
    }
}

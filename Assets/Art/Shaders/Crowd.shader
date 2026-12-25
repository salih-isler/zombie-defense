// Toplu çizilen zombi, para ve parçacıklar için. Hareket köşe gölgelendiricide yapılır:
// VAT klipleri gelene kadar yürüyüş salınımı kodla üretilir, iskelet hesabı yoktur.
// Köşe rengi: r = kol/bacak payı (0 gövde), g = sağ-sol (0 veya 1), b = aydınlık.
Shader "ZombieDefense/Crowd"
{
    Properties { _BaseColor ("Renk", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Motion) // x: adım evresi, y: salınım, z: saldırı, w: parlama
            UNITY_INSTANCING_BUFFER_END(Props)

            struct A { float3 pos : POSITION; float3 normal : NORMAL; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; half3 color : COLOR0; half fog : TEXCOORD0; };

            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 m = UNITY_ACCESS_INSTANCED_PROP(Props, _Motion);
                float side = v.color.g * 2 - 1;
                float swing = sin(m.x + side * 1.5708) * m.y * v.color.r;
                v.pos.z += swing * 0.35 + m.z * v.color.r * step(0.8, v.pos.y) * 0.45;   // kollar saldırıda uzanır
                v.pos.y += abs(sin(m.x)) * m.y * 0.06;
                v.pos.x += sin(m.x) * m.y * v.pos.y * 0.05;                               // sallanarak yürüme
                float3 world = TransformObjectToWorld(v.pos);
                half3 n = normalize(TransformObjectToWorldNormal(v.normal));
                Light l = GetMainLight();
                half3 light = l.color * saturate(dot(n, l.direction)) + SampleSH(n);
                half3 c = _BaseColor.rgb * UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb * v.color.b * light;
                V o; o.pos = TransformWorldToHClip(world); o.color = lerp(c, half3(1, 1, 0.9), m.w); o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            half4 frag(V i) : SV_Target { return half4(MixFog(i.color, i.fog), 1); }
            ENDHLSL
        }
    }
}

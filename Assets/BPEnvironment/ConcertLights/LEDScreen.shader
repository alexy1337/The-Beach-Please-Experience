// Ecran LED: video-ul e afisat ca o grila de pixeli (diode rotunde, negru intre ele),
// mai luminos decat un Unlit simplu, ca bloom-ul sa-l faca sa straluceasca.
// De departe grila se estompeaza treptat (fara moire). Foloseste _BaseMap/_BaseColor,
// la fel ca URP/Unlit, ca generatoarele de scena sa poata seta textura in continuare.
Shader "BeachPlease/LEDScreen"
{
    Properties
    {
        _BaseMap ("Video", 2D) = "black" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Brightness ("Brightness", Float) = 1.6
        _Grid ("Pixels (X, Y)", Vector) = (96, 54, 0, 0)
        _DotSize ("Dot Size", Range(0.3, 1)) = 0.8
        _BlackLevel ("Black Between Dots", Range(0, 0.5)) = 0.06
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "LED"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Brightness;
                float4 _Grid;
                half _DotSize;
                half _BlackLevel;
                half _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 g = i.uv * _Grid.xy;
                float2 w = fwidth(g);
                // 0 = grila clara, 1 = celulele sunt mai mici decat un pixel de ecran
                half far = saturate(max(w.x, w.y) * 2.0 - 0.6);

                // de aproape: fiecare dioda are o singura culoare (centrul celulei)
                float2 cellUV = (floor(g) + 0.5) / _Grid.xy;
                float2 uv = lerp(cellUV, i.uv, far);
                half3 video = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb;

                float2 c = frac(g) - 0.5;
                half r = length(c) * 2.0;
                half aa = max(fwidth(r), 1e-3);
                half dotMask = 1.0 - smoothstep(_DotSize - aa, _DotSize + aa, r);
                // acoperirea medie a unei diode, ca luminozitatea sa nu se schimbe cu distanta
                half avg = saturate(3.14159 * _DotSize * _DotSize / 4.0);
                half mask = lerp(lerp(_BlackLevel, 1.0, dotMask), 1.0, far);
                half gain = lerp(1.0 / lerp(_BlackLevel, 1.0, avg), 1.0, far);

                return half4(video * _BaseColor.rgb * _Brightness * mask * gain, 1);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}

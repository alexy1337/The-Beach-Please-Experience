// Fascicul de lumina "prin ceata": con semi-transparent, aditiv, cu margini moi.
// Ieftin pentru Quest: fara lumini reale, fara umbre, un singur pass.
Shader "BeachPlease/ConcertBeam"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Float) = 1
        _EdgePower ("Edge Softness", Float) = 2
        _LengthFade ("Length Fade", Float) = 1.5
        _Haze ("Haze Amount", Range(0, 1)) = 0.35
        _Cut ("Visible Length (0-1)", Range(0, 1)) = 1
        _NearFade ("Fade Near Camera (m)", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Beam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgePower;
                half _LengthFade;
                half _Haze;
                half _Cut;
                half _NearFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                // marginile conului (vazute din lateral) se sting, centrul e luminos
                half facing = abs(dot(normalize(i.normalWS), viewDir));
                half edge = pow(facing, _EdgePower);
                // se stinge spre capat; _Cut = cat din lungime e vizibila (cand loveste pamantul)
                half len = pow(saturate(1.0 - i.uv.y * _Cut), _LengthFade);
                // ceata care se misca incet prin fascicul
                float t = _Time.y;
                float3 w = i.positionWS * 0.35;
                half n = sin(w.x * 1.7 + t * 0.6) * sin(w.y * 2.3 - t * 0.4) * sin(w.z * 1.3 + t * 0.5);
                half haze = 1.0 - _Haze + _Haze * (0.5 + 0.5 * n);
                // langa camera fasciculul se stinge, ca sa nu orbeasca in VR
                half nearFade = saturate((distance(GetCameraPositionWS(), i.positionWS) - 0.5) / max(_NearFade, 0.01));
                half3 col = _Color.rgb * (_Intensity * edge * len * haze * nearFade);
                col = MixFogColor(col, half3(0, 0, 0), i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

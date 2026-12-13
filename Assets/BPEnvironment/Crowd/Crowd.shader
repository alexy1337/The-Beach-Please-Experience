// Publicul: oameni low-poly instantiati, animati in vertex shader.
// Mesh-ul are in uv0 = (slot de culoare, parte a corpului), in uv1 = pivotul partii.
// Parti: 0 trunchi, 1 cap, 2 brat stang, 3 brat drept (si telefonul), 4 picior stang, 5 picior drept.
// Sloturi: 0 piele, 1 tricou, 2 pantaloni, 3 gambe, 4 pantofi, 5 par, 6 ecran telefon, 7 blitz.
// Per om (instanced): _Shirt (rgb, faza), _Pants (rgb, energie), _Style (piele, par, maini sus, telefon),
// _Extra (pantaloni scurti, merge, frecventa pasilor, -).
// Per grup (MaterialPropertyBlock): _Music (beat, bas, volum, faza ritmului), _StagePos, _StageColor.
// Global: _CrowdPlayer (pozitia jucatorului, raza): oamenii se dau la o parte.
Shader "BeachPlease/Crowd"
{
    Properties
    {
        _Ambient ("Ambient", Color) = (0.05, 0.055, 0.08, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Crowd"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 _Ambient;
            float4 _Music;      // x cat de clar e beat-ul (0..1, lin), y bas (lin), z volum (lin), w faza ritmului (radiani)
            float _Flash;       // pulsul brusc pe beat: doar pentru lumina, nu pentru miscare
            float4 _StagePos;   // de unde vine lumina scenei
            half4 _StageColor;
            float4 _CrowdPlayer; // xyz jucatorul, w raza in care se dau la o parte

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Shirt)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Pants)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Style)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Extra)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0;
                float3 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 albedo : TEXCOORD2;
                half3 emission : TEXCOORD3;
                half fog : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Rotatie in jurul lui X (pozitiv = Y spre Z), ca Quaternion.AngleAxis(a, Vector3.right)
            float3 RotX(float3 v, float a) { float s = sin(a), c = cos(a); return float3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); }
            float3 RotZ(float3 v, float a) { float s = sin(a), c = cos(a); return float3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }

            float Hash(float n) { return frac(sin(n * 91.345) * 47453.5453); }

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float4 shirt = UNITY_ACCESS_INSTANCED_PROP(Props, _Shirt);
                float4 pants = UNITY_ACCESS_INSTANCED_PROP(Props, _Pants);
                float4 style = UNITY_ACCESS_INSTANCED_PROP(Props, _Style);
                float4 extra = UNITY_ACCESS_INSTANCED_PROP(Props, _Extra);

                float phase = shirt.w;          // 0..1, diferit la fiecare om
                float energy = pants.w;         // 0..1, cat de tare danseaza
                float armsUp = style.z;         // ridica mainile la bas
                float phone = style.w;          // tine telefonul sus
                float walking = extra.y;

                int slot = (int)round(v.uv0.x);
                int part = (int)round(v.uv0.y);
                float3 pivot = v.uv1;
                float3 p = v.positionOS.xyz;
                float3 n = v.normalOS;

                float beat = _Music.x, bass = _Music.y, level = _Music.z;
                float groove = _Music.w + phase * 0.8;  // fiecare om putin defazat
                float jump = abs(sin(groove));          // 1 pe beat, 0 cand atinge pamantul
                float dance = saturate(level * 3.0) * (1.0 - walking);
                float tw = _Time.y * extra.z * 6.2831853 + phase * 6.2831853; // pasii

                // ---- membre ----
                float ang = 0, spread = 0;
                if (part == 2 || part == 3)
                {
                    float side = part == 2 ? -1.0 : 1.0; // RotZ pozitiv duce bratul spre +x: stanga se deschide cu minus
                    float swing = sin(groove + (part == 2 ? 0 : 1.2)) * 0.25 * dance * energy;
                    ang = -(0.12 + swing + 0.15 * beat * jump * energy * dance);
                    spread = 0.10 * side;
                    // mainile sus la bas puternic: urca lateral, in "V" (nu prin fata, ca un zombi)
                    float up = armsUp * smoothstep(0.4, 0.65, bass) * dance;
                    ang = lerp(ang, -0.35 + 0.1 * sin(groove * 2.0), up);
                    spread = lerp(spread, (2.55 + 0.12 * sin(groove * 2.0 + phase * 6.0)) * side, up);
                    // mersul: bratele in opozitie cu picioarele
                    ang = lerp(ang, sin(tw + (part == 2 ? 3.1416 : 0)) * 0.35, walking);
                    // telefonul in mana dreapta, sus, spre scena
                    if (part == 3 && phone > 0.5) { ang = -2.18 + 0.05 * sin(_Time.y * 1.3 + phase * 20); spread = 0; }
                }
                else if (part == 4 || part == 5)
                {
                    ang = sin(tw + (part == 4 ? 0 : 3.1416)) * 0.45 * walking;
                    // dans: genunchi usor pe ritm (picior inainte/inapoi)
                    ang += sin(groove + (part == 4 ? 0 : 3.1416)) * 0.08 * dance * energy;
                }
                if (ang != 0 || spread != 0)
                {
                    p = RotZ(RotX(p - pivot, ang), spread) + pivot;
                    n = RotZ(RotX(n, ang), spread);
                }
                // telefonul exista doar la cine il tine
                if (slot >= 6 && phone < 0.5) p = pivot;

                // ---- cap: da din cap pe beat ----
                if (part == 1)
                {
                    float nod = (0.10 + 0.2 * beat) * energy * dance * sin(groove * 2.0);
                    p = RotX(p - pivot, nod) + pivot;
                    n = RotX(n, nod);
                }
                // ---- trunchiul se leagana (tot ce e peste solduri) ----
                if (part <= 3)
                {
                    float3 hip = float3(0, 0.92, 0);
                    float sway = sin(groove) * 0.07 * dance * energy + sin(tw * 2.0) * 0.02 * walking;
                    p = RotZ(p - hip, sway) + hip;
                    n = RotZ(n, sway);
                }
                // ---- sar pe beat / se misca in sus si in jos ----
                float bob = jump * (0.04 + 0.09 * beat) * energy * dance + abs(sin(tw)) * 0.03 * walking;
                p.y += bob;

                float3 posWS = TransformObjectToWorld(p);
                // ---- se dau la o parte din calea jucatorului ----
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float2 d = origin.xz - _CrowdPlayer.xz;
                float dist = length(d);
                float r = _CrowdPlayer.w;
                if (dist < r && r > 0)
                {
                    float2 dir = dist > 0.001 ? d / dist : float2(1, 0);
                    float push = (r - dist) * 0.85;
                    posWS.xz += dir * push;
                }

                o.positionWS = posWS;
                o.normalWS = TransformObjectToWorldNormal(n);
                o.positionCS = TransformWorldToHClip(posWS);
                o.fog = ComputeFogFactor(o.positionCS.z);

                // ---- culori ----
                float3 skinLight = float3(0.86, 0.66, 0.53), skinDark = float3(0.33, 0.2, 0.13);
                float3 skin = lerp(skinLight, skinDark, style.x);
                float h = style.y;
                float3 hair = h < 0.45 ? float3(0.05, 0.035, 0.03) : (h < 0.8 ? float3(0.22, 0.12, 0.06) : float3(0.75, 0.6, 0.35));
                float3 col = skin;
                half3 emi = 0;
                if (slot == 1) col = shirt.rgb;
                else if (slot == 2) col = pants.rgb;
                else if (slot == 3) col = extra.x > 0.5 ? skin : pants.rgb;
                else if (slot == 4) col = Hash(phase * 13.0) > 0.6 ? float3(0.85, 0.85, 0.85) : float3(0.06, 0.06, 0.07);
                else if (slot == 5) col = hair;
                else if (slot == 6) { col = 0.05; emi = half3(0.55, 0.7, 1.0) * 1.2; }
                else if (slot == 7) { col = 1; emi = half3(1, 1, 1) * (5.0 + 3.0 * step(0.97, frac(_Time.y * 0.4 + phase * 7.0))); }
                o.albedo = col;
                o.emission = emi;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float3 toStage = _StagePos.xyz - i.positionWS;
                float distStage = length(toStage);
                float3 L = toStage / max(distStage, 0.001);

                // lumina scenei: cu cat e mai tare muzica si mai aproape, cu atat mai puternica
                half fall = saturate(28.0 / max(distStage, 1.0));
                half3 stage = _StageColor.rgb * (0.12 + 0.4 * _Music.z + 0.3 * _Flash) * fall;
                half ndl = saturate(dot(N, L) * 0.9 + 0.1);
                half3 ambient = max(SampleSH(N), _Ambient.rgb);
                half3 col = i.albedo * (ambient + stage * ndl);
                // contur luminat cand scena e in spatele lor (vazuti din spate = siluete cu margini colorate)
                half rim = pow(1.0 - saturate(dot(N, V)), 4.0) * saturate(dot(-V, L) + 0.2);
                col += stage * rim * 0.35;
                col += i.emission;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

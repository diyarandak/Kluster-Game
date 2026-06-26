// Neon Ring Shader for URP (Unity 6 / 6000.x Uyumlu)
Shader "URP/Unlit/NeonRing_URP"
{
    Properties
    {
        [HDR] _ColorRing ("Halka Rengi", Color) = (0, 1, 1, 1) // Neon Cyan
        _Thickness ("Halka Kalınlığı", Float) = 0.02
        _Emission ("Işıma Gücü (Bloom)", Float) = 2.0 // Bloom efekti için yüksek emisyon
    }
    SubShader
    {
        // Transparan ayarları (URP Transparan Kuyruğu)
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        LOD 100
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "UnlitPass"
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorRing;
                float _Thickness;
                float _Emission;
            CBUFFER_END

            Varyings vert (Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.uv = input.uv;
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                // Merkezi UV kurulumu
                float2 center = float2(0.5, 0.5);
                float2 aspectUV = (input.uv - center); // Aspect C#'dan UV olarak geliyor
                float dist = length(aspectUV);

                // Eliptik halkayı çiz (0.4 yerine 0.45 yapalım ki kenarlara daha yakın olsun)
                float halkaMaske = smoothstep(0.48 - _Thickness, 0.48, dist) * smoothstep(0.48 + _Thickness, 0.48, dist);
                
                // Emisyonu uygula (HDR/Bloom için)
                float3 colOut = _ColorRing.rgb * _Emission * halkaMaske;
                float alphaOut = halkaMaske;

                return float4(colOut, alphaOut);
            }
            ENDHLSL
        }
    }
}

// Cosmic Vortex Shader for URP (Unity 6 / 6000.x Uyumlu)
Shader "URP/Unlit/CosmicVortex_URP"
{
    Properties
    {
        _MainTex ("Girdap Dokusu (Noise/Galaxy)", 2D) = "black" {} // Karmaşık gürültü/galaksi dokusu
        [HDR] _ColorVortex ("Girdap Rengi (Outer)", Color) = (0.0, 0.0, 0.0, 1) // Tam Siyah (Gri Çerçeve Yok)
        [HDR] _ColorCore ("Merkez Rengi (Inner)", Color) = (0, 0, 0, 1) // Tam siyah
        _RotSpeed ("Dönüş Hızı", Float) = 1.0
        _Distortion ("Bozulma Gücü", Float) = 0.1
    }
    SubShader
    {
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
                float4 positionOS : POSITION; // Obje Uzayı Pozisyonu
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 positionCS : SV_POSITION; // Kırpma Uzayı Pozisyonu
            };

            // URP SRP Batcher Uyumluluğu için Malzeme Değişkenleri CBUFFER içinde olmalı
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _ColorVortex;
                float4 _ColorCore;
                float _RotSpeed;
                float _Distortion;
            CBUFFER_END

            // Doku Tanımlaması (URP makroları ile)
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Varyings vert (Attributes input)
            {
                Varyings output;
                // URP Transform Fonksiyonları
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                // Merkezi UV kurulumu
                float2 center = float2(0.5, 0.5);
                float2 aspectUV = (input.uv - center); // Aspect C#'dan UV olarak geliyor
                float dist = length(aspectUV);

                // Dönüş hesaplaması (Büyütüldü)
                float angle = _Time.y * _RotSpeed * (1.0 - smoothstep(0.0, 0.7, dist));
                float2 sc;
                sincos(angle, sc.x, sc.y);
                // Rotasyon Matrisi
                float2 rotUV = mul(aspectUV, float2x2(sc.y, -sc.x, sc.x, sc.y)) + center;

                float noiseLayer1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, rotUV * 1.5 + float2(_Time.x * 0.1, 0.0)).r;
                float noiseLayer2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, rotUV * 2.5 + float2(0.0, _Time.x * 0.15)).g;
                
                // Gürültüleri toplayıp ikiye bölmek yerine çarparak kontrastı inanılmaz artırdık. 
                // Bu sayede her yer gri olmak yerine, büyük bölüm karanlık, sadece belli kalın hatlar belirgin olacak.
                float combinedNoise = noiseLayer1 * noiseLayer2 * 1.5;

                // Renk Harmanlama: Merkezden dışa doğru (Tam Siyah)
                float3 colVortex = lerp(_ColorCore.rgb, _ColorVortex.rgb, smoothstep(0.15, 0.45, dist));
                
                // Merkez maskesini ve gürültüyü uygula (Kenara kadar güçlü kalsın, sadece tam sınırda yavaşça kısılsın)
                float3 colOut = colVortex;
                colOut += combinedNoise * _Distortion * (1.0 - smoothstep(0.4, 0.5, dist));

                // Elipsin dışını tamamen saydam yap (Quad'ın köşeleri gizlensin)
                float alpha = smoothstep(0.5, 0.48, dist);

                return float4(colOut, alpha);
            }
            ENDHLSL
        }
    }
}

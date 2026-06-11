Shader "Custom/MobileAsteroid_Final_Hybrid"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color Tint", Color) = (1, 1, 1, 1)
        
        [Header(Base Albedo Atlas)]
        [MainTexture] _BaseMap("Atlas 4x4 (RGB)", 2D) = "white" {}
        
        [Header(Detail Mask (Triplanar))]
        [NoScaleOffset] _DetailMap("Normal(RG) OreMask(B)", 2D) = "black" {}
        _TriplanarBlend("Triplanar Sharpness", Range(1, 50)) = 15
        _DetailScale("Ore/Detail Scale", Float) = 0.5
        
        [Header(Ore Settings)]
        [HDR] _OreColor("Ore Emission Color", Color) = (0, 1, 1, 1)
        _PulseSpeed("Ore Pulse Speed", Float) = 2.0
        _EmissionStrength("Emission Strength", Float) = 3.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0; // Обычные UV для атласа
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0; 
                float3 normalWS    : TEXCOORD1; 
                float2 uv          : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);           SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap);         SAMPLER(sampler_DetailMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _TriplanarBlend;
                float _DetailScale;
                float _PulseSpeed;
                float _EmissionStrength;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _BaseMap_ST)
                UNITY_DEFINE_INSTANCED_PROP(float4, _OreColor) 
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            // Функция для выборки трипланарных деталей (рельеф + руда)
            half3 SampleDetail(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv).rgb;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float4 atlasST = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseMap_ST);
                float4 oreColor = UNITY_ACCESS_INSTANCED_PROP(Props, _OreColor);

                // --- 1. БАЗОВЫЙ ЦВЕТ ИЗ АТЛАСА (ОБЫЧНЫЕ UV) ---
                float2 finalBaseUV = IN.uv * atlasST.xy + atlasST.zw;
                half3 baseAlbedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, finalBaseUV).rgb;

                // --- 2. ТРИПЛАНАРНЫЙ РЕЛЬЕФ И МАСКА РУДЫ ---
                float3 blendWeights = abs(IN.normalWS);
                blendWeights = pow(blendWeights, _TriplanarBlend);
                blendWeights /= (blendWeights.x + blendWeights.y + blendWeights.z);

                float2 uvX = IN.positionWS.zy * _DetailScale;
                float2 uvY = IN.positionWS.xz * _DetailScale;
                float2 uvZ = IN.positionWS.xy * _DetailScale;

                half3 detX = SampleDetail(uvX);
                half3 detY = SampleDetail(uvY);
                half3 detZ = SampleDetail(uvZ);

                half3 detailMask = detX * blendWeights.x + detY * blendWeights.y + detZ * blendWeights.z;

                // Извлекаем нормаль из RG каналов (DetailMask)
                half3 tangentNormal;
                tangentNormal.xy = detailMask.rg * 2.0 - 1.0;
                tangentNormal.z = sqrt(1.0 - saturate(dot(tangentNormal.xy, tangentNormal.xy)));

                // --- 3. РУДА И СВЕЧЕНИЕ (B канал) ---
                float oreMask = detailMask.b;
                float pulse = (sin(_Time.y * _PulseSpeed) * 0.4) + 0.6;
                float3 emission = oreColor.rgb * oreMask * pulse * _EmissionStrength;

                // --- 4. ОСВЕЩЕНИЕ ---
                Light mainLight = GetMainLight();
                // Смешиваем мировую нормаль и рельеф из маски
                float3 worldNormal = normalize(IN.normalWS + tangentNormal * 0.2); 
                float NdotL = saturate(dot(worldNormal, mainLight.direction));
                
                half3 diffuse = baseAlbedo * _BaseColor.rgb * (mainLight.color * NdotL + 0.1); // +0.1 для легкого эмбиента

                return half4(diffuse + emission, 1.0);
            }
            ENDHLSL
        }
    }
}
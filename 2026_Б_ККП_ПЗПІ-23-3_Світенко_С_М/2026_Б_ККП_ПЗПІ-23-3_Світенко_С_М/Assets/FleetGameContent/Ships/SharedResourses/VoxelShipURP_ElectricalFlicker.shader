Shader "Custom/VoxelShipURP_ElectricalFlicker"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        
        [Header(Electrical Emission)]
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0.8, 1, 1)
        _FlickerSpeed ("Flicker Speed", Range(0.1, 50.0)) = 15.0
        _FlickerIntensity ("Flicker Intensity", Range(0.0, 10.0)) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        // === БЛОК: ЗАПИСЬ ТРАФАРЕТА (STENCIL) ===
        Stencil
        {
            Ref 1           
            Comp Always     
            Pass Replace    
        }
        // ========================================

        // =================================================================
        // 1. ПАСС ОСВЕЩЕНИЯ (FORWARD LIT)
        // =================================================================
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0; 
                float4 color        : COLOR; 
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION; 
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float2 uv           : TEXCOORD2; 
                float4 color        : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _FlickerSpeed;
                half _FlickerIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                
                OUT.uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                OUT.color = IN.color; 
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);

                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half3 albedo = texColor.rgb * _BaseColor.rgb * IN.color.rgb;

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.positionCS = IN.positionHCS;
                inputData.normalizedScreenSpaceUV = IN.positionHCS.xy / _ScreenParams.xy;

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN) && !defined(_SURFACE_TYPE_TRANSPARENT)
                    float4 shadowCoord = ComputeScreenPos(IN.positionHCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                // --- 1. ОСВЕЩЕНИЕ ---
                Light mainLight = GetMainLight(shadowCoord);
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 totalDiffuse = mainLight.color * (NdotL * mainLight.shadowAttenuation) * albedo;

                #if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                    half addNdotL = saturate(dot(normalWS, addLight.direction));
                    half attenuation = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    totalDiffuse += addLight.color * attenuation * addNdotL * albedo;
                LIGHT_LOOP_END
                #endif

                half3 ambient = SampleSH(normalWS) * albedo;

                // --- 2. ЭЛЕКТРИЧЕСКОЕ МЕРЦАНИЕ (ЭМИССИЯ) ---
                // Создаем хаотичный шум на основе времени
                float time = _Time.y * _FlickerSpeed;
                
                // Комбинируем пару синусоид для рваного ритма
                half wave = sin(time) + sin(time * 2.3) + sin(time * 3.8);
                
                // Делаем микро-прерывания (чтобы свет "коротил")
                half noise = frac(sin(time * 12.9898) * 43758.5453); 
                
                // step(0.15, noise) означает, что 85% времени свет работает, а в 15% случаев - гаснет
                half flicker = saturate(wave * 0.5 + 0.5) * step(0.15, noise);
                
                // Умножаем на цвет и интенсивность
                half3 emission = _EmissionColor.rgb * flicker * _FlickerIntensity;

                // Финальный сбор: Диффуз + Эмбиент + Свечение
                half3 finalColor = totalDiffuse + ambient + emission;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // =================================================================
        // 2. ПАСС ОТБРАСЫВАНИЯ ТЕНЕЙ (SHADOW CASTER)
        // =================================================================
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0 

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_SHADOW_CUBE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);

                #if defined(_CASTING_PUNCTUAL_SHADOW_CUBE)
                    float3 lightDirectionWS = normalize(positionWS - _LightPosition);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif

                OUT.positionCS = positionCS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
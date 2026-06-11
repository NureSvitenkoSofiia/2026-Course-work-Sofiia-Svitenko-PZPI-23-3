Shader "Custom/VoxelShipURP"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        // === БЛОК: ЗАПИСЬ ТРАФАРЕТА (STENCIL) ===
        // Материал корабля оставляет невидимую маску со значением 1.
        // Эффекты/спрайты с нужным Stencil Comp будут игнорировать эти пиксели (или рисоваться под ними).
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
            
            // Прагмы для теней главного света
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            
            // Прагмы для дополнительных источников света и Forward+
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
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                
                OUT.uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                OUT.color = IN.color; // Прокидываем вершинный цвет вокселей
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);

                // Базовый цвет пикселя: Текстура * Base Color * Вершинный цвет меша
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half3 albedo = texColor.rgb * _BaseColor.rgb * IN.color.rgb;

                // --- КОСТЫЛЬ ДЛЯ UNITY 6 FORWARD+ ---
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.positionCS = IN.positionHCS;
                inputData.normalizedScreenSpaceUV = IN.positionHCS.xy / _ScreenParams.xy;

                // --- ПОЛУЧАЕМ КООРДИНАТЫ ДЛЯ ТЕНЕЙ ---
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN) && !defined(_SURFACE_TYPE_TRANSPARENT)
                    float4 shadowCoord = ComputeScreenPos(IN.positionHCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                // --- 1. ГЛАВНЫЙ СВЕТ И ЕГО ТЕНИ ---
                Light mainLight = GetMainLight(shadowCoord);
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                
                half3 totalDiffuse = mainLight.color * (NdotL * mainLight.shadowAttenuation) * albedo;

                // --- 2. ДОПОЛНИТЕЛЬНЫЙ СВЕТ (Спотлайты/Поинтлайты) ---
                #if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS)
                
                uint pixelLightCount = GetAdditionalLightsCount();
                
                LIGHT_LOOP_BEGIN(pixelLightCount)
                
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                    
                    half addNdotL = saturate(dot(normalWS, addLight.direction));
                    half attenuation = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    
                    totalDiffuse += addLight.color * attenuation * addNdotL * albedo;
                    
                LIGHT_LOOP_END
                
                #endif

                // --- 3. ЭМБИЕНТ ---
                half3 ambient = SampleSH(normalWS) * albedo;

                // Финальный сбор
                half3 finalColor = totalDiffuse + ambient;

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
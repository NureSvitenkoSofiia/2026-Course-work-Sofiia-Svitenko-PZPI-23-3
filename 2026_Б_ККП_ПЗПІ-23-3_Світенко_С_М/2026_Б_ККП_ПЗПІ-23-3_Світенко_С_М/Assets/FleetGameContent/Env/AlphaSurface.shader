Shader "Custom/AlphaSurfaceCutout"
{
    Properties
    {
        _MainTex ("Main Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5 
        
        [Header(Rim Lighting)]
        _RimColor ("Rim Color", Color) = (0.5, 0.7, 1, 1)
        _RimPower ("Rim Power", Range(0.1, 8.0)) = 3.0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        LOD 100

        // =================================================================
        // 1. ПАСС ОСВЕЩЕНИЯ (FORWARD LIT)
        // =================================================================
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            // Прагмы для теней
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            
            // Прагмы для Forward+ и спотлайтов (Unity 6)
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
                half4 _RimColor;
                half _RimPower;
                half _Cutoff;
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
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                // --- ОТСЕЧЕНИЕ (АЛЬФА ТЕСТ) ---
                half finalAlpha = texColor.a * _BaseColor.a * IN.color.a;
                clip(finalAlpha - _Cutoff);

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                half3 albedo = texColor.rgb * _BaseColor.rgb * IN.color.rgb;

                half baseRim = 1.0 - saturate(dot(viewDirWS, normalWS));
                baseRim = pow(baseRim, _RimPower);

                // Костыль для Forward+
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.positionCS = IN.positionHCS;
                inputData.normalizedScreenSpaceUV = IN.positionHCS.xy / _ScreenParams.xy;

                // Получение координат теней
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN) && !defined(_SURFACE_TYPE_TRANSPARENT)
                    float4 shadowCoord = ComputeScreenPos(IN.positionHCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                // --- 1. ГЛАВНЫЙ СВЕТ ---
                Light mainLight = GetMainLight(shadowCoord);
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                
                half3 totalDiffuse = mainLight.color * (NdotL * mainLight.shadowAttenuation) * albedo;
                
                half mainRimDir = saturate(dot(normalWS, mainLight.direction) + 0.5);
                half3 totalRim = baseRim * mainRimDir * mainLight.color * mainLight.shadowAttenuation * _RimColor.rgb * _RimColor.a;

                // --- 2. ДОПОЛНИТЕЛЬНЫЙ СВЕТ (Спотлайты) ---
                #if defined(_ADDITIONAL_LIGHTS) || defined(_FORWARD_PLUS)
                
                uint pixelLightCount = GetAdditionalLightsCount();
                
                LIGHT_LOOP_BEGIN(pixelLightCount)
                
                    Light addLight = GetAdditionalLight(lightIndex, IN.positionWS);
                    
                    half addNdotL = saturate(dot(normalWS, addLight.direction));
                    half attenuation = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    
                    totalDiffuse += addLight.color * attenuation * addNdotL * albedo;
                    
                    half addRimDir = saturate(dot(normalWS, addLight.direction) + 0.5);
                    totalRim += baseRim * addRimDir * addLight.color * attenuation * _RimColor.rgb * _RimColor.a;
                    
                LIGHT_LOOP_END
                
                #endif

                // --- 3. ЭМБИЕНТ ---
                half3 ambient = SampleSH(normalWS) * albedo;

                half3 finalColor = totalDiffuse + ambient + totalRim;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // =================================================================
        // 2. ПАСС ОТБРАСЫВАНИЯ ТЕНЕЙ (SHADOW CASTER ДЛЯ CUTOUT)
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

            // ВАЖНО: В пасс теней тоже нужно передать UV и Цвет, чтобы прочитать текстуру
            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _BaseColor;
                half _Cutoff;
            CBUFFER_END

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
                
                // Прокидываем UV для чтения альфы в тенях
                OUT.uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                OUT.color = IN.color;
                
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Читаем текстуру ВНУТРИ пасса теней
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half finalAlpha = texColor.a * _BaseColor.a * IN.color.a;
                
                // Отсекаем пиксели от записи в Z-буфер тени. 
                // Без этой строчки тень от решетки была бы сплошным квадратом!
                clip(finalAlpha - _Cutoff);
                
                return 0;
            }
            ENDHLSL
        }
    }
}
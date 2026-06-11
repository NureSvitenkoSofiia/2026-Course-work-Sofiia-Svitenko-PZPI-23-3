Shader "Custom/CoinShineURP"
{
    Properties
    {
        [MainTexture] _BaseMap("Sprite Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)

        [Header(Shine Settings)]
        [HDR] _ShineColor("Shine Color", Color) = (1, 1, 1, 1)
        _ShineSpeed("Shine Speed", Float) = 1.0
        _ShineWidth("Shine Width", Range(0.01, 0.5)) = 0.1

        [Header(Shimmer Settings)]
        _ShimmerSpeed("Shimmer Speed", Float) = 2.0
        _ShimmerStrength("Shimmer Strength", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Unlit"
            
            // Настройки для правильной работы с прозрачностью (альфа-канал)
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off // Отключаем отсечение граней, чтобы было видно с обеих сторон (полезно для 2D)

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Подключаем библиотеку URP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR; // Поддержка цвета от компонента SpriteRenderer
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _ShineColor;
                float _ShineSpeed;
                float _ShineWidth;
                float _ShimmerSpeed;
                float _ShimmerStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1. Читаем базовую текстуру монеты
                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                // 2. Учитываем цвет материала и цвет от SpriteRenderer (если используется)
                half4 finalColor = texColor * _BaseColor * input.color;

                // Оптимизация: если пиксель полностью прозрачный - не считаем блики
                if (finalColor.a < 0.01)
                    return finalColor;

                // === ЭФФЕКТ 1: БЛИК (SHINE) ===
                // Складываем X и Y UV координат, чтобы пустить блик строго по диагонали (от угла к углу)
                float uvDiagonal = (input.uv.x + input.uv.y) * 0.5;
                
                // Используем _Time.y для анимации. Смещаем позицию блика от -0.5 до 1.5, 
                // чтобы он плавно выходил за пределы текстуры и была пауза между пробежками
                float timeMod = frac(_Time.y * _ShineSpeed);
                float shinePos = lerp(-0.5, 1.5, timeMod);
                
                // Вычисляем дистанцию от пикселя до центра блика и смягчаем края через smoothstep
                float dist = abs(uvDiagonal - shinePos);
                float shineIntensity = smoothstep(_ShineWidth, 0.0, dist);

                // === ЭФФЕКТ 2: МЕРЦАНИЕ (SHIMMER) ===
                // Синусоидальная пульсация яркости от 0 до _ShimmerStrength
                float shimmer = (sin(_Time.y * _ShimmerSpeed) * 0.5 + 0.5) * _ShimmerStrength;

                // === СБОРКА ===
                // Добавляем полосу блика. Важно: умножаем на finalColor.a, 
                // чтобы блик не вылезал за границы монеты на прозрачный фон.
                finalColor.rgb += _ShineColor.rgb * shineIntensity * finalColor.a;
                
                // Добавляем пульсацию мерцания
                finalColor.rgb += finalColor.rgb * shimmer;

                return finalColor;
            }
            ENDHLSL
        }
    }
}
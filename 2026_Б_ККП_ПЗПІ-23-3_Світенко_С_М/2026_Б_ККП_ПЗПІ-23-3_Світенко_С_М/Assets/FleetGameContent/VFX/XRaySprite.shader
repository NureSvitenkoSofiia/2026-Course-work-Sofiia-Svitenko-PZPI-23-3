Shader "Custom/MarkerMaskedOverlay"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent+100" // Рисуем ПОСЛЕ всегоTransparent мира и корабля
            "IgnoreProjector"="True" 
            "RenderType"="Transparent" 
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        
        // === МАГИЯ 1: Игнорируем глубину ===
        // Это заставляет маркер просвечивать сквозь любые меши в мире
        ZTest Always 
        
        Blend SrcAlpha OneMinusSrcAlpha 

        // === МАГИЯ 2: Проверка трафарета ===
        Stencil
        {
            Ref 1 // Сравниваем со значением 1 (которое пишет корабль)
            Comp NotEqual // Рисуем только там, где значение в буфере НЕ РАВНО 1
            Pass Keep // Не меняем буфер после проверки
        }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _Color;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                
                // IN.color берет цвет прямо из компонента SpriteRenderer (поле Color)
                OUT.color = IN.color * _Color; 
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                return texColor * IN.color;
            }
            ENDHLSL
        }
    }
}
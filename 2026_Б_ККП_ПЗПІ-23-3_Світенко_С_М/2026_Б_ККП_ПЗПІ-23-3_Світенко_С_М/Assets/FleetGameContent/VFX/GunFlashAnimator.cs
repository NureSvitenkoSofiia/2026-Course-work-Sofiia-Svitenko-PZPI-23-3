using UnityEngine;

namespace FleetGameContent.VFX
{
    public class GunFlashAnimator : MonoBehaviour
    {
        [SerializeField] private Light flashLight;
        [SerializeField] private float fadeSpeed = 30f; 

        private float _defaultIntensity;

        private void Awake()
        {
            if (flashLight != null)
            {
                // Запоминаем исходную яркость, которую ты настроил в инспекторе
                _defaultIntensity = flashLight.intensity;
                
                // Изначально выключаем свет, чтобы он не светил до выстрела
                flashLight.enabled = false;
                flashLight.intensity = 0f;
            }
        }

        private void Update()
        {
            // Обрабатываем затухание только если свет сейчас включен
            if (flashLight != null && flashLight.enabled)
            {
                // Плавно уменьшаем текущую яркость до 0
                flashLight.intensity = Mathf.MoveTowards(flashLight.intensity, 0f, fadeSpeed * Time.deltaTime);

                // Как только яркость упала до нуля — полностью отключаем компонент света для экономии ресурсов
                if (flashLight.intensity <= 0f)
                {
                    flashLight.enabled = false;
                }
            }
        }

        // Публичный метод для запуска анимации вспышки
        public void AnimateFire()
        {
            if (flashLight == null) return;

            // Включаем свет и мгновенно сбрасываем яркость на максимум (исходное значение)
            flashLight.enabled = true;
            flashLight.intensity = _defaultIntensity;
        }
    }
}
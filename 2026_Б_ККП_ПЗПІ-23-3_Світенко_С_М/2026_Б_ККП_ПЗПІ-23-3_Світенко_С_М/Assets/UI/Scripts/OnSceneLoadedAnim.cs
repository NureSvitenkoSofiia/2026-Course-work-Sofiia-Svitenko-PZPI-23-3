using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Scripts
{
    public class OnSceneLoadedAnim : MonoBehaviour
    {
        [SerializeField] private float panelAnimSpeed = 2f; 
        [SerializeField] private Image panel;

        private void Awake()
        {
            // Проверяем, назначена ли панель в инспекторе
            if (panel != null)
            {
                // Включаем объект панели
                panel.gameObject.SetActive(true);
                
                // Запускаем процесс затухания
                StartCoroutine(FadeOutRoutine());
            }
            else
            {
                Debug.LogWarning("Panel Image не назначена в скрипте OnSceneLoadedAnim!");
                Destroy(gameObject);
            }
        }

        private IEnumerator FadeOutRoutine()
        {
            // Устанавливаем начальную альфу в 1 (полностью закрашено)
            Color color = panel.color;
            color.a = 1f;
            panel.color = color;

            // Уменьшаем альфу до 0
            while (color.a > 0f)
            {
                color.a -= Time.deltaTime * panelAnimSpeed;
                panel.color = color;
                yield return null; // Ждем следующего кадра
            }

            // На всякий случай фиксируем в 0
            color.a = 0f;
            panel.color = color;

            // Самоуничтожение объекта со скриптом (или всей плашки)
            // Если скрипт висит на отдельном объекте, который нужно удалить — используй Destroy(gameObject)
            Destroy(gameObject);
        }
    }
}
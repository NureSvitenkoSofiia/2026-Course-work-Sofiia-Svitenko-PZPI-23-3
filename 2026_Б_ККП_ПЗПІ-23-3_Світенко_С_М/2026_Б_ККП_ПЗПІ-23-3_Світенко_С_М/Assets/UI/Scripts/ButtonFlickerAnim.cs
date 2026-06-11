using UnityEngine;
using UnityEngine.UI;

namespace UI.Scripts
{
    [RequireComponent(typeof(Image))]
    public class ButtonFlickerAnim : MonoBehaviour
    {
        [SerializeField] private float speed = 2f;
        [SerializeField] private float minAlpha = 0.3f;
        [SerializeField] private float maxAlpha = 1f;

        private Image _buttonImage;

        private void Start()
        {
            // Получаем компонент Image
            _buttonImage = GetComponent<Image>();
        }

        private void Update()
        {
            // Считаем текущую фазу мигания
            float t = Mathf.PingPong(Time.time * speed, 1f);
            float currentAlpha = Mathf.Lerp(minAlpha, maxAlpha, t);
            
            // Получаем текущий цвет, меняем ему альфа-канал и возвращаем обратно
            Color color = _buttonImage.color;
            color.a = currentAlpha;
            _buttonImage.color = color;
        }

        public void StopFlickering()
        {
            enabled = false;
            
            // Возвращаем максимальную прозрачность при остановке
            Color color = _buttonImage.color;
            color.a = maxAlpha;
            _buttonImage.color = color;
        }

        public void StartFlickering()
        {
            enabled = true;
        }
    }
}
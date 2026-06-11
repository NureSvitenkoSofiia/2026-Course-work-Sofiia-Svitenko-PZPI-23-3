using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class ResourceDropController : MonoBehaviour
    {
        [Header("Drop Settings")]
        public int valueCredits;

        [SerializeField] private AudioSource dropAudio;
        
        [Header("Animation Settings")]
        [SerializeField] private Transform coinTransform; 
        [SerializeField] private float rotationSpeed = 100f; // Скорость вращения
        [SerializeField] private float bobAmplitude = 0.5f;  // Высота покачивания (волны)
        [SerializeField] private float bobFrequency = 2f;    // Скорость покачивания

        [Header("Magnet Settings")]
        [SerializeField] private float detectionRadius = 15f;  // Радиус, при котором начинается притяжение
        [SerializeField] private float attractSpeed = 5f;      // Начальная скорость полета к игроку
        [SerializeField] private float attractAcceleration = 15f; // Ускорение полета
        [SerializeField] private float collectionDistance = 2f; // Дистанция подбора

        private bool _isAttracting;
        private Transform _targetPlayer;
        
        private float _detectTimer;
        private float _currentAttractSpeed;
        private Vector3 _startLocalPos;

        private void Start()
        {
            if (coinTransform != null)
            {
                _startLocalPos = coinTransform.localPosition;
            }
            _currentAttractSpeed = attractSpeed;
        }

        private void Update()
        {
            AnimateCoin();

            if (!_isAttracting)
            {
                DetectPlayer();
            }
            else
            {
                FlyToPlayer();
            }
        }

        private void AnimateCoin()
        {
            if (coinTransform == null) return;

            // Вращение
            coinTransform.Rotate(Vector3.up * (rotationSpeed * Time.deltaTime), Space.Self);

            // Покачивание (синусоида вверх-вниз)
            float newY = _startLocalPos.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            coinTransform.localPosition = new Vector3(_startLocalPos.x, newY, _startLocalPos.z);
        }

        private void DetectPlayer()
        {
            _detectTimer += Time.deltaTime;
            if (_detectTimer < 0.2f) return;
            _detectTimer = 0f;

            Collider[] hits = Physics.OverlapSphere(transform.position, detectionRadius);
            
            foreach (var hit in hits)
            {
                FlightController flightController = hit.GetComponentInParent<FlightController>();
                
                if (flightController != null)
                {
                    _targetPlayer = flightController.transform;
                    _isAttracting = true;
                    break;
                }
            }
        }

        private void FlyToPlayer()
        {
            // Если игрок вдруг уничтожен во время притяжения монетки - прекращаем полет
            if (_targetPlayer == null)
            {
                _isAttracting = false;
                return;
            }

            // Двигаем корневой объект к игроку
            transform.position = Vector3.MoveTowards(transform.position, _targetPlayer.position, _currentAttractSpeed * Time.deltaTime);
            
            // Увеличиваем скорость с каждым кадром для эффекта магнитного рывка
            _currentAttractSpeed += attractAcceleration * Time.deltaTime;

            // Проверяем, достигли ли мы игрока
            if (Vector3.Distance(transform.position, _targetPlayer.position) <= collectionDistance)
            {
                Collect();
            }
        }

        private void Collect()
        {
            // Ищем трюм на объекте игрока и зачисляем кредиты
            if (_targetPlayer.TryGetComponent(out CargoStorage cargoStorage))
            {
                cargoStorage.PutCredits(valueCredits);
                
                if (dropAudio != null)
                {
                    dropAudio.Play();
                }
            }

            // Прячем визуал монетки, чтобы для игрока она "исчезла"
            if (coinTransform != null)
            {
                coinTransform.gameObject.SetActive(false);
            }

            // Вычисляем длину клипа (если вдруг аудио сорса или клипа нет, задержка будет 0)
            float destroyDelay = 0f;
            if (dropAudio != null && dropAudio.clip != null)
            {
                destroyDelay = dropAudio.clip.length;
            }

            // Отключаем сам скрипт, чтобы логика Update, поиска и перемещения остановилась
            this.enabled = false;

            // Удаляем объект с задержкой, равной длине звука
            Destroy(gameObject, destroyDelay);
        }

        // Отрисовка радиуса притяжения в редакторе для удобной настройки
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
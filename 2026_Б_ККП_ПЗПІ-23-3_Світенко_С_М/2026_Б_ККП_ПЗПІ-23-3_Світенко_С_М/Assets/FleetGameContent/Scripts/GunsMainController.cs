using System.Collections.Generic;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    /// <summary>
    /// Скрипт для управления и настройки всех пушек на корабле
    /// </summary>
    public class GunsMainController : MonoBehaviour
    {
        private readonly List<GunController> _allGuns = new();

        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private GameObject aimMarkerPrefab; //спавнится в месте, куда произошло наведение
        [SerializeField] private AudioSource gunAudio, errorAudio;

        [Header("Aim Settings")]
        [Tooltip("Зона на экране, где разрешено наведение (Белая зона)")]
        [SerializeField] private RectTransform validAimZone; // === НОВОЕ ПОЛЕ: Белая зона ===
        [SerializeField] private LayerMask aimLayerMask; 
        [SerializeField] private float holdDurationToAim = 0.3f; 
        [SerializeField] private float allowedMovementThreshold = 50f; 
        [Tooltip("No target found aim dist")]
        [SerializeField] private float defaultAimDistance = 2000f; 

        // Флаги для отслеживания состояния выстрелов за один залп (кадр)
        private bool _anyGunFiredSuccessfully;
        private bool _anyGunFailedToFire;

        // === ПЕРЕМЕННЫЕ ДЛЯ ЛОГИКИ НАВЕДЕНИЯ ===
        private Transform _currentAimMarker; 
        private float _touchStartTime;
        private Vector2 _touchStartPosition;
        private bool _isHoldingForAim;
        private int _aimFingerId = -1;

        public void RegisterGunToMainController(GunController newGun)
        {
            _allGuns.Add(newGun);
        }
        
        public void UnregisterGun(GunController gunController)
        {
            _allGuns.Remove(gunController);
        }

        private void Update()
        {
            HandleAimInput();

            // Если маркер существует, заставляем все пушки смотреть на него
            if (_currentAimMarker != null)
            {
                foreach (var gun in _allGuns)
                {
                    gun.SetGunDirectionByTargetTransform(_currentAimMarker);
                }
            }
        }

        private void HandleAimInput()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                // 1. Начало касания
                if (t.phase == TouchPhase.Began)
                {
                    // === ПРОВЕРКА БЕЛОЙ ЗОНЫ ===
                    // Если палец нажал вне разрешенной зоны, просто игнорируем это касание
                    if (!IsTouchInValidZone(t.position)) 
                        continue;

                    if (!_isHoldingForAim)
                    {
                        _isHoldingForAim = true;
                        _touchStartTime = Time.time;
                        _touchStartPosition = t.position;
                        _aimFingerId = t.fingerId;
                    }
                }
                
                // Обрабатываем только тот палец, который начал процесс наведения
                if (_isHoldingForAim && t.fingerId == _aimFingerId)
                {
                    // 2. Если палец сместился слишком сильно - отменяем наведение
                    if (t.phase == TouchPhase.Moved)
                    {
                        if (Vector2.Distance(_touchStartPosition, t.position) > allowedMovementThreshold)
                        {
                            _isHoldingForAim = false;
                        }
                    }

                    // 3. Если палец стоит на месте
                    if (t.phase == TouchPhase.Stationary || t.phase == TouchPhase.Moved)
                    {
                        if (_isHoldingForAim && Time.time - _touchStartTime >= holdDurationToAim)
                        {
                            PerformAimRaycast(t.position);
                            _isHoldingForAim = false; 
                        }
                    }

                    // 4. Палец отпущен
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        _isHoldingForAim = false;
                    }
                }
            }
        }

        // === НОВЫЙ МЕТОД: Проверка попадания пальца в RectTransform ===
        private bool IsTouchInValidZone(Vector2 touchPosition)
        {
            // Если зона не назначена, считаем весь экран валидным (защита от ошибок)
            if (validAimZone == null) return true;
            return RectTransformUtility.RectangleContainsScreenPoint(validAimZone, touchPosition, null);
        }

        private void PerformAimRaycast(Vector2 screenPosition)
        {
            if (mainCamera == null) return;

            Ray ray = mainCamera.ScreenPointToRay(screenPosition);
            
            // Изначально предполагаем, что луч ушел в пустоту
            Vector3 targetPoint = ray.GetPoint(defaultAimDistance);

            // Пускаем прошивающий луч, чтобы собрать все объекты на линии
            RaycastHit[] hits = Physics.RaycastAll(ray, 10000f, aimLayerMask);
            
            // Сортируем попадания от ближайшего к дальнему
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                // Игнорируем зоны видимости и радары
                if (hit.collider.isTrigger) continue;

                // === ЗАЩИТА ОТ САМОСТРЕЛА ===
                // Если мы попали в часть собственного корабля (его root совпадает с нашим) - пропускаем
                if (hit.transform.root == transform) continue;

                // Нашли первый реальный твердый объект, который не является нашим кораблем!
                targetPoint = hit.point;
                break;
            }

            // Перемещаем или спавним маркер в полученной точке (targetPoint)
            if (_currentAimMarker == null && aimMarkerPrefab != null)
            {
                GameObject markerInstance = Instantiate(aimMarkerPrefab, targetPoint, Quaternion.identity);
                _currentAimMarker = markerInstance.transform;
            }
            else if (_currentAimMarker != null)
            {
                _currentAimMarker.position = targetPoint;
            }
        }

        public void InitiateFireOfAllGuns()
        {
            _anyGunFiredSuccessfully = false;
            _anyGunFailedToFire = false;

            foreach (var controller in _allGuns)
            {
                controller.InitiateFire();
            }

            if (_anyGunFiredSuccessfully)
            {
                if (gunAudio != null) gunAudio.Play();
            }
            else if (_anyGunFailedToFire)
            {
                if (errorAudio != null) errorAudio.Play();
            }
        }

        public void OnFireSuccess()
        {
            _anyGunFiredSuccessfully = true;
        }

        public void OnFireFail()
        {
            _anyGunFailedToFire = true;
        }
    }
}
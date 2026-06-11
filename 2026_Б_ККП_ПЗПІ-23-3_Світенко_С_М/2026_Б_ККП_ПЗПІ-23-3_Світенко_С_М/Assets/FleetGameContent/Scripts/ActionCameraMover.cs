using System.Collections.Generic;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class ActionCameraMover : MonoBehaviour
    {
        private enum CameraState 
        {
            FollowShip,
            Static
        }
        
        [Header("Touch Settings")]
        [Tooltip("Рект Трансформ, в пределах которого свайпы считаются валидными (Белая зона)")]
        [SerializeField] private RectTransform validSwipeZone;
        
        [Header("Mode Settings")]
        [SerializeField] private CameraState currentMode = CameraState.FollowShip;

        [Header("Camera Settings")]
        [SerializeField] private float speedrot = 0.05f;
        [SerializeField] private bool inversionY, inversionX;
        [SerializeField] private float followSpeed = 2f; // Скорость задержки камеры
        
        [SerializeField] private float minXAngle = -89f; // Максимально вниз
        [SerializeField] private float maxXAngle = 89f;  // Максимально вверх
    
        [SerializeField] private float zoomSpeed = 20f; // Скорость изменения угла обзора
        [SerializeField] private float minFOV = 10f, maxFOV = 80f; // Ограничения угла обзора

        private float _rotx, _roty;
        private float _targetYRotation; // Целевая ротация для оси Y самолета
        private Transform _ship;
        private Camera _actionCamera;

        // Список для хранения только "свободных" от UI касаний
        private readonly List<Touch> _validTouches = new List<Touch>();
        
        // Белый список для пальцев, которые начали движение внутри разрешенной зоны
        private readonly HashSet<int> _validFingerIds = new HashSet<int>();

        private void Start()
        {
            _ship = transform.parent;
            
            // Защита от NullReference, если камера заспавнится без родителя в статичном режиме
            if (_ship != null)
            {
                _targetYRotation = _ship.eulerAngles.y; // Запоминаем начальный угол
            }
            else
            {
                _targetYRotation = transform.eulerAngles.y;
            }

            _actionCamera = transform.GetChild(0).gameObject.GetComponent<Camera>();

            // Инициализируем стартовые углы камеры, чтобы она не "прыгала" в 0 при запуске статичного режима
            _roty = transform.eulerAngles.y;
            _rotx = transform.eulerAngles.x;
            if (_rotx > 180f) _rotx -= 360f; // Нормализация для Clamp
        }

        private void Update()
        {
            FilterTouches(); // Сначала отсеиваем UI-касания
            UpdateAngles();
            UpdateFieldOfView();
        }
        
        // === МЕТОД ДЛЯ СИНХРОНИЗАЦИИ ===
        public void SyncAnglesWithCurrentTransform()
        {
            _rotx = transform.eulerAngles.x;
            if (_rotx > 180f) _rotx -= 360f; // Нормализация для Mathf.Clamp
            _roty = transform.eulerAngles.y;

            if (_ship != null)
            {
                _targetYRotation = _ship.eulerAngles.y;
            }
        }

        private void FilterTouches()
        {
            _validTouches.Clear(); 
            
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                
                // 1. Когда палец только касается экрана, проверяем, попал ли он в БЕЛУЮ ЗОНУ
                if (t.phase == TouchPhase.Began)
                {
                    if (IsTouchInValidZone(t.position))
                    {
                        // Запоминаем ID этого пальца как валидный
                        _validFingerIds.Add(t.fingerId);
                    }
                }
                // 2. Когда палец отрывается от экрана, выкидываем его ID из белого списка
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _validFingerIds.Remove(t.fingerId);
                }

                // 3. Если ID пальца ЕСТЬ в белом списке, добавляем его в рабочие касания камеры
                if (_validFingerIds.Contains(t.fingerId))
                {
                    _validTouches.Add(t);
                }
            }
        }

        private bool IsTouchInValidZone(Vector2 touchPosition)
        {
            // Если зона не назначена в инспекторе, считаем весь экран валидным (защита от ошибок)
            if (validSwipeZone == null) return true;

            // Проверяем, находится ли точка касания внутри заданного RectTransform
            return RectTransformUtility.RectangleContainsScreenPoint(validSwipeZone, touchPosition, null);
        }

        private void UpdateAngles()
        {
            // ИСПРАВЛЕНИЕ: Вращаем камеру ТОЛЬКО если на экране ровно 1 палец
            if (_validTouches.Count == 1)
            {
                Touch t = _validTouches[0];

                if (t.phase == TouchPhase.Moved)
                {
                    _roty += (inversionY ? t.deltaPosition.x : -t.deltaPosition.x) * speedrot;
                    _rotx += (inversionX ? -t.deltaPosition.y : t.deltaPosition.y) * speedrot;
                    
                    _rotx = Mathf.Clamp(_rotx, minXAngle, maxXAngle);
                }
            }

            // === РАЗДЕЛЕНИЕ ЛОГИКИ ВРАЩЕНИЯ ===
            if (currentMode == CameraState.FollowShip && _ship != null)
            {
                // Старая логика: камера следует за ротацией корабля с задержкой
                float yDelta = Mathf.DeltaAngle(_targetYRotation, _ship.eulerAngles.y);
                _targetYRotation += yDelta * Time.deltaTime * followSpeed;

                Quaternion aircraftRotation = Quaternion.Euler(0, _targetYRotation, 0);
                Quaternion cameraRotation = Quaternion.Euler(_rotx, _roty, 0);

                transform.rotation = aircraftRotation * cameraRotation;
            }
            else
            {
                // Новая логика: статичная камера, вращается только от свайпов
                transform.rotation = Quaternion.Euler(_rotx, _roty, 0);
            }
        }

        private void UpdateFieldOfView()
        {
            // Управление колесиком мыши для ПК
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _actionCamera.fieldOfView -= scroll * zoomSpeed;
            }
        
            // Нажатие Ctrl уменьшает FOV, Shift увеличивает.
            if (Input.GetKey(KeyCode.LeftControl)) 
                _actionCamera.fieldOfView -= zoomSpeed;
            if (Input.GetKey(KeyCode.LeftShift)) 
                _actionCamera.fieldOfView += zoomSpeed;

            // Управление жестом "щипок" на мобильных устройствах
            // Зум срабатывает, только если у нас есть минимум 2 касания из БЕЛОЙ ЗОНЫ
            if (_validTouches.Count >= 2)
            {
                Touch touch0 = _validTouches[0];
                Touch touch1 = _validTouches[1];

                float prevDistance = (touch0.position - touch0.deltaPosition - (touch1.position - touch1.deltaPosition)).magnitude;
                float currentDistance = (touch0.position - touch1.position).magnitude;

                float deltaPinch = prevDistance - currentDistance;
                _actionCamera.fieldOfView += deltaPinch * zoomSpeed * 0.04f * Time.deltaTime;
            }

            // Ограничение угла обзора
            _actionCamera.fieldOfView = Mathf.Clamp(_actionCamera.fieldOfView, minFOV, maxFOV);
        }
    }
}
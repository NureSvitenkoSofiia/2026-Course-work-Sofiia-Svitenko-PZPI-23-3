using UnityEngine;
using UnityEngine.UI;

namespace FleetGameContent.Scripts
{
    public class LootHealth : MonoBehaviour
    {
        public int health;
        public int lootCredits;

        [Space(10)]
        [SerializeField] private bool autoRandomLootSelection;
        [SerializeField] private int minRandomLoot, maxRandomLoot;
    
        [Space(10)]
        [SerializeField] private bool autoRandomHealthSelection;
        [SerializeField] private int minRandomHealth, maxRandomHealth;

        [Space(10)]
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private GameObject explosionAnimPrefab;

        [Space(15)]
        [Header("--- FLOATING HEALTH BAR SETTINGS ---")]
        [SerializeField] private Vector2 barSize = new(3f, 0.3f);
        [SerializeField] private Color healthColor = Color.yellow;
        [SerializeField] private Color backgroundColor = new(0, 0, 0, 0.7f);
        
        // Отступ теперь считается от самой верхней точки (макушки) коллайдера
        private readonly float _barHeightOffset = 2f; 

        private bool _isDestroyed = false;
        private int _maxHealth;

        private Transform _mainCameraTransform;
        private Canvas _uiCanvas;
        private RectTransform _healthFill;

        public void InitializeFromGenerator(int hp, int credits, GameObject coinPref, GameObject explosionPref)
        {
            health = hp;
            lootCredits = credits;
            coinPrefab = coinPref;
            explosionAnimPrefab = explosionPref;
            
            autoRandomLootSelection = false; 
            autoRandomHealthSelection = false;
            
            // Важно инициализировать макс. здоровье тут для астероидов из генератора
            _maxHealth = health; 
        }

        private void Start()
        {
            if (autoRandomLootSelection)
            {
                lootCredits = Random.Range(minRandomLoot, maxRandomLoot);
            }

            if (autoRandomHealthSelection)
            {
                health = Random.Range(minRandomHealth, maxRandomHealth);
            }

            // Запоминаем максимальное здоровье (если оно не было установлено генератором)
            if (_maxHealth == 0) _maxHealth = health;

            if (Camera.main != null) _mainCameraTransform = Camera.main.transform;
        }

        private void LateUpdate()
        {
            // Если UI еще не создан или объект уничтожен - не тратим ресурсы
            if (_isDestroyed || _uiCanvas == null) return;

            if (_mainCameraTransform == null)
            {
                Camera cam = Camera.main;
                if (cam != null) _mainCameraTransform = cam.transform;
                else return; 
            }

            _uiCanvas.transform.rotation = _mainCameraTransform.rotation;
        }

        public void TakeDamage(int amount)
        {
            if (_isDestroyed) return;

            health -= amount;

            // === ЛЕНИВАЯ ГЕНЕРАЦИЯ UI ===
            // Создаем бар ТОЛЬКО после первого попадания
            if (_uiCanvas == null)
            {
                GenerateFloatingBar();
            }

            UpdateUI();

            if (health <= 0)
            {
                Die();
            }
        }

        // === ВЫЧИСЛЕНИЕ ЦЕНТРА (ДЛЯ ВЗРЫВА И ЛУТА) ===
        private Vector3 GetCenterPosition()
        {
            if (TryGetComponent(out Collider col))
            {
                return col.bounds.center; 
            }
            return transform.position; 
        }

        // === ВЫЧИСЛЕНИЕ МАКУШКИ (ДЛЯ UI) ===
        private Vector3 GetTopPosition()
        {
            if (TryGetComponent(out Collider col))
            {
                // bounds.max.y возвращает самую верхнюю точку объекта в мировых координатах
                return new Vector3(col.bounds.center.x, col.bounds.max.y, col.bounds.center.z); 
            }
            return transform.position; 
        }

        private void Die()
        {
            _isDestroyed = true;

            Vector3 centerPos = GetCenterPosition();

            if (explosionAnimPrefab != null)
            {
                Instantiate(explosionAnimPrefab, centerPos, transform.rotation);
            }

            if (coinPrefab != null && lootCredits > 0)
            {
                GameObject droppedCoin = Instantiate(coinPrefab, centerPos, Quaternion.identity);
                        
                if (droppedCoin.TryGetComponent(out ResourceDropController dropController))
                {
                    dropController.valueCredits = lootCredits;
                }
            }

            if (_uiCanvas != null) Destroy(_uiCanvas.gameObject);

            Destroy(gameObject);
        }

        // === ЛОГИКА UI ===

        private void GenerateFloatingBar()
        {
            GameObject canvasObj = new GameObject("FloatingHealthBar");
            canvasObj.transform.SetParent(transform);
            
            // Компенсируем огромный масштаб астероида, чтобы UI не растягивало
            Vector3 parentScale = transform.lossyScale;
            canvasObj.transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);

            // Ставим UI строго над макушкой с небольшим отступом (в абсолютных мировых координатах)
            canvasObj.transform.position = GetTopPosition() + new Vector3(0, _barHeightOffset, 0);

            _uiCanvas = canvasObj.AddComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.WorldSpace;
            // Скрывать false больше не нужно, так как бар спавнится сразу по факту удара
            
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = barSize;

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(canvasObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = backgroundColor;
            SetFullRect(bgObj.GetComponent<RectTransform>());

            GameObject hObj = new GameObject("HealthFill");
            hObj.transform.SetParent(canvasObj.transform, false);
            Image hImg = hObj.AddComponent<Image>();
            hImg.color = healthColor;
            _healthFill = hObj.GetComponent<RectTransform>();
            SetFillRect(_healthFill);
        }

        private void UpdateUI()
        {
            if (_uiCanvas == null || _healthFill == null || _maxHealth <= 0) return;

            float hPct = Mathf.Clamp01((float)health / _maxHealth);
            _healthFill.anchorMax = new Vector2(hPct, 1f);
        }

        private void SetFullRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        private void SetFillRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 1f); 
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.pivot = new Vector2(0f, 0.5f);
        }
    }
}
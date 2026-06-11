using UnityEngine;
using UnityEngine.UI;

namespace FleetGameContent.Scripts
{
    public enum HealthMode
    {
        Player,
        Npc,
        NpcNoShields
    }

    public class Health : MonoBehaviour
    {
        [Header("--- GENERAL SETTINGS ---")]
        [SerializeField] private HealthMode currentMode = HealthMode.Player;
        [SerializeField] private int maxHealth;
        [SerializeField] private AudioSource damageEffect;

        [Space(15)]
        [Header("--- PLAYER UI SETTINGS (Ignore for NPC) ---")]
        [SerializeField] private int alertTotalHealth;
        [SerializeField] private AudioSource lowHpAlert;
        [SerializeField] private Text healthValueTextInt; 
        [SerializeField] private Text shieldValueTextInt;
        [SerializeField] private Image[] healthBarSections; 
        [SerializeField] private Image[] shieldBarSections;
        [SerializeField] private GameObject onDeathUiPrefab;

        [Space(15)] [Header("--- NPC FLOATING BAR SETTINGS (Ignore for Player) ---")]
        [SerializeField] private Vector2 npcBarSize = new(3f, 0.3f);
        [SerializeField] private float npcBarHeightOffset = 2.5f;
        [SerializeField] private Color npcHealthColor = Color.red;
        [SerializeField] private Color npcShieldColor = Color.cyan;
        [SerializeField] private Color npcBackgroundColor = new(0, 0, 0, 0.7f);
        [SerializeField] private GameObject coinPrefab;

        [Space(15)] 
        [SerializeField] private GameObject explosionEffectPrefab;

        private int _currentHealth;
        private int _maxHealth;
        private int _currentShield;
        private int _maxShield;
        private int _shieldRegenerationPerSecond; 
        private bool _isAlive = true;

        private Color[] _healthOriginalColors;
        private Color[] _shieldOriginalColors;
        private float _shieldRegenAccumulator;

        private Transform _mainCameraTransform;
        private Canvas _npcCanvas;
        private RectTransform _npcHealthFill;
        private RectTransform _npcShieldFill;

        private void Awake()
        {
            _maxHealth = maxHealth;
            _currentHealth = _maxHealth;

            if (currentMode == HealthMode.Player)
            {
                _healthOriginalColors = new Color[healthBarSections.Length];
                for (int i = 0; i < healthBarSections.Length; i++)
                {
                    if (healthBarSections[i] != null)
                        _healthOriginalColors[i] = healthBarSections[i].color;
                }

                _shieldOriginalColors = new Color[shieldBarSections.Length];
                for (int i = 0; i < shieldBarSections.Length; i++)
                {
                    if (shieldBarSections[i] != null)
                        _shieldOriginalColors[i] = shieldBarSections[i].color;
                }
            }
            else
            {
                GenerateNpcFloatingBar();
            }
            
            // Кэшируем камеру один раз на старте
            if (Camera.main != null) _mainCameraTransform = Camera.main.transform;
            
            RefreshUI();
        }

        private void Update()
        {
            if (!_isAlive || currentMode == HealthMode.NpcNoShields) return;

            if (_currentShield < _maxShield && _shieldRegenerationPerSecond > 0)
            {
                _shieldRegenAccumulator += _shieldRegenerationPerSecond * Time.deltaTime;
                
                if (_shieldRegenAccumulator >= 1f)
                {
                    int regenAmount = Mathf.FloorToInt(_shieldRegenAccumulator);
                    _currentShield += regenAmount;
                    _shieldRegenAccumulator -= regenAmount;

                    if (_currentShield > _maxShield) _currentShield = _maxShield;
                    
                    RefreshUI();
                }
            }
        }

        private void LateUpdate()
        {
            if (!_isAlive || currentMode == HealthMode.Player || _npcCanvas == null) return;

            // Если камера потерялась (например, при смене сцен или уничтожении), ищем новую безопасно
            if (_mainCameraTransform == null)
            {
                Camera cam = Camera.main;
                if (cam != null) _mainCameraTransform = cam.transform;
                else return; 
            }

            _npcCanvas.transform.rotation = _mainCameraTransform.rotation;
        }
        
        public void InitializeNpcStats(int newMaxHealth, int newMaxShield, int shieldRegen)
        {
            maxHealth = newMaxHealth;
            RegisterNewShieldData(newMaxShield, shieldRegen);
        }

        public void RegisterNewShieldData(int maxShield, int shieldRegenerationPerSecond)
        {
            if (currentMode == HealthMode.NpcNoShields)
            {
                _maxShield = 0;
                _shieldRegenerationPerSecond = 0;
                _currentShield = 0;
            }
            else
            {
                _maxShield = maxShield;
                _shieldRegenerationPerSecond = shieldRegenerationPerSecond;
                _currentShield = _maxShield;
            }

            _maxHealth = maxHealth;
            _currentHealth = _maxHealth;
            _shieldRegenAccumulator = 0f;

            RefreshUI();
        }

        public void TakeCombatDamage(int damage)
        {
            if (damageEffect != null) damageEffect.Play();
            TakeDamage(damage);
        }

        public void TakeNonCombatDamage(int damage)
        {
            TakeDamage(damage);
        }

        private void TakeDamage(int damage)
        {
            if (!_isAlive) return;
            
            int initialDamage = damage;

            if (_currentShield > 0)
            {
                if (_currentShield >= damage)
                {
                    _currentShield -= damage;
                    damage = 0;
                }
                else
                {
                    damage -= _currentShield;
                    _currentShield = 0;
                }
            }

            if (damage > 0)
            {
                _currentHealth -= damage;
                
                if (_currentHealth <= 0)
                {
                    _currentHealth = 0; 
                    Die();
                }
            }
            
            if (currentMode == HealthMode.Npc || currentMode == HealthMode.NpcNoShields)
            {
                if (TryGetComponent(out NpcFlightController aiBrain))
                {
                    aiBrain.Feedback_TookDamage(initialDamage);
                }
            }

            RefreshUI();
        }

        private void Die()
        {
            _isAlive = false;
    
            // Если умирает игрок, сначала глушим всю сцену
            if (currentMode == HealthMode.Player)
            {
                if (lowHpAlert != null && lowHpAlert.isPlaying) lowHpAlert.Stop();
        
                // Находим все работающие AudioSource на сцене и выключаем им звук
                AudioSource[] allAudioSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
                foreach (AudioSource source in allAudioSources)
                {
                    source.mute = true; 
                }
            }

            // Спавним взрыв ПОСЛЕ мьюта
            if (explosionEffectPrefab != null)
            {
                Instantiate(explosionEffectPrefab, transform.position, transform.rotation);
            }

            // Логика уничтожения или спавна UI
            if (currentMode == HealthMode.NpcNoShields || currentMode == HealthMode.Npc)
            {
                // === ЛОГИКА ВЫПАДЕНИЯ ЛУТА ===
                if (coinPrefab != null && TryGetComponent(out CargoStorage cargo))
                {
                    int lootValue = cargo.GetCredits();
                    if (lootValue > 0)
                    {
                        // Создаем монетку на месте смерти
                        GameObject droppedCoin = Instantiate(coinPrefab, transform.position, Quaternion.identity);
                        
                        // Передаем ей количество кредитов из трюма убитого NPC
                        if (droppedCoin.TryGetComponent(out ResourceDropController dropController))
                        {
                            dropController.valueCredits = lootValue;
                        }
                    }
                }

                if (_npcCanvas != null) Destroy(_npcCanvas.gameObject);
                Destroy(gameObject);
            } 
            else if (currentMode == HealthMode.Player)
            {
                // Спавним UI ПОСЛЕ мьюта
                if (onDeathUiPrefab != null)
                {
                    GetComponent<CargoStorage>().ClearCredits();
                    Instantiate(onDeathUiPrefab);
                }
            }
        }

        private void RefreshUI()
        {
            if (currentMode == HealthMode.Player) 
            {
                UpdatePlayerUI();
                HandleLowHealthAlert();
            }
            else 
            {
                UpdateNpcUI();
            }
        }

        private void HandleLowHealthAlert()
        {
            if (lowHpAlert == null || !_isAlive) return;

            bool isHpLow = (_currentHealth + _currentShield) <= alertTotalHealth;
            
            if (isHpLow && !lowHpAlert.isPlaying)
            {
                lowHpAlert.Play();
            }
            else if (!isHpLow && lowHpAlert.isPlaying)
            {
                lowHpAlert.Stop();
            }
        }

        private void UpdatePlayerUI()
        {
            if (healthValueTextInt != null) healthValueTextInt.text = _currentHealth.ToString();
            if (shieldValueTextInt != null) shieldValueTextInt.text = _currentShield.ToString();

            UpdateSegments(healthBarSections, _healthOriginalColors, _currentHealth, _maxHealth);
            UpdateSegments(shieldBarSections, _shieldOriginalColors, _currentShield, _maxShield);
        }

        private void UpdateSegments(Image[] segments, Color[] originalColors, int currentValue, int maxValue)
        {
            if (segments == null || segments.Length == 0 || maxValue <= 0) return;
            float valuePerSegment = (float)maxValue / segments.Length;

            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == null) continue;
                float segmentHealth = currentValue - (i * valuePerSegment);
                float fillFraction = Mathf.Clamp01(segmentHealth / valuePerSegment);
                segments[i].color = Color.Lerp(Color.black, originalColors[i], fillFraction);
            }
        }

        private void GenerateNpcFloatingBar()
        {
            GameObject canvasObj = new GameObject("FloatingHealthBar");
            canvasObj.transform.SetParent(transform);
            canvasObj.transform.localPosition = new Vector3(0, npcBarHeightOffset, 0);

            _npcCanvas = canvasObj.AddComponent<Canvas>();
            _npcCanvas.renderMode = RenderMode.WorldSpace;
            
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = npcBarSize;

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(canvasObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = npcBackgroundColor;
            SetFullRect(bgObj.GetComponent<RectTransform>());

            GameObject hObj = new GameObject("HealthFill");
            hObj.transform.SetParent(canvasObj.transform, false);
            Image hImg = hObj.AddComponent<Image>();
            hImg.color = npcHealthColor;
            _npcHealthFill = hObj.GetComponent<RectTransform>();
            SetFillRect(_npcHealthFill);

            if (currentMode != HealthMode.NpcNoShields)
            {
                GameObject sObj = new GameObject("ShieldFill");
                sObj.transform.SetParent(canvasObj.transform, false);
                Image sImg = sObj.AddComponent<Image>();
                sImg.color = npcShieldColor;
                _npcShieldFill = sObj.GetComponent<RectTransform>();
                SetFillRect(_npcShieldFill);
            }
        }

        private void UpdateNpcUI()
        {
            if (_npcCanvas == null) return;

            if (_npcHealthFill != null && _maxHealth > 0)
            {
                float hPct = Mathf.Clamp01((float)_currentHealth / _maxHealth);
                _npcHealthFill.anchorMax = new Vector2(hPct, 1f);
            }

            if (_npcShieldFill != null)
            {
                if (_maxShield > 0)
                {
                    float sPct = Mathf.Clamp01((float)_currentShield / _maxShield);
                    _npcShieldFill.anchorMax = new Vector2(sPct, 1f);
                    _npcShieldFill.gameObject.SetActive(sPct > 0); 
                }
                else
                {
                    _npcShieldFill.gameObject.SetActive(false);
                }
            }
        }

        public int GetCorpusHealth() => _currentHealth;
        public int GetShieldHealth() => _currentShield;
        public int GetMaxHealth() => _maxHealth + _maxShield;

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
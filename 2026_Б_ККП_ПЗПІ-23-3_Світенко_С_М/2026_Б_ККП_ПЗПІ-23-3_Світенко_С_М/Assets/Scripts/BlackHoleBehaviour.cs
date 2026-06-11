using UnityEngine;
using UnityEngine.SceneManagement; 
using TMPro;
using FleetGameContent.Scripts; // Добавлено, чтобы черная дыра видела скрипт Health

public class BlackHoleBehaviour : MonoBehaviour
{
    [Header("Growth Settings")]
    [Tooltip("X-axis is time (0 to 1). Y-axis is size progress (0 to 1).")]
    public AnimationCurve growthCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.66f, 0.45f),
        new Keyframe(1f, 1f)
    );

    [Header("Game Over Settings")]
    [Tooltip("Name of the scene to load when the player loses. Leave empty to reload current scene.")]
    public string sceneToLoadOnDeath = "GlobalMapScene";

    private float _targetScale;
    private TextMeshProUGUI _alertText;
    
    private float _growthDuration = 150f; 
    private float _elapsedTime = 0f;
    private Vector3 _initialScale;

    public void Initialize(float targetScale, TextMeshProUGUI alertText)
    {
        _targetScale = targetScale;
        _alertText = alertText;
        _initialScale = transform.localScale;
        _elapsedTime = 0f;

        if (_alertText != null)
        {
            _alertText.gameObject.SetActive(true);
        }
        
        Debug.Log($"Black hole spawned at {transform.position}. 2.5 minutes until collapse!");
    }

    void Update()
    {
        if (_elapsedTime < _growthDuration)
        {
            _elapsedTime += Time.deltaTime;

            float linearProgress = _elapsedTime / _growthDuration;
            float curveProgress = growthCurve.Evaluate(linearProgress);

            float currentScale = Mathf.Lerp(_initialScale.x, _targetScale, curveProgress);
            transform.localScale = new Vector3(currentScale, currentScale, currentScale);

            if (_alertText != null)
            {
                float timeLeft = _growthDuration - _elapsedTime;
                _alertText.text = $"Sector collapse in: {Mathf.CeilToInt(timeLeft)} sec.";
            }
        }
        else
        {
            // Время вышло!
            if (_alertText != null)
            {
                _alertText.text = "SECTOR ANNIHILATED.";
            }
            
            TriggerGameOver();
            enabled = false;
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        // Пытаемся найти скрипт Health на объекте, который коснулся черной дыры
        Health entity = other.GetComponent<Health>();
        
        // Если Health не найден на самом объекте, возможно он на родительском (зависит от твоей иерархии)
        if (entity == null)
        {
            entity = other.GetComponentInParent<Health>();
        }

        // Если у объекта есть здоровье — уничтожаем его
        if (entity != null)
        {
            Debug.Log($"Black hole consumed {other.gameObject.name} on contact!");
            entity.TakeNonCombatDamage(999999);
        }
    }
    private void TriggerGameOver()
    {
        Debug.Log("The black hole consumed everything. Triggering Game Over.");

        // 1. АННИГИЛЯЦИЯ ВСЕГО ЖИВОГО
        // Ищем все объекты на сцене, на которых висит скрипт Health (Игрок и все NPC)
        Health[] allLivingEntities = Object.FindObjectsByType<Health>(FindObjectsSortMode.None);
        
        foreach (Health entity in allLivingEntities)
        {
            if (entity != null)
            {
                // Наносим колоссальный урон, который гарантированно пробьет любые щиты и броню.
                // Скрипт Health сам поймет, что здоровье упало ниже нуля, и вызовет метод Die() со взрывом.
                entity.TakeNonCombatDamage(999999);
            }
        }

        Debug.Log($"Black hole destroyed {allLivingEntities.Length} ships in the sector.");

        // 2. Переключаем сцену
        if (!string.IsNullOrEmpty(sceneToLoadOnDeath))
        {
            Debug.Log($"Loading scene: {sceneToLoadOnDeath}");
            SceneManager.LoadScene(sceneToLoadOnDeath);
        }
        else
        {
            Debug.Log("Reloading current scene.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
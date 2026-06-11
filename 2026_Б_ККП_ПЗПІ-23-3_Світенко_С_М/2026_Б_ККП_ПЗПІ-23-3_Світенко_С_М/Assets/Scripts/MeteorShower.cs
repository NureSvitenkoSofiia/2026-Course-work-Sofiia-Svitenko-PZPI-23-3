using UnityEngine;
using UnityEngine.UI;

public class MeteorShower : MonoBehaviour
{
    [Header("Настройки генератора")]
    public GameObject meteorPrefab;    // Наш префаб ShootingStar
    public RectTransform container;    // Твой SpaceBackground

    [Header("Настройки полета")]
    public float minSpawnTime = 0.5f;  // Минимальное время между звездами
    public float maxSpawnTime = 3f;    // Максимальное время
    public float meteorSpeed = 1500f;  // Скорость полета

    private float timer;
    private float currentSpawnInterval;

    void Start()
    {
        currentSpawnInterval = Random.Range(minSpawnTime, maxSpawnTime);
    }

    void Update()
    {
        timer += Time.deltaTime;
        
        // Время пришло - спавним метеорит!
        if (timer >= currentSpawnInterval)
        {
            SpawnMeteor();
            timer = 0;
            currentSpawnInterval = Random.Range(minSpawnTime, maxSpawnTime); // Задаем время для следующего
        }
    }

    void SpawnMeteor()
    {
        if (meteorPrefab == null || container == null) return;

        // 1. Создаем клон метеорита внутри контейнера
        GameObject m = Instantiate(meteorPrefab, container);
        RectTransform rt = m.GetComponent<RectTransform>();

        // 2. Выбираем случайную точку старта на карте
        float randomX = Random.Range(-container.rect.width / 2, container.rect.width / 2);
        float randomY = Random.Range(-container.rect.height / 2, container.rect.height / 2);
        rt.anchoredPosition = new Vector2(randomX, randomY);

        // 3. Поворачиваем его по диагонали (например, летит из правого верхнего в левый нижний)
        rt.localRotation = Quaternion.Euler(0, 0, 45); // Угол наклона

        // 4. Вешаем на него скрипт полета (он описан ниже)
        MeteorMover mover = m.AddComponent<MeteorMover>();
        mover.speed = meteorSpeed;

        // 5. Уничтожаем метеорит через 2 секунды, чтобы не засорять память телефона
        Destroy(m, 2f); 
    }
}

// Этот мини-скрипт заставляет метеорит лететь вперед
public class MeteorMover : MonoBehaviour
{
    public float speed;
    
    void Update()
    {
        // Летим вперед по локальной оси X (туда, куда повернут объект)
        transform.position += transform.right * (-speed) * Time.deltaTime;
    }
}   
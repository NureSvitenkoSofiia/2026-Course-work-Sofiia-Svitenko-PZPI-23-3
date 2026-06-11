using UnityEngine;

public class AsteroidMining : MonoBehaviour
{
    public string resourceName; // Название (Ferrum, Titanit и т.д.)
    public float currentHP;     // Текущее количество ресурсов
    public float maxHP;

    // Генератор вызовет эту функцию при создании камня
    public void Initialize(string oreName, float health)
    {
        resourceName = oreName;
        maxHP = health;
        currentHP = health;
    }

    // Эту функцию будет вызывать твой добывающий лазер
    public float MineResource(float miningPower)
    {
        if (currentHP <= 0) return 0; // Камень уже пуст

        // Сколько мы реально откололи за этот "тик" лазера
        float minedAmount = Mathf.Min(miningPower, currentHP);
        currentHP -= minedAmount;

        // Если выкопали всё до дна
        if (currentHP <= 0)
        {
            DestroyAsteroid();
        }

        return minedAmount; // Возвращаем добытое количество кораблю
    }

    void DestroyAsteroid()
    {
        Destroy(gameObject);
    }
}
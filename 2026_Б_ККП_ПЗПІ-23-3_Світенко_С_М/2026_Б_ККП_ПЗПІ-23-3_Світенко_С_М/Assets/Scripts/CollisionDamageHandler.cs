using FleetGameContent.Scripts;
using UnityEngine;

/// <summary>
/// Скрипт физического урона при столкновениях (таран, астероиды, стены).
/// Должен висеть в корне корабля (там же, где Rigidbody и Health).
/// Автоматически регистрирует удары всех дочерних коллайдеров.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(Health))]
public class CollisionDamageHandler : MonoBehaviour
{
    [Header("Collision Settings")]
    [SerializeField] private float minVelocityThreshold = 10f;
    [SerializeField] private float damageMultiplier = 5f;
    [SerializeField] private bool damageTargetToo = true;
    
    [Header("Audio Settings")]
    [SerializeField] private AudioSource collideAudio;
    [Tooltip("Минимальный питч (глухой звук при медленном столкновении)")]
    [SerializeField] private float minPitch = 0.7f;
    [Tooltip("Максимальный питч (звонкий резкий звук при сильном ударе)")]
    [SerializeField] private float maxPitch = 1.3f;
    [Tooltip("Скорость, при которой звук достигает максимального питча")]
    [SerializeField] private float maxSpeedForAudio = 50f;

    private Health _myHealth;

    private void Start()
    {
        _myHealth = GetComponent<Health>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        
        // --- ЛОГИКА ЗВУКА ---
        if (collideAudio != null)
        {
            // Вычисляем долю скорости от 0 до 1 (где 1 - это maxSpeedForAudio)
            float speedFactor = Mathf.Clamp01(impactSpeed / maxSpeedForAudio);
            
            // Плавно меняем питч от минимального к максимальному на основе скорости
            collideAudio.pitch = Mathf.Lerp(minPitch, maxPitch, speedFactor);
            
            // Опционально: можно завязать громкость на скорость, чтобы легкие касания были тише
            // Выкручиваем громкость на максимум, как только скорость превышает порог урона
            collideAudio.volume = Mathf.Clamp01(impactSpeed / minVelocityThreshold);
            
            collideAudio.Play();
        }
        // --------------------

        if (impactSpeed < minVelocityThreshold) return;
            
        float excessSpeed = impactSpeed - minVelocityThreshold;
        int calculatedDamage = Mathf.RoundToInt(excessSpeed * damageMultiplier);

        if (calculatedDamage <= 0) return;

        // 1. Наносим урон собственному корпусу/щитам
        if (_myHealth != null)
        {
            _myHealth.TakeNonCombatDamage(calculatedDamage);
        }

        // 2. Наносим урон бедолаге, с которым столкнулись (если у него есть здоровье)
        if (damageTargetToo)
        {
            Health targetHealth = collision.collider.GetComponentInParent<Health>();
            if (targetHealth != null)
            {
                targetHealth.TakeNonCombatDamage(calculatedDamage);
            }
        }
    }
}
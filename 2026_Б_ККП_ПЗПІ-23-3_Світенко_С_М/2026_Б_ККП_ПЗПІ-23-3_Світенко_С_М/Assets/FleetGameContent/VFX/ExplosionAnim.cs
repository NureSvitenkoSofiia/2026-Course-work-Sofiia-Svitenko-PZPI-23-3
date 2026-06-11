using System.Collections;
using UnityEngine;

namespace FleetGameContent.VFX
{
    public class ExplosionAnim : MonoBehaviour
    {
        [Header("Explosion Physics")]
        [SerializeField] private float explosionForce = 1500f;
        [SerializeField] private float explosionRadius = 50f;

        private readonly float _upwardsModifier = 0f; 

        private void Start()
        {
            ApplyExplosionForce();
            StartCoroutine(DestroyAfterDelay());
        }

        private void ApplyExplosionForce()
        {
            // Собираем все коллайдеры в сфере взрыва
            Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
            
            foreach (Collider hit in colliders)
            {
                // Ищем Rigidbody в корне объекта (на случай, если коллайдеры висят на крыльях/модулях)
                Rigidbody rb = hit.GetComponentInParent<Rigidbody>();
                
                if (rb != null)
                {
                    // ForceMode.Impulse лучше всего подходит для резких взрывов
                    rb.AddExplosionForce(explosionForce, transform.position, explosionRadius, _upwardsModifier, ForceMode.Impulse);
                }
            }
        }

        private IEnumerator DestroyAfterDelay()
        {
            float maxDuration = 0f;

            // 1. Считаем максимальную продолжительность всех партиклов
            ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in particles)
            {
                // Время жизни = длительность эмиттера + максимальное время жизни самой долгой частицы
                float duration = ps.main.duration + ps.main.startLifetime.constantMax;
                if (duration > maxDuration)
                {
                    maxDuration = duration;
                }
            }

            // 2. Проверяем, не длится ли звук взрыва дольше, чем партиклы
            AudioSource[] audioSources = GetComponentsInChildren<AudioSource>();
            foreach (var audio in audioSources)
            {
                if (audio.clip != null && audio.clip.length > maxDuration)
                {
                    maxDuration = audio.clip.length;
                }
            }

            // Ждем вычисленное время + 0.1 сек буфера для надежности
            yield return new WaitForSeconds(maxDuration + 0.1f);
            
            Destroy(gameObject);
        }
    }
}
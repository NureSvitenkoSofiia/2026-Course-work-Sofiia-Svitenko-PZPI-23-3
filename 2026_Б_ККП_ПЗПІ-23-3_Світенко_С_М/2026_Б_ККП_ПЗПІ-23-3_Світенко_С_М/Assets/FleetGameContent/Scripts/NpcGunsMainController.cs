using System.Collections.Generic;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class NpcGunsMainController : MonoBehaviour
    {
        private readonly List<GunController> _allGuns = new();

        [Header("Audio")]
        [SerializeField] private AudioSource gunAudio;

        [Header("AI Targeting System")]
        [SerializeField] private float sensorRadius = 2000f;
        [SerializeField] private float maxFireRange = 1500f;
        [SerializeField] private float scanInterval = 0.5f;

        [Header("Aim & Error Settings")]
        [SerializeField] private float aimUpdateInterval = 0.5f;
        [SerializeField] private float accuracyErrorRadius = 20f;

        [Header("Humanization (Trigger Discipline)")]
        [SerializeField] private float minFireDelay = 1f;
        [SerializeField] private float maxFireDelay = 2f;

        public Transform CurrentTarget { get; private set; } 
        public Transform CurrentAimMarker { get; private set; } 
        
        private float _scanTimer;
        private float _aimTimer;
        private float _fireDelayTimer; 

        private bool _anyGunFiredSuccessfully;
        private bool _anyGunFailedToFire;
        private bool _canFire = true;

        private NpcFlightController _brain;

        #region Unity Lifecycle
        private void Start()
        {
            _brain = GetComponent<NpcFlightController>();
        }

        private void Update()
        {
            if (_fireDelayTimer > 0f)
            {
                _fireDelayTimer -= Time.deltaTime;
            }

            HandleRadarScan();

            if (CurrentTarget != null)
            {
                if (!_canFire) return;

                UpdateAimMarker();

                if (CurrentAimMarker != null)
                {
                    foreach (var gun in _allGuns) gun.SetGunDirectionByTargetTransform(CurrentAimMarker);
                }

                TryFire();
            }
        }
        #endregion

        #region Public API
        public void RegisterGunToMainController(GunController newGun)
        {
            if (!_allGuns.Contains(newGun)) _allGuns.Add(newGun);
        }
        
        public void UnregisterGun(GunController gunController)
        {
            _allGuns.Remove(gunController);
        }

        public void SetFirePermission(bool canFire)
        {
            _canFire = canFire;
            
            if (!canFire && CurrentAimMarker != null)
            {
                foreach (var gun in _allGuns) gun.SetGunDirectionByTargetTransform(null);
            }
        }
        public void InitializeFromProfile(NpcProfile profile)
        {
            sensorRadius = profile.sensorRadius;
            maxFireRange = profile.maxFireRange;
            minFireDelay = profile.minFireDelay;
            maxFireDelay = profile.maxFireDelay;
        }

        public void SetMinFireRange(float min)
        {
            minFireDelay = min;
        }
        
        public void SetMaxFireRange(float max)
        {
            maxFireRange = max;
        }

        public void SetAccuracyErrorRadius(float radius)
        {
            accuracyErrorRadius = radius;
        }

        public void SetAimUpdateInterval(float updateInterval)
        {
            aimUpdateInterval = updateInterval;
        }
        #endregion

        #region AI Logic & Targeting
        private void HandleRadarScan()
        {
            if (CurrentTarget != null && Vector3.Distance(transform.position, CurrentTarget.position) > sensorRadius)
            {
                CurrentTarget = null;
            }

            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = scanInterval;
                if (CurrentTarget == null) FindNearestEnemy();
            }
        }

        private void FindNearestEnemy()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, sensorRadius);
            float closestDistance = float.MaxValue;
            Transform bestTarget = null;

            foreach (var hit in hits)
            {
                if (hit.transform.root == transform.root) continue;

                Health targetHealth = hit.GetComponentInParent<Health>();
                if (targetHealth != null && targetHealth.GetCorpusHealth() > 0)
                {
                    float dist = Vector3.Distance(transform.position, targetHealth.transform.position);
                    if (dist < closestDistance)
                    {
                        closestDistance = dist;
                        bestTarget = targetHealth.transform; 
                    }
                }
            }

            CurrentTarget = bestTarget;
        }

        private void UpdateAimMarker()
        {
            _aimTimer -= Time.deltaTime;
            
            if (_aimTimer <= 0f)
            {
                _aimTimer = aimUpdateInterval;

                Vector3 targetPos = CurrentTarget.position;
                Vector3 randomOffset = Random.insideUnitSphere * accuracyErrorRadius;
                Vector3 aimPosition = targetPos + randomOffset;

                if (CurrentAimMarker == null)
                {
                    CurrentAimMarker = new GameObject("NpcAimMarker").transform;
                    CurrentAimMarker.SetParent(transform); 
                }
                
                CurrentAimMarker.position = aimPosition;
            }
        }
        #endregion

        #region Firing Mechanics
        private void TryFire()
        {
            if (_brain == null || CurrentAimMarker == null || _fireDelayTimer > 0f) return;

            float distanceToTarget = Vector3.Distance(transform.position, CurrentTarget.position);
            Vector3 dirToMarker = (CurrentAimMarker.position - transform.position).normalized;

            // === ТЕПЕРЬ СПРАШИВАЕМ ПИЛОТА, ГОТОВ ЛИ ОН (Учитывает Combat Orientation) ===
            if (distanceToTarget <= maxFireRange && _brain.IsTargetInFireZone(dirToMarker))
            {
                InitiateFireOfAllGuns();
            }
        }

        private void InitiateFireOfAllGuns()
        {
            _anyGunFiredSuccessfully = false;
            _anyGunFailedToFire = false;

            foreach (var controller in _allGuns)
            {
                controller.InitiateFire(); 
            }

            if (_anyGunFiredSuccessfully)
            {
                _brain.Feedback_GunsFiredSuccessfully();
                if (gunAudio != null && !gunAudio.isPlaying) gunAudio.Play();

                _fireDelayTimer = Random.Range(minFireDelay, maxFireDelay);
            }
            else if (_anyGunFailedToFire)
            {
                _brain.Feedback_GunsFailedToFire();
            }
        }

        public void OnFireSuccess() => _anyGunFiredSuccessfully = true;
        public void OnFireFail() => _anyGunFailedToFire = true;
        #endregion

        #region Gizmos
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || CurrentTarget == null || CurrentAimMarker == null || !_canFire) return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(CurrentAimMarker.position, 5f);
            Gizmos.DrawLine(transform.position, CurrentAimMarker.position);
        }
        #endregion
    }
}
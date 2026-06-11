using System;
using FleetGameContent.VFX;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    /// <summary>
    /// Технический паспорт орудия для передачи в систему ИИ
    /// </summary>
    [System.Serializable]
    public struct GunSpecs
    {
        public float projectileSpeed;
        public float fireCooldown;
        public float maxRange; // Вычисляется из времени жизни снаряда
    }

    /// <summary>
    /// Контроллер отдельной пушки. Отвечает за наведение, стрельбу префабами и анимации.
    /// Строго соблюдает локальные конструктивные ограничения и возвращается в дефолт при их нарушении.
    /// </summary>
    public class GunController : MonoBehaviour
    {
        private GunsMainController _mainController;
        private NpcGunsMainController _npcMainController;

        [Header("Aiming Transforms")]
        [SerializeField] private Transform gunBase; 
        [SerializeField] private Transform gun; 

        [Header("Rotation Limits")]
        [SerializeField] private float minBaseLocalYRotation = -90f; 
        [SerializeField] private float maxBaseLocalYRotation = 90f;
        [SerializeField] private float minGunLocalXRotation = -10f; 
        [SerializeField] private float maxGunLocalXRotation = 45f;

        [Header("Rotation Speeds")]
        [SerializeField] private float baseRotationSpeed = 60f; 
        [SerializeField] private float gunRotationSpeed = 60f;

        [Header("VFX")]
        [SerializeField] private GunFlashAnimator[] animators;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private Transform[] firePoints;
        [SerializeField] private GameObject hitEffectPrefab;
        
        [Header("Combat data")]
        [SerializeField] private float fireCooldown = 0.5f; 
        [SerializeField] private int projectileDamage = 50;
        [SerializeField] private float projectileSpeed = 300f;
        [SerializeField] private float impactForce = 500f;  
        
        [Header("Keep clear if you use it on ship or any object without parent")]
        [SerializeField] private Transform gunOwnerRoot; 
        
        private bool _availableToHit;
        private float _nextFireTime; 

        // Запоминаем исходные оси, чтобы не сломать импортированную 3D-модель
        private float _baseStartX, _baseStartZ;
        private float _gunStartY, _gunStartZ;
        
        private void Start()
        {
            _mainController = GetComponentInParent<GunsMainController>();
            
            if (_mainController != null) _mainController.RegisterGunToMainController(this);
            else
            {
                _npcMainController = GetComponentInParent<NpcGunsMainController>();
                if (_npcMainController != null) _npcMainController.RegisterGunToMainController(this);
            }

            if (gunOwnerRoot == null) gunOwnerRoot = transform.root;

            // Фиксируем исходные статические оси вращения
            if (gunBase != null)
            {
                _baseStartX = gunBase.localEulerAngles.x;
                _baseStartZ = gunBase.localEulerAngles.z;
            }
            if (gun != null)
            {
                _gunStartY = gun.localEulerAngles.y;
                _gunStartZ = gun.localEulerAngles.z;
            }
        }

        /// <summary>
        /// Выдача технического паспорта пушки
        /// </summary>
        public GunSpecs GetGunSpecs()
        {
            return new GunSpecs
            {
                projectileSpeed = projectileSpeed,
                fireCooldown = fireCooldown,
                // Снаряд уничтожается через 4 секунды (Destroy(gameObject, 4f)). 
                // Дальность = Скорость * Время
                maxRange = projectileSpeed * 4f 
            };
        }

        public void InitiateFire()
        {
            if (Time.time < _nextFireTime)
            {
                if (_mainController != null) _mainController.OnFireFail();
                else if (_npcMainController != null) _npcMainController.OnFireFail();
                return;
            }

            if (!_availableToHit)
            {
                if (_mainController != null) _mainController.OnFireFail();
                else if (_npcMainController != null) _npcMainController.OnFireFail();
                return;
            }
            
            _nextFireTime = Time.time + fireCooldown;
            
            foreach (var animator in animators)
                animator.AnimateFire();
            
            if (projectilePrefab != null && firePoints.Length > 0)
            {
                foreach (var firePoint in firePoints)
                {
                    GameObject bullet = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);
                    
                    if (!bullet.TryGetComponent(out LaserProjectile proj))
                    {
                        proj = bullet.AddComponent<LaserProjectile>();
                    }
                    
                    proj.Setup(projectileSpeed, impactForce, projectileDamage, hitEffectPrefab, gunOwnerRoot);
                }
            }
            
            if (_mainController != null) _mainController.OnFireSuccess();
            else if (_npcMainController != null) _npcMainController.OnFireSuccess();
        }

        public void SetGunDirectionByTargetTransform(Transform targetTransform)
        {
            if (targetTransform == null)
            {
                AimToDefault();
                return;
            }
            
            Vector3 directionToTarget = targetTransform.position - gunBase.position;
            AimInDirection(directionToTarget);
        }

        private void AimInDirection(Vector3 targetDirection)
        {
            if (targetDirection == Vector3.zero) 
            {
                AimToDefault();
                return;
            }

            bool isBaseInBounds = false;
            bool isGunInBounds = false;
            float goalY = 0f;
            float goalX = 0f;

            if (gunBase != null && gunBase.parent != null)
            {
                Vector3 localDirBase = gunBase.parent.InverseTransformDirection(targetDirection);
                float targetY = Mathf.Atan2(localDirBase.x, localDirBase.z) * Mathf.Rad2Deg;

                if (targetY >= minBaseLocalYRotation && targetY <= maxBaseLocalYRotation)
                {
                    isBaseInBounds = true;
                    goalY = targetY;
                }
            }

            if (gun != null && gun.parent != null)
            {
                Vector3 localDirGun = gun.parent.InverseTransformDirection(targetDirection);
                float horizontalDist = new Vector2(localDirGun.x, localDirGun.z).magnitude;
                float targetX = Mathf.Atan2(-localDirGun.y, horizontalDist) * Mathf.Rad2Deg;

                if (targetX >= minGunLocalXRotation && targetX <= maxGunLocalXRotation)
                {
                    isGunInBounds = true;
                    goalX = targetX;
                }
            }

            if (isBaseInBounds && isGunInBounds)
            {
                ApplyRotations(goalY, goalX);
                
                Quaternion targetBaseRot = Quaternion.Euler(_baseStartX, goalY, _baseStartZ);
                Quaternion targetGunRot = Quaternion.Euler(goalX, _gunStartY, _gunStartZ);
                
                float angleBaseDiff = Quaternion.Angle(gunBase.localRotation, targetBaseRot);
                float angleGunDiff = Quaternion.Angle(gun.localRotation, targetGunRot);

                _availableToHit = (angleBaseDiff <= 1f && angleGunDiff <= 1f);
            }
            else
            {
                AimToDefault();
            }
        }

        private void AimToDefault()
        {
            _availableToHit = false;
            ApplyRotations(Avg(minBaseLocalYRotation, maxBaseLocalYRotation), 0);
        }

        private float Avg(float min, float max)
        {
            return (min + max) / 2f;
        }

        private void ApplyRotations(float targetY, float targetX)
        {
            if (gunBase != null)
            {
                Quaternion targetBaseRot = Quaternion.Euler(_baseStartX, targetY, _baseStartZ);
                gunBase.localRotation = Quaternion.RotateTowards(gunBase.localRotation, targetBaseRot, baseRotationSpeed * Time.deltaTime);
            }

            if (gun != null)
            {
                Quaternion targetGunRot = Quaternion.Euler(targetX, _gunStartY, _gunStartZ);
                gun.localRotation = Quaternion.RotateTowards(gun.localRotation, targetGunRot, gunRotationSpeed * Time.deltaTime);
            }
        }
        
        private void OnDestroy()
        {
            if (_mainController != null) _mainController.UnregisterGun(this);
            else if (_npcMainController != null) _npcMainController.UnregisterGun(this);
        }
    }

    public class LaserProjectile : MonoBehaviour
    {
        private float _speed;
        private float _impactForce;
        private int _damage; 
        private GameObject _hitEffectPrefab;
        private Transform _shooterRoot;

        public void Setup(float speed, float impactForce, int damage, GameObject hitEffectPrefab, Transform shooterRoot)
        {
            _speed = speed;
            _impactForce = impactForce;
            _damage = damage;
            _hitEffectPrefab = hitEffectPrefab;
            _shooterRoot = shooterRoot;

            Destroy(gameObject, 4f);
        }

        private void Update()
        {
            float moveDistance = _speed * Time.deltaTime;

            RaycastHit[] hits = Physics.RaycastAll(transform.position, transform.forward, moveDistance);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            bool hitSomething = false;

            foreach (var hit in hits)
            {
                if (hit.collider.isTrigger) continue;
                if (hit.transform.root == _shooterRoot) continue;

                hitSomething = true;

                Health targetHealth = hit.collider.GetComponentInParent<Health>();
                if (targetHealth != null)
                {
                    targetHealth.TakeCombatDamage(_damage);
                }
                
                LootHealth targetLootHealth = hit.collider.GetComponentInParent<LootHealth>();
                if (targetLootHealth != null)
                {
                    targetLootHealth.TakeDamage(_damage);
                }

                Rigidbody targetRb = hit.collider.GetComponentInParent<Rigidbody>(); 
                if (targetRb != null)
                {
                    targetRb.AddForceAtPosition(transform.forward * _impactForce, hit.point, ForceMode.Impulse);
                }
                
                Destroy(gameObject);

                if (_hitEffectPrefab != null)
                {
                    GameObject impactGo = Instantiate(_hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                    Destroy(impactGo, 2f); 
                }

                break; 
            }

            if (!hitSomething)
            {
                transform.Translate(Vector3.forward * moveDistance);
            }
        }
    }
}
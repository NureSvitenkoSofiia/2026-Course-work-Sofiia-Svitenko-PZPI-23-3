using System.Collections.Generic;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    public enum NpcBehaviorMode { Roaming, PvP} 

    [RequireComponent(typeof(Rigidbody), typeof(Health))]
    public class NpcFlightController : MonoBehaviour
    {
        [Header("Role & Combat")]
        [SerializeField] private NpcBehaviorMode baseMode = NpcBehaviorMode.Roaming;
        [SerializeField] private float optimalCombatDistance = 200f;
        
        // === НОВЫЕ НАСТРОЙКИ ДЛЯ БОРТОВЫХ ПУШЕК ===
        [Tooltip("Какой стороной поворачиваться к врагу? 0 - носом, 90 - правым бортом, -90 - левым бортом.")]
        [SerializeField] private float combatOrientationAngle = 0f;
        [SerializeField] private float fireAngleTolerance = 15f; 
        
        [SerializeField] private float panicHealthThreshold = 0.3f;
        
        [Header("Navigation Rules")]
        [SerializeField] private float waypointReachRadius = 50f;
        [SerializeField] private float waypointTimeout = 20f;
        [SerializeField] private float grindTimeout = 3f;

        [Header("Kinematic Predictive Radar")]
        [SerializeField] private float predictionTime = 3f;
        [SerializeField] private int predictionSteps = 15;
        [SerializeField] private float shipRadius = 15f;

        private EngineController _thisEngine;
        private EngineSpecs _engineSpecs; 
        private Rigidbody _rigidbody;
        private Health _health;
        private NpcGunsMainController _gunsController;

        private float _virtualHorizontal, _virtualVertical, _virtualThrust;
        private Vector3 _currentTargetPoint;
        private bool _isPhysicallyGrinding; 
        private float _waypointTimer; 
        private float _grindTimer; 
        
        private readonly Vector2[] _escapeManeuvers = {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
            new(1, 1), new(-1, 1), new(1, -1), new(-1, -1)  
        };

        private List<Vector3> _debugBestTrajectory = new();
        private readonly List<List<Vector3>> _debugFailedTrajectories = new();
        private Vector3 _debugTargetDirection;

        private struct ManeuverResult
        {
            public float SurvivalTime;
            public List<Vector3> Trajectory;
        }

        #region Unity Lifecycle
        private void Start()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _health = GetComponent<Health>();
            _gunsController = GetComponent<NpcGunsMainController>();

            _rigidbody.linearDamping = 0f;
            _rigidbody.angularDamping = 0f;
            _rigidbody.useGravity = false;
        }

        private void Update()
        {
            if (_thisEngine == null) return;

            UpdateTargetPoint();
            ExecuteFlight();
            
            _virtualThrust = Mathf.Clamp01(_virtualThrust);
            _virtualHorizontal = Mathf.Clamp(_virtualHorizontal, -1f, 1f);
            _virtualVertical = Mathf.Clamp(_virtualVertical, -1f, 1f);
            
            _thisEngine.ApplyInputToAnEngine(_virtualHorizontal, _virtualVertical, _virtualThrust);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (collision.transform.root != transform.root) _isPhysicallyGrinding = true;
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision.transform.root != transform.root) _isPhysicallyGrinding = false;
        }
        #endregion

        #region Public API 
        public void SetBehaviorMode(NpcBehaviorMode mode)
        {
            baseMode = mode;
        }
        public void RegisterEngine(EngineController engine)
        {
            _thisEngine = engine;
            engine.RegisterParentShip(GetComponent<Rigidbody>(), transform);
            _engineSpecs = engine.GetEngineSpecs();
            PickNewRoamingWaypoint();
        }

        // === НОВЫЙ МЕТОД: Проверяет, смотрит ли рабочий борт на цель ===
        public bool IsTargetInFireZone(Vector3 dirToTarget)
        {
            // Получаем вектор того борта (или носа), которым мы хотим стрелять
            Vector3 fireAxis = Quaternion.AngleAxis(combatOrientationAngle, transform.up) * transform.forward;
            // Проверяем угол между этим бортом и направлением на врага
            return Vector3.Angle(fireAxis, dirToTarget) <= fireAngleTolerance;
        }
        
        public void Feedback_TargetHit() { }
        public void Feedback_GunsFiredSuccessfully() { }
        public void Feedback_GunsFailedToFire() { }
        public void Feedback_TookDamage(int damage) { }
        public void InitializeFromProfile(NpcProfile profile)
        {
            baseMode = profile.behaviorMode;
            optimalCombatDistance = profile.optimalCombatDistance;
            combatOrientationAngle = profile.combatOrientationAngle;
            fireAngleTolerance = profile.fireAngleTolerance;
            panicHealthThreshold = profile.panicHealthThreshold;
        }
        #endregion

        #region AI Logic & Pathfinding
        private void UpdateTargetPoint()
        {
            float currentTotalHealth = _health.GetCorpusHealth() + _health.GetShieldHealth();
            float absoluteMaxHealth = _health.GetMaxHealth();
            float healthPercent = absoluteMaxHealth > 0 ? currentTotalHealth / absoluteMaxHealth : 0f;

            if (healthPercent > 0.01f && healthPercent <= panicHealthThreshold)
            {
                if (_gunsController != null) _gunsController.SetFirePermission(false);
        
                _waypointTimer += Time.deltaTime;
                _grindTimer = _isPhysicallyGrinding ? _grindTimer + Time.deltaTime : 0f;

                if (Vector3.Distance(transform.position, _currentTargetPoint) < waypointReachRadius || _waypointTimer > 10f || _grindTimer > grindTimeout)
                {
                    PickNewRoamingWaypoint();
                }
                return; 
            }

            if (baseMode == NpcBehaviorMode.PvP && _gunsController != null && _gunsController.CurrentTarget != null)
            {
                if (_gunsController.CurrentAimMarker != null)
                {
                    _currentTargetPoint = _gunsController.CurrentAimMarker.position;
                }
                else
                {
                    _currentTargetPoint = _gunsController.CurrentTarget.position;
                }

                _gunsController.SetFirePermission(true); 
            }
            else 
            {
                if (_gunsController != null) _gunsController.SetFirePermission(false);

                _waypointTimer += Time.deltaTime;
                _grindTimer = _isPhysicallyGrinding ? _grindTimer + Time.deltaTime : 0f;
        
                if (Vector3.Distance(transform.position, _currentTargetPoint) < waypointReachRadius || 
                    _waypointTimer > waypointTimeout || 
                    _grindTimer > grindTimeout)
                {
                    PickNewRoamingWaypoint();
                }
            }
        }

        private void PickNewRoamingWaypoint()
        {
            bool foundValidPoint = false;
            
            for (int i = 0; i < 15; i++)
            {
                Vector3 randomDir = Random.onUnitSphere;
                
                if (Physics.Raycast(transform.position, randomDir, out RaycastHit hit, 1500f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.root == transform.root) continue;
                    if (hit.distance < shipRadius * 2f) continue; 
                    
                    float maxSafeDist = hit.distance - shipRadius; 
                    float actualDist = Random.Range(hit.distance * 0.3f, maxSafeDist);
                    
                    _currentTargetPoint = transform.position + randomDir * actualDist;
                    foundValidPoint = true;
                    break;
                }
                else
                {
                    _currentTargetPoint = transform.position + randomDir * Random.Range(100f, 300f);
                    foundValidPoint = true;
                    break;
                }
            }

            if (!foundValidPoint)
            {
                if (Physics.Raycast(transform.position, transform.forward, out RaycastHit fwdHit, 1500f, ~0, QueryTriggerInteraction.Ignore))
                {
                    _currentTargetPoint = transform.position + transform.forward * Mathf.Max(0f, fwdHit.distance - shipRadius);
                }
                else
                {
                    _currentTargetPoint = transform.position + transform.forward * 50f;
                }
            }

            _waypointTimer = 0f; 
            _grindTimer = 0f;
        }
        #endregion

        #region Flight Mechanics & Kinematics
        private void ExecuteFlight()
        {
            Vector3 idealTargetDir = (_currentTargetPoint - transform.position).normalized;
            
            float desiredThrust = 0.6f;

            if (baseMode == NpcBehaviorMode.PvP && _gunsController != null && _gunsController.CurrentTarget != null)
            {
                float distToTarget = Vector3.Distance(transform.position, _currentTargetPoint);
                desiredThrust = distToTarget < optimalCombatDistance ? 0f : 1f;

                // === УМНОЕ СБЛИЖЕНИЕ (Lerp) ===
                // Если мы очень далеко (2x дистанции), летим прямо.
                // Как только подлетаем ближе, плавно отворачиваем нос, чтобы подставить нужный борт.
                float approachFactor = Mathf.InverseLerp(optimalCombatDistance * 2f, optimalCombatDistance, distToTarget);
                float currentOffsetAngle = -combatOrientationAngle * approachFactor;
                
                idealTargetDir = Quaternion.AngleAxis(currentOffsetAngle, transform.up) * idealTargetDir;
            }

            _debugTargetDirection = idealTargetDir;
            Vector3 localTargetDir = transform.InverseTransformDirection(idealTargetDir);
            float targetH = Mathf.Clamp(localTargetDir.x * 2.5f, -1f, 1f); 
            float targetV = Mathf.Clamp(-localTargetDir.y * 2.5f, -1f, 1f);

            _debugFailedTrajectories.Clear();

            ManeuverResult mainManeuver = SimulateManeuver(new Vector2(targetH, targetV), desiredThrust);

            if (mainManeuver.SurvivalTime < 1.5f || _isPhysicallyGrinding)
            {
                float bestScore = -float.MaxValue;
                Vector2 bestInputs = new Vector2(targetH, targetV);
                _debugBestTrajectory = mainManeuver.Trajectory;

                foreach (Vector2 escapeInput in _escapeManeuvers)
                {
                    float testThrust = 0.4f; 
                    ManeuverResult testManeuver = SimulateManeuver(escapeInput, testThrust);

                    Vector3 trajectoryEndDir = (testManeuver.Trajectory[testManeuver.Trajectory.Count - 1] - transform.position).normalized;
                    float score = (testManeuver.SurvivalTime * 10f) + Vector3.Dot(trajectoryEndDir, idealTargetDir); 

                    if (score > bestScore)
                    {
                        if (bestScore > -100f) _debugFailedTrajectories.Add(_debugBestTrajectory); 
                        bestScore = score;
                        bestInputs = escapeInput;
                        _debugBestTrajectory = testManeuver.Trajectory;
                        desiredThrust = testThrust;
                    }
                    else
                    {
                        _debugFailedTrajectories.Add(testManeuver.Trajectory);
                    }
                }

                if (_debugBestTrajectory.Count < predictionSteps / 2 || _isPhysicallyGrinding)
                {
                    desiredThrust = 0f; 
                    targetH = bestInputs.x * 5f; 
                    targetV = bestInputs.y * 5f;
                }
                else
                {
                    targetH = bestInputs.x * 2.5f; 
                    targetV = bestInputs.y * 2.5f;
                }
            }
            else
            {
                _debugBestTrajectory = mainManeuver.Trajectory;
            }

            _virtualHorizontal = targetH;
            _virtualVertical = targetV;
            _virtualThrust = desiredThrust;
        }

        private ManeuverResult SimulateManeuver(Vector2 inputHv, float testThrust)
        {
            ManeuverResult result = new ManeuverResult();
            result.Trajectory = new List<Vector3>(predictionSteps + 1);
            result.SurvivalTime = predictionTime; 

            Vector3 simPos = transform.position;
            Vector3 simVel = _rigidbody.linearVelocity;
            Quaternion simRot = transform.rotation;
            Vector3 simAngVel = _rigidbody.angularVelocity;

            float dt = predictionTime / predictionSteps;
            result.Trajectory.Add(simPos);

            for (int i = 1; i <= predictionSteps; i++)
            {
                Vector3 prevPos = simPos;

                Vector3 localTorque = new Vector3(inputHv.y * _engineSpecs.pitchTorque, inputHv.x * _engineSpecs.yawTorque, 0f);
                simAngVel = Vector3.Lerp(simAngVel, Vector3.zero, _engineSpecs.angularDamping * dt) + (simRot * localTorque) * dt;
                simRot = Quaternion.Euler(simAngVel * (dt * Mathf.Rad2Deg)) * simRot;

                simVel = Vector3.Lerp(simVel, Vector3.zero, _engineSpecs.linearDamping * dt) + simRot * Vector3.forward * (testThrust * _engineSpecs.thrustPower * dt);
                simPos += simVel * dt;
                
                result.Trajectory.Add(simPos);

                float stepDist = Vector3.Distance(prevPos, simPos);
                if (stepDist > 0.01f && Physics.SphereCast(prevPos, shipRadius * 0.8f, (simPos - prevPos).normalized, out RaycastHit hit, stepDist, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.root != transform.root) 
                    {
                        result.SurvivalTime = (i - 1) * dt; 
                        break; 
                    }
                }
            }

            return result;
        }
        #endregion

        #region Gizmos
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;

            Gizmos.color = new Color(1f, 0f, 0f, 0.4f); 
            foreach (var traj in _debugFailedTrajectories)
            {
                for (int i = 0; i < traj.Count - 1; i++) Gizmos.DrawLine(traj[i], traj[i + 1]);
            }

            if (_debugBestTrajectory != null && _debugBestTrajectory.Count > 1)
            {
                Gizmos.color = Color.yellow;
                for (int i = 0; i < _debugBestTrajectory.Count - 1; i++)
                {
                    Gizmos.DrawLine(_debugBestTrajectory[i], _debugBestTrajectory[i + 1]);
                    Gizmos.DrawSphere(_debugBestTrajectory[i], 1.5f); 
                }
            }

            Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
            Gizmos.DrawWireSphere(_currentTargetPoint, waypointReachRadius); 
            Gizmos.DrawLine(transform.position, transform.position + _debugTargetDirection * waypointReachRadius);

            if (_isPhysicallyGrinding)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawCube(transform.position + Vector3.up * 20f, Vector3.one * 5f);
            }
        }
        #endregion
    }
}
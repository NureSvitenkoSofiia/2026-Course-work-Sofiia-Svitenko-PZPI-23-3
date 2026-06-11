using FleetGameContent.VFX;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    // Технический паспорт двигателя для передачи в ИИ
    [System.Serializable]
    public struct EngineSpecs
    {
        public float thrustPower;
        public float pitchTorque;
        public float yawTorque;
        public float linearDamping;
        public float angularDamping;
    }

    public class EngineController : MonoBehaviour
    {
        [Header("Anim sets")] 
        [SerializeField] private float maxEngineModuleXAngle; 
        [SerializeField] private float minEngineModuleXAngle; 
        [SerializeField] private float engineRotationSpeed = 10f; 

        [Header("Refs")]
        [SerializeField] private Transform engineModule;
        [SerializeField] private FlameThrustController[] leftEngines;
        [SerializeField] private FlameThrustController[] rightEngines;

        [Header("Audio Settings")] 
        [SerializeField] private AudioSource engineAudio;
        [SerializeField] private float minPitch = 0.6f;
        [SerializeField] private float maxPitch = 1.5f;
        [SerializeField] private float minVolume = 0.05f;
        [SerializeField] private float maxVolume = 1.0f;
        [SerializeField] private float audioSmoothSpeed = 4f;
        [SerializeField] private float rotationAudioFactor = 0.5f;

        [Header("Physics Settings (Mass Independent)")] 
        [SerializeField] private float thrustPower = 20f; 
        [SerializeField] private float pitchTorque = 15f;  
        [SerializeField] private float yawTorque = 15f;    

        [Header("Damping Settings")] 
        [SerializeField] private float linearDamping = 3f;   
        [SerializeField] private float angularDamping = 5f;
        
        private Rigidbody _parentRigidBody;
        private float _yokeInputHorizontal, _yokeInputVertical, _thrustInput;
        private Transform _parentShipTransform;

        private void Start()
        {
            FlightController playerController = GetComponentInParent<FlightController>();
            if (playerController != null)
            {
                playerController.RegisterEngine(this);
            }
            else
            {
                NpcFlightController npcController = GetComponentInParent<NpcFlightController>();
                if (npcController != null)
                {
                    npcController.RegisterEngine(this);
                }
            }
    
            if (engineAudio != null)
            {
                engineAudio.loop = true;
                if (!engineAudio.isPlaying) engineAudio.Play();
            }
        }

        public void RegisterParentShip(Rigidbody rig, Transform parentShipTransform)
        {
            _parentRigidBody = rig;
            _parentShipTransform = parentShipTransform;
        }

        // Выдача технического паспорта
        public EngineSpecs GetEngineSpecs()
        {
            return new EngineSpecs
            {
                thrustPower = thrustPower,
                pitchTorque = pitchTorque,
                yawTorque = yawTorque,
                linearDamping = linearDamping,
                angularDamping = angularDamping
            };
        }

        public void ApplyInputToAnEngine(float yokeInputHorizontal, float yokeInputVertical, float thrustInput)
        {
            _yokeInputHorizontal = yokeInputHorizontal;
            _yokeInputVertical = yokeInputVertical;
            _thrustInput = thrustInput;
        }
        
        private void Update()
        {
            AnimateFlames();
            UpdateAudio();
        }

        private void FixedUpdate()
        {
            ApplyInputToARigidbody();
            StabilizeRotation(); 
        }

        private void ApplyInputToARigidbody()
        {
            if (_parentRigidBody == null) return;

            _parentRigidBody.linearVelocity = Vector3.Lerp(_parentRigidBody.linearVelocity, Vector3.zero, linearDamping * Time.fixedDeltaTime);
            _parentRigidBody.angularVelocity = Vector3.Lerp(_parentRigidBody.angularVelocity, Vector3.zero, angularDamping * Time.fixedDeltaTime);

            Vector3 forwardForce = Vector3.forward * (_thrustInput * thrustPower);
            _parentRigidBody.AddRelativeForce(forwardForce, ForceMode.Acceleration);

            float pitch = _yokeInputVertical * pitchTorque; 
            float yaw = _yokeInputHorizontal * yawTorque;

            Vector3 rotationTorque = new Vector3(pitch, yaw, 0f);
            _parentRigidBody.AddRelativeTorque(rotationTorque, ForceMode.Acceleration);
        }

        private void StabilizeRotation()
        {
            if (_parentShipTransform == null) return;
            
            Vector3 currentEuler = _parentRigidBody.rotation.eulerAngles;
            
            float pitchAngle = currentEuler.x;
            if (pitchAngle > 180f) pitchAngle -= 360f;
            pitchAngle = Mathf.Clamp(pitchAngle, -80f, 80f);

            Quaternion targetRotation = Quaternion.Euler(pitchAngle, currentEuler.y, 0f);
            _parentRigidBody.MoveRotation(targetRotation);

            Vector3 localAngularVelocity = _parentShipTransform.InverseTransformDirection(_parentRigidBody.angularVelocity);
            localAngularVelocity.z = 0f;
            _parentRigidBody.angularVelocity = _parentShipTransform.TransformDirection(localAngularVelocity);
        }

        private void AnimateFlames()
        {
            float horizontalInfluence = 0.5f;
            float leftFlamesIntensity = _thrustInput - (_yokeInputHorizontal < 0 ? -_yokeInputHorizontal : 0) * horizontalInfluence;
            float rightFlamesIntensity = _thrustInput - (_yokeInputHorizontal > 0 ? _yokeInputHorizontal : 0) * horizontalInfluence;

            foreach (var e in leftEngines) e.thrustLevel = leftFlamesIntensity;
            foreach (var e in rightEngines) e.thrustLevel = rightFlamesIntensity;
            
            if (engineModule != null)
            {
                float targetAngleX = Mathf.Lerp(minEngineModuleXAngle, maxEngineModuleXAngle, ((-_yokeInputVertical) + 1f) / 2f);
                engineModule.localRotation = Quaternion.Lerp(engineModule.localRotation, Quaternion.Euler(targetAngleX, 0, 0), engineRotationSpeed * Time.deltaTime);
            }
        }

        private void UpdateAudio()
        {
            if (engineAudio == null || _parentRigidBody == null) return;

            float rotationIntensity = Mathf.Clamp01(_parentRigidBody.angularVelocity.magnitude * rotationAudioFactor);
            float combinedIntensity = Mathf.Clamp01(Mathf.Max(_thrustInput, rotationIntensity));

            float targetPitch = Mathf.Lerp(minPitch, maxPitch, combinedIntensity);
            float targetVolume = Mathf.Lerp(minVolume, maxVolume, combinedIntensity);

            engineAudio.pitch = Mathf.Lerp(engineAudio.pitch, targetPitch, Time.deltaTime * audioSmoothSpeed);
            engineAudio.volume = Mathf.Lerp(engineAudio.volume, targetVolume, Time.deltaTime * audioSmoothSpeed);
        }
    }
}
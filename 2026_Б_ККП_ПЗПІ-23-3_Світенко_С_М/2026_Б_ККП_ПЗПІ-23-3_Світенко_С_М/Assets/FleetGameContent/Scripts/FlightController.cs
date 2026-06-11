using UnityEngine;
using UnityEngine.UI;

namespace FleetGameContent.Scripts
{
    public class FlightController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private Joystick yokeInput;
        [SerializeField] private Slider thrustInput;

        private EngineController _thisEngine;
        private Rigidbody _rigidbody;

        private void Start()
        {
            _rigidbody = GetComponent<Rigidbody>();
            
            _rigidbody.linearDamping = 0f;
            _rigidbody.angularDamping = 0f;
            _rigidbody.useGravity = false; 
        }

        public void RegisterEngine(EngineController engine)
        {
            _thisEngine = engine;
            engine.RegisterParentShip(GetComponent<Rigidbody>(), transform);
        }

        private void Update()
        {
            if (_thisEngine != null)
            {
                _thisEngine.ApplyInputToAnEngine(yokeInput.Horizontal, yokeInput.Vertical, thrustInput.value);
            }
        }
    }
}
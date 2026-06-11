using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class ShieldGeneratorController : MonoBehaviour
    {
        [SerializeField] private int maxShieldValue;
        [SerializeField] private int shieldRegenRate;
        [SerializeField] private float rotateAnim;

        private Health _thisShipHealth;

        private void Start()
        {
            _thisShipHealth = GetComponentInParent<Health>();
            _thisShipHealth.RegisterNewShieldData(maxShieldValue, shieldRegenRate);
        }

        private void FixedUpdate()
        {
            transform.Rotate(0, rotateAnim, 0);
        }
    }
}

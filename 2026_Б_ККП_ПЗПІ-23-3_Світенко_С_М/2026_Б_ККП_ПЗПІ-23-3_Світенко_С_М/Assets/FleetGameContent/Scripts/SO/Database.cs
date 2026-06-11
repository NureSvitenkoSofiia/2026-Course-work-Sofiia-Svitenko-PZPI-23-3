using System.Linq;
using UnityEngine;

namespace FleetGameContent.Scripts.SO
{
    [CreateAssetMenu(fileName = "Database", menuName = "Fleet data/Database")]
    public class Database : ScriptableObject
    {
        [field: SerializeField] public ShipPerformance[] Ships { get; private set; }
        [field: SerializeField] public EnginePerformance[] Engines { get; private set; }
        [field: SerializeField] public GunPerformance[] Guns { get; private set; }
        [field: SerializeField] public ShieldPerformance[] Shields { get; private set; }

        public EnginePerformance[] GetAllCompatibleEnginesByShip(ShipPerformance ship)
        {
            return Engines.Where(engine => engine.CompatibleShips.Contains(ship)).ToArray();
        }
        
        public GunPerformance[] GetAllCompatibleGunsByShip(ShipPerformance ship)
        {
            return Guns.Where(gun => gun.CompatibleShips.Contains(ship)).ToArray();
        }
        
        public ShieldPerformance[] GetAllCompatibleShieldsByShip(ShipPerformance ship)
        {
            return Shields.Where(shield => shield.CompatibleShips.Contains(ship)).ToArray();
        }
    }
}
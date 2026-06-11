using System.Linq;
using FleetGameContent.Scripts.SO;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class UniversalShipLoader : MonoBehaviour
    {
        [SerializeField] private Database database;

        public Transform SpawnedShip { get; private set; } 

        private void Awake()
        {
            if (database == null) return;

            ShipConfigData config = ShipConfigManager.LoadConfig();

            int savedShipId = 0;
            if (config != null)
            {
                savedShipId = config.shipId;
            }
            else if (database.Ships.Length > 0)
            {
                savedShipId = database.Ships[0].Id;
            }

            var shipData = database.Ships.FirstOrDefault(s => s.Id == savedShipId);

            if (shipData == null || shipData.PrefabReference == null)
            {
                Debug.LogWarning($"Ship with ID {savedShipId} not found in database or has no prefab.");
                return;
            }

            GameObject shipInstance = Instantiate(shipData.PrefabReference, transform.position, transform.rotation);

            // === СОХРАНЯЕМ ССЫЛКУ НА СОЗДАННЫЙ КОРАБЛЬ ===
            SpawnedShip = shipInstance.transform;

            ModuleLoader moduleLoader = shipInstance.GetComponent<ModuleLoader>();

            if (moduleLoader != null)
            {
                moduleLoader.LoadModulesFromSavedConfiguration();
            }
            else
            {
                Debug.LogWarning($"ModuleLoader is missing on the ship prefab: {shipData.Name}");
            }
        }
    }
}
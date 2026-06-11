using System.Linq;
using FleetGameContent.Scripts.SO;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class ModuleLoader : MonoBehaviour
    {
        [Header("Data References")]
        [SerializeField] private Database database;
        [SerializeField] private ShipPerformance currentShip; // Нужен для проверки совместимости

        [Header("Module slots")]
        [SerializeField] private Transform[] allGunSlots; 
        [SerializeField] private Transform engineSlot;
        [SerializeField] private Transform shieldSlot;

        // === ГРУЗИТ КОНФИГ ИГРОКА ИЗ СОХРАНЕНИЙ ===
        public void LoadModulesFromSavedConfiguration()
        {
            ShipConfigData config = ShipConfigManager.LoadConfig();
    
            if (config == null) 
            {
                Debug.LogWarning("No ship configuration found. You can load scene \"Home\" and select new configuration.");
                return;
            }

            var engineData = config.installedModules.FirstOrDefault(m => m.slotType == "Engine");
            if (engineData != null && engineData.moduleIds.Length > 0)
            {
                LoadEngineById(engineData.moduleIds[0]);
            }

            var gunData = config.installedModules.FirstOrDefault(m => m.slotType == "Guns");
            if (gunData != null && gunData.moduleIds.Length > 0)
            {
                LoadGunsById(gunData.moduleIds[0]); 
            }
            
            var shieldData = config.installedModules.FirstOrDefault(m => m.slotType == "Shields");
            if (shieldData != null && shieldData.moduleIds.Length > 0)
            {
                LoadShieldById(shieldData.moduleIds[0]); 
            }
        }

        // === НОВЫЙ МЕТОД: ГРУЗИТ РАНДОМНУЮ СОВМЕСТИМУЮ СБОРКУ (ДЛЯ NPC) ===
        public void LoadRandomCompatibleModules()
        {
            if (database == null || currentShip == null)
            {
                Debug.LogWarning("[ModuleLoader] Database or currentShip is missing. Cannot load random modules.");
                return;
            }

            // 1. Случайный двигатель
            var compatibleEngines = database.GetAllCompatibleEnginesByShip(currentShip);
            if (compatibleEngines.Length > 0)
            {
                int randomIndex = Random.Range(0, compatibleEngines.Length);
                LoadEngineById(compatibleEngines[randomIndex].Id);
            }

            // 2. Случайные пушки
            var compatibleGuns = database.GetAllCompatibleGunsByShip(currentShip);
            if (compatibleGuns.Length > 0)
            {
                int randomIndex = Random.Range(0, compatibleGuns.Length);
                LoadGunsById(compatibleGuns[randomIndex].Id);
            }

            // 3. Случайный щит
            var compatibleShields = database.GetAllCompatibleShieldsByShip(currentShip);
            if (compatibleShields.Length > 0)
            {
                int randomIndex = Random.Range(0, compatibleShields.Length);
                LoadShieldById(compatibleShields[randomIndex].Id);
            }
        }

        // =======================================================

        public void LoadEngineById(int id)
        {
            if (database == null) return;

            var engineData = database.Engines.FirstOrDefault(e => e.Id == id);
            
            if (engineData == null)
            {
                Debug.LogWarning($"Engine with ID {id} not found in database.");
                return;
            }

            if (currentShip != null && !engineData.CompatibleShips.Contains(currentShip))
            {
                Debug.LogWarning($"Engine {engineData.Name} is not compatible with {currentShip.Name}.");
                return;
            }

            ClearSlot(engineSlot);
            InstantiateModule(engineData.PrefabReference, engineSlot);
        }

        public void LoadGunsById(int id)
        {
            if (database == null) return;

            var gunData = database.Guns.FirstOrDefault(g => g.Id == id);
            
            if (gunData == null)
            {
                Debug.LogWarning($"Gun with ID {id} not found in database.");
                return;
            }

            if (currentShip != null && !gunData.CompatibleShips.Contains(currentShip))
            {
                Debug.LogWarning($"Gun {gunData.Name} is not compatible with {currentShip.Name}.");
                return;
            }

            foreach (var slot in allGunSlots)
            {
                ClearSlot(slot);
                InstantiateModule(gunData.PrefabReference, slot);
            }
        }
        
        public void LoadShieldById(int id)
        {
            if (database == null) return;

            var shieldData = database.Shields.FirstOrDefault(s => s.Id == id);
            
            if (shieldData == null)
            {
                Debug.LogWarning($"Shield with ID {id} not found in database.");
                return;
            }

            if (currentShip != null && !shieldData.CompatibleShips.Contains(currentShip))
            {
                Debug.LogWarning($"Shield {shieldData.Name} is not compatible with {currentShip.Name}.");
                return;
            }

            ClearSlot(shieldSlot);
            InstantiateModule(shieldData.PrefabReference, shieldSlot);
        }
        
        private void InstantiateModule(GameObject prefab, Transform parentSlot)
        {
            if (prefab == null) return;
            
            GameObject instance = Instantiate(prefab, parentSlot);
            
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
        }

        private void ClearSlot(Transform slot)
        {
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                GameObject child = slot.GetChild(i).gameObject;
                
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }
    }
}
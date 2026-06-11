using UnityEngine;

namespace FleetGameContent.Scripts
{
    /// <summary>
    /// Скрипт нужен, чтобы корабль правильно отображался в ангаре без игровых элементов
    /// </summary>
    public class PreviewModeAdapter : MonoBehaviour
    {
        [SerializeField] private GameObject[] objectToDestroyInPreviewMode;

        public void PrepareShipForPreview() //вызывать при загрузке корабля
        {
            foreach (var obj in objectToDestroyInPreviewMode)
            {
                if (obj != null) Destroy(obj);
            }
                
            // Безопасное удаление: проверяем, есть ли компонент, прежде чем убивать
            CheckAndPrepareAllModulesForPreview();
            
            if (TryGetComponent(out CollisionDamageHandler cdh)) Destroy(cdh);
            if (TryGetComponent(out Health h)) Destroy(h);
            if (TryGetComponent(out FlightController flight)) Destroy(flight);
            if (TryGetComponent(out GunsMainController guns)) Destroy(guns);
            if (TryGetComponent(out Rigidbody rb)) Destroy(rb);
        }

        public void CheckAndPrepareAllModulesForPreview() //вызывать при обновлении модулей на корабле
        {
            // Удаляем все звуки и визуальные эффекты
            DestroyComponentsInChildren<AudioSource>();
            DestroyComponentsInChildren<ParticleSystem>();
            DestroyComponentsInChildren<GunController>();
            DestroyComponentsInChildren<EngineController>();
            DestroyComponentsInChildren<ShieldGeneratorController>();
        }
        
        private void DestroyComponentsInChildren<T>() where T : Component
        {
            // Передаем true, чтобы найти компоненты даже на выключенных (inactive) объектах
            var components = GetComponentsInChildren<T>(true);
            
            foreach (var comp in components)
            {
                Destroy(comp);
            }
        }
    }
}
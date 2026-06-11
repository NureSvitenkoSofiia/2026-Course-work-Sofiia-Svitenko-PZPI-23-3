using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FleetGameContent.Scripts
{
    public class CargoStorage : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private string homeSceneName = "Home"; 
        [SerializeField] private int cargoStorageLimit; 
        
        [Header("UI")]
        [SerializeField] private Text cargoText;

        [Header("Debug")]
        [SerializeField] private int creditsAmount;

        private bool _isPlayer;
        private bool _isHomeScene;

        private void Awake()
        {
            _isPlayer = GetComponent<FlightController>() != null;
            _isHomeScene = SceneManager.GetActiveScene().name == homeSceneName;
        }

        private void Start()
        {
            if (!_isPlayer) return;

            if (_isHomeScene)
            {
                // Проверяем профиль. Перекачиваем кредиты ТОЛЬКО если в трюме реально что-то привезли.
                var profile = ShipConfigManager.LoadProfile();
                if (profile.cargoCredits > 0)
                {
                    ShipConfigManager.SecureCargoCredits();
                    Debug.Log("[CargoStorage] Успешное возвращение! Кредиты переведены на основной счет.");
                    
                    FindFirstObjectByType<MenuMainController>()?.UpdateCreditsUI();
                }
                
                creditsAmount = 0; 
            }
            else
            {
                // Мы в рейде - загружаем трюм
                var profile = ShipConfigManager.LoadProfile();
                
                if (creditsAmount == 0)
                {
                    creditsAmount = profile.cargoCredits;
                }
            }

            UpdateUI();
        }

        private void OnDestroy()
        {
            // ВАЖНО: Мы сохраняем трюм при уничтожении ТОЛЬКО если мы в боевом вылете.
            // Это спасает от спама сохранениями при перелистывании кораблей в ангаре.
            if (_isPlayer && !_isHomeScene)
            {
                SaveCargoToProfile();
            }
        }

        public void PutCredits(int credits) 
        {
            if (credits <= 0) return;

            creditsAmount = Mathf.Min(creditsAmount + credits, cargoStorageLimit);
            UpdateUI();

            // Аналогично: сохраняем промежуточный результат только в рейде
            if (_isPlayer && !_isHomeScene)
            {
                SaveCargoToProfile();
            }
        }

        public void ClearCredits()
        {
            creditsAmount = 0;
            
            if (_isPlayer && !_isHomeScene)
            {
                SaveCargoToProfile();
            }
            
            UpdateUI();
        }
        
        public int GetCredits() 
        {
            return creditsAmount;
        }

        private void SaveCargoToProfile()
        {
            var profile = ShipConfigManager.LoadProfile();
            profile.cargoCredits = creditsAmount;
            ShipConfigManager.SaveProfile(profile);
        }

        private void UpdateUI()
        {
            if (cargoText != null)
            {
                cargoText.text = $"Cargo storage: <color=#FFE300>{creditsAmount} / {cargoStorageLimit}</color>";
            }
        }
        public void InitializeNpcLoot(int randomCredits)
        {
            if (!_isPlayer)
            {
                creditsAmount = randomCredits;
                UpdateUI();
            }
        }
    }
}
using System.Collections.Generic;
using System.Linq;
using FleetGameContent.Scripts.SO;
using UnityEngine;
using UnityEngine.UI;

namespace FleetGameContent.Scripts
{
    public enum MenuState
    {
        Settings,
        Ships,
        Modules,
        Engines,
        Guns,
        Shields
    }

    public class MenuMainController : MonoBehaviour
    {
        [Header("LoadSettings")]
        [SerializeField] private Database db;
        [SerializeField] private Transform shipPreviewParent;
        
        [Header("Camera settings")]
        [SerializeField] private ActionCameraMover actionCameraMover; 
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform engineOverview, gunOverview, shipOverview, shieldOverview;
        [SerializeField] private float engineOverviewFOV, gunOverviewFOV, shipOverviewFOV, shieldOverviewFOV;
        [SerializeField] private float cameraLerpSpeed = 5f;

        [Header("UI")]
        [SerializeField] private Text headerText;
        [SerializeField] private Button[] buttonsList; 
        [SerializeField] private Button backButton;
        [SerializeField] private Button applyButton;
        [SerializeField] private Text moduleHeaderText;
        [SerializeField] private Text moduleDescriptionText;
        [SerializeField] private Color headersColor = Color.cyan;
        [SerializeField] private Color numbersColor = Color.yellow;
        [SerializeField] private Color shipsColor, enginesColor, gunsColor, shieldsColor;
        
        [Header("UI + game economy")] 
        [SerializeField] private Text totalCreditsValueText; 
        [SerializeField] private GameObject purchaseUI; 
        [SerializeField] private Button purchaseButton; 

        [Header("Audio")]
        [SerializeField] private AudioSource applyAudio;
        [SerializeField] private AudioSource successAudio; 

        private Transform _targetCameraTransform;
        private float _targetFOV;
        private Camera _cameraComponent;

        private bool _isCameraMovingToTarget; 
        private readonly Stack<MenuState> _menuHistory = new();
        private MenuState _currentState;

        private int _currentShipId;
        private int _currentEngineId;
        private int _currentGunId;
        private int _currentShieldId;

        private GameObject _spawnedShip;
        private ModuleLoader _currentModuleLoader;

        private void Start()
        {
            _cameraComponent = cameraTransform.GetComponent<Camera>();
            if (_cameraComponent == null)
            {
                _cameraComponent = cameraTransform.GetComponentInChildren<Camera>();
            }

            applyButton.gameObject.SetActive(false);
            purchaseUI.SetActive(false);
            
            backButton.onClick.AddListener(GoBack);
            applyButton.onClick.AddListener(SaveConfiguration);
            purchaseButton.onClick.AddListener(OnPurchaseClicked);

            UpdateCreditsUI();
            LoadInitialConfiguration();
            OpenMenu(MenuState.Settings);
        }

        private void Update()
        {
            if (_isCameraMovingToTarget && _targetCameraTransform != null && _cameraComponent != null)
            {
                bool isRotationReached = Quaternion.Angle(cameraTransform.rotation, _targetCameraTransform.rotation) <= 0.1f;
                bool isFovReached = Mathf.Abs(_cameraComponent.fieldOfView - _targetFOV) <= 0.1f;

                if (!isRotationReached || !isFovReached)
                {
                    if (actionCameraMover != null && actionCameraMover.enabled) actionCameraMover.enabled = false;

                    cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, _targetCameraTransform.rotation, Time.deltaTime * cameraLerpSpeed);
                    _cameraComponent.fieldOfView = Mathf.Lerp(_cameraComponent.fieldOfView, _targetFOV, Time.deltaTime * cameraLerpSpeed);
                }
                else
                {
                    cameraTransform.rotation = _targetCameraTransform.rotation;
                    _cameraComponent.fieldOfView = _targetFOV;
                    _isCameraMovingToTarget = false; 
                    
                    if (actionCameraMover != null && !actionCameraMover.enabled)
                    {
                        actionCameraMover.SyncAnglesWithCurrentTransform();
                        actionCameraMover.enabled = true;
                    }
                }
            }
        }

        private void SetCameraTarget(Transform target, float targetFOV)
        {
            _targetCameraTransform = target;
            _targetFOV = targetFOV;
            _isCameraMovingToTarget = true;
        }

        private void LoadInitialConfiguration()
        {
            ShipConfigData config = ShipConfigManager.LoadConfig();

            if (config != null && db.Ships.Any(s => s.Id == config.shipId))
            {
                _currentShipId = config.shipId;
                
                var engineData = config.installedModules.FirstOrDefault(m => m.slotType == "Engine");
                _currentEngineId = (engineData != null && engineData.moduleIds.Length > 0) ? engineData.moduleIds[0] : GetDefaultEngineId();

                var gunData = config.installedModules.FirstOrDefault(m => m.slotType == "Guns");
                _currentGunId = (gunData != null && gunData.moduleIds.Length > 0) ? gunData.moduleIds[0] : GetDefaultGunId();
                
                var shieldData = config.installedModules.FirstOrDefault(m => m.slotType == "Shields");
                _currentShieldId = (shieldData != null && shieldData.moduleIds.Length > 0) ? shieldData.moduleIds[0] : GetDefaultShieldId();
                
                SaveConfigToGarage();
            }
            else
            {
                _currentShipId = db.Ships.Length > 0 ? db.Ships[0].Id : 0;
                LoadModulesFromGarageOrDefault(_currentShipId);
                SaveConfiguration(); 
            }

            SpawnShip(_currentShipId);
        }

        private void LoadModulesFromGarageOrDefault(int shipId)
        {
            string savedJson = PlayerPrefs.GetString("GarageShip_" + shipId, "");
            
            if (!string.IsNullOrEmpty(savedJson))
            {
                ShipConfigData cachedConfig = JsonUtility.FromJson<ShipConfigData>(savedJson);
                if (cachedConfig != null && cachedConfig.installedModules != null)
                {
                    var engineData = cachedConfig.installedModules.FirstOrDefault(m => m.slotType == "Engine");
                    _currentEngineId = (engineData != null && engineData.moduleIds.Length > 0) ? engineData.moduleIds[0] : GetDefaultEngineId();

                    var gunData = cachedConfig.installedModules.FirstOrDefault(m => m.slotType == "Guns");
                    _currentGunId = (gunData != null && gunData.moduleIds.Length > 0) ? gunData.moduleIds[0] : GetDefaultGunId();
                    
                    var shieldData = cachedConfig.installedModules.FirstOrDefault(m => m.slotType == "Shields");
                    _currentShieldId = (shieldData != null && shieldData.moduleIds.Length > 0) ? shieldData.moduleIds[0] : GetDefaultShieldId();
                    
                    return; 
                }
            }

            _currentEngineId = GetDefaultEngineId();
            _currentGunId = GetDefaultGunId();
            _currentShieldId = GetDefaultShieldId();
        }

        private void SaveConfigToGarage()
        {
            ShipConfigData newConfig = new ShipConfigData();
            newConfig.shipId = _currentShipId;
            
            newConfig.installedModules.Add(new ModuleSaveData("Engine", new[] { _currentEngineId }));
            newConfig.installedModules.Add(new ModuleSaveData("Guns", new[] { _currentGunId, _currentGunId, _currentGunId }));
            newConfig.installedModules.Add(new ModuleSaveData("Shields", new[] { _currentShieldId }));

            string json = JsonUtility.ToJson(newConfig);
            PlayerPrefs.SetString("GarageShip_" + _currentShipId, json);
            PlayerPrefs.Save();
        }

        private int GetDefaultEngineId() => db.GetAllCompatibleEnginesByShip(db.Ships.FirstOrDefault(s => s.Id == _currentShipId)).FirstOrDefault()?.Id ?? 0;
        private int GetDefaultGunId() => db.GetAllCompatibleGunsByShip(db.Ships.FirstOrDefault(s => s.Id == _currentShipId)).FirstOrDefault()?.Id ?? 0;
        private int GetDefaultShieldId() => db.GetAllCompatibleShieldsByShip(db.Ships.FirstOrDefault(s => s.Id == _currentShipId)).FirstOrDefault()?.Id ?? 0;

        private void UpdateItemInfoPanel(string itemName, string manufacturer, string description, string specifications)
        {
            if (moduleHeaderText != null) moduleHeaderText.text = itemName;

            if (moduleDescriptionText != null)
            {
                string headerHex = ColorUtility.ToHtmlStringRGB(headersColor);
                string numberHex = ColorUtility.ToHtmlStringRGB(numbersColor);
        
                string coloredSpecifications = System.Text.RegularExpressions.Regex.Replace(
                    specifications, 
                    @"([-+]?[0-9]*\.?[0-9]+)", 
                    $"<color=#{numberHex}>$1</color>"
                );
        
                moduleDescriptionText.text = 
                    $"<color=#{headerHex}>Manufacturer:</color>\n{manufacturer}\n\n" +
                    $"<color=#{headerHex}>Description:</color>\n{description}\n\n" +
                    $"<color=#{headerHex}>Specifications:</color>\n{coloredSpecifications}";
            }
        }

        public void UpdateCreditsUI()
        {
            if (totalCreditsValueText != null)
            {
                var profile = ShipConfigManager.LoadProfile();
                totalCreditsValueText.text = profile.mainCredits.ToString();
            }
        }

        // === НОВЫЙ МЕТОД: Проверка, установлен ли модуль в данный момент ===
        private bool IsCurrentlyEquipped(string category, int id)
        {
            string savedJson = PlayerPrefs.GetString("GarageShip_" + _currentShipId, "");
            if (string.IsNullOrEmpty(savedJson)) return false;

            ShipConfigData cachedConfig = JsonUtility.FromJson<ShipConfigData>(savedJson);
            if (cachedConfig == null) return false;

            if (category == "Ships")
            {
                // Для корабля сверяем с глобальным боевым конфигом
                ShipConfigData mainConfig = ShipConfigManager.LoadConfig();
                return mainConfig != null && mainConfig.shipId == id;
            }

            // Для модулей сверяем с памятью текущего корабля
            string slotType = category == "Engines" ? "Engine" : category;
            var mod = cachedConfig.installedModules.FirstOrDefault(m => m.slotType == slotType);
            
            return mod != null && mod.moduleIds.Length > 0 && mod.moduleIds[0] == id;
        }

        private void UpdateActionPanel(string category, int id, int price)
        {
            bool isOwned = price <= 0 || ShipConfigManager.IsItemPurchased(category, id);
            bool isEquipped = IsCurrentlyEquipped(category, id);

            if (isEquipped)
            {
                // Предмет уже стоит на корабле - прячем обе кнопки, пересохранять не нужно
                purchaseUI.SetActive(false);
                applyButton.gameObject.SetActive(false);
            }
            else if (isOwned)
            {
                // Предмет куплен, но не установлен - показываем кнопку Apply
                purchaseUI.SetActive(false);
                applyButton.gameObject.SetActive(true);
            }
            else
            {
                // Предмет не куплен - маскируем под крафт/покупку
                applyButton.gameObject.SetActive(false);
                purchaseUI.SetActive(true);

                Text priceText = purchaseButton.GetComponentInChildren<Text>();
                if (priceText != null)
                {
                    priceText.text = price.ToString();
                }

                var profile = ShipConfigManager.LoadProfile();
                purchaseButton.interactable = profile.mainCredits >= price;
            }
        }

        private void SpawnShip(int shipId)
        {
            if (_spawnedShip != null) Destroy(_spawnedShip);

            var shipData = db.Ships.FirstOrDefault(s => s.Id == shipId);
            if (shipData == null || shipData.PrefabReference == null) return;

            _spawnedShip = Instantiate(shipData.PrefabReference, shipPreviewParent);
            _spawnedShip.transform.localPosition = Vector3.zero;
            _spawnedShip.transform.localRotation = Quaternion.identity;

            UpdateItemInfoPanel(shipData.Name, shipData.Manufacturer, shipData.Description, shipData.Specifications);

            if (_spawnedShip.TryGetComponent(out PreviewModeAdapter adapter)) adapter.PrepareShipForPreview();

            if (_spawnedShip.TryGetComponent(out ModuleLoader loader))
            {
                _currentModuleLoader = loader;
                loader.LoadEngineById(_currentEngineId);
                loader.LoadGunsById(_currentGunId);
                loader.LoadShieldById(_currentShieldId);
            }

            if (adapter != null) adapter.CheckAndPrepareAllModulesForPreview();
        }

        private void OpenMenu(MenuState state, bool addToHistory = true)
        {
            if (addToHistory && _currentState != state) _menuHistory.Push(_currentState);

            _currentState = state;
            backButton.gameObject.SetActive(_menuHistory.Count > 0);
            
            applyButton.gameObject.SetActive(false);
            purchaseUI.SetActive(false);
            ClearButtons();

            switch (state)
            {
                case MenuState.Settings:
                    headerText.text = "Settings";
                    SetCameraTarget(shipOverview, shipOverviewFOV);
                    
                    SetupButton(0, "Ships", false, () => OpenMenu(MenuState.Ships));
                    buttonsList[0].GetComponent<Image>().color = shipsColor;
                    
                    SetupButton(1, "Modules", false, () => OpenMenu(MenuState.Modules));
                    buttonsList[1].GetComponent<Image>().color = Color.white;
                    
                    break;

                case MenuState.Ships:
                    headerText.text = "Ships";
                    SetCameraTarget(shipOverview, shipOverviewFOV);
                    
                    for (int i = 0; i < db.Ships.Length; i++)
                    {
                        if (i >= buttonsList.Length) break;
                        int id = db.Ships[i].Id; 
                        bool isLocked = db.Ships[i].priceCredits > 0 && !ShipConfigManager.IsItemPurchased("Ships", id);
                        
                        SetupButton(i, db.Ships[i].Name, isLocked, () => PreviewShip(id));
                        buttonsList[i].GetComponent<Image>().color = shipsColor;
                    }
                    
                    break;

                case MenuState.Modules:
                    headerText.text = "Modules";
                    SetCameraTarget(shipOverview, shipOverviewFOV);
                    
                    SetupButton(0, "Engines", false, () => OpenMenu(MenuState.Engines));
                    SetupButton(1, "Guns", false, () => OpenMenu(MenuState.Guns));
                    SetupButton(2, "Shields", false, () => OpenMenu(MenuState.Shields));
                    
                    buttonsList[0].GetComponent<Image>().color = enginesColor;
                    buttonsList[1].GetComponent<Image>().color = gunsColor;
                    buttonsList[2].GetComponent<Image>().color = shieldsColor;
                    
                    break;

                case MenuState.Engines:
                    headerText.text = "Engines";
                    SetCameraTarget(engineOverview, engineOverviewFOV);
                    
                    var compEngines = db.GetAllCompatibleEnginesByShip(db.Ships.FirstOrDefault(s => s.Id == _currentShipId));
                    for (int i = 0; i < compEngines.Length; i++)
                    {
                        if (i >= buttonsList.Length) break;
                        int id = compEngines[i].Id;
                        bool isLocked = compEngines[i].priceCredits > 0 && !ShipConfigManager.IsItemPurchased("Engines", id);
                        
                        SetupButton(i, compEngines[i].Name, isLocked, () => PreviewEngine(id));
                        buttonsList[i].GetComponent<Image>().color = enginesColor;
                    }
                    break;

                case MenuState.Guns:
                    headerText.text = "Guns";
                    SetCameraTarget(gunOverview, gunOverviewFOV);
                    
                    var compGuns = db.GetAllCompatibleGunsByShip(db.Ships.FirstOrDefault(s => s.Id == _currentShipId));
                    for (int i = 0; i < compGuns.Length; i++)
                    {
                        if (i >= buttonsList.Length) break;
                        int id = compGuns[i].Id;
                        bool isLocked = compGuns[i].priceCredits > 0 && !ShipConfigManager.IsItemPurchased("Guns", id);
                        
                        SetupButton(i, compGuns[i].Name, isLocked, () => PreviewGun(id));
                        buttonsList[i].GetComponent<Image>().color = gunsColor;
                    }
                    break;
                
                case MenuState.Shields:
                    headerText.text = "Shields";
                    SetCameraTarget(shieldOverview, shieldOverviewFOV); 
                    
                    var compShields = db.GetAllCompatibleShieldsByShip(db.Ships.FirstOrDefault(s => s.Id == _currentShipId));
                    for (int i = 0; i < compShields.Length; i++)
                    {
                        if (i >= buttonsList.Length) break;
                        int id = compShields[i].Id;
                        bool isLocked = compShields[i].priceCredits > 0 && !ShipConfigManager.IsItemPurchased("Shields", id);
                        
                        SetupButton(i, compShields[i].Name, isLocked, () => PreviewShield(id));
                        buttonsList[i].GetComponent<Image>().color = shieldsColor;
                    }
                    break;
            }
        }

        private void GoBack()
        {
            if (!ValidateEntireShipConfig())
            {
                RevertToLastValidConfiguration(); // Вызываем откат
            }
            
            if (_menuHistory.Count > 0)
            {
                MenuState previousState = _menuHistory.Pop();
                OpenMenu(previousState, false); 
            }
        }

        private void ClearButtons()
        {
            foreach (var btn in buttonsList)
            {
                btn.onClick.RemoveAllListeners();
                btn.gameObject.SetActive(false);
            }
        }

        private void SetupButton(int index, string text, bool isLocked, UnityEngine.Events.UnityAction action)
        {
            if (index < 0 || index >= buttonsList.Length) return;

            Button btn = buttonsList[index];
            btn.gameObject.SetActive(true);
            btn.onClick.AddListener(action);

            Text btnText = btn.GetComponentInChildren<Text>();
            if (btnText != null) btnText.text = text;

            foreach (Transform child in btn.transform)
            {
                if (child.GetComponent<Image>() != null && child.GetComponent<Text>() == null)
                {
                    child.gameObject.SetActive(isLocked);
                    break;
                }
            }
        }

        private void PreviewShip(int shipId)
        {
            var shipData = db.Ships.FirstOrDefault(s => s.Id == shipId);
            if (shipData != null) UpdateItemInfoPanel(shipData.Name, shipData.Manufacturer, shipData.Description, shipData.Specifications);

            if (_currentShipId != shipId)
            {
                _currentShipId = shipId;
                LoadModulesFromGarageOrDefault(_currentShipId);
                SpawnShip(_currentShipId);
            }

            UpdateActionPanel("Ships", shipId, shipData?.priceCredits ?? 0);
            applyAudio.Play();
        }

        private void PreviewEngine(int engineId)
        {
            var engineData = db.Engines.FirstOrDefault(s => s.Id == engineId);
            if (engineData != null) UpdateItemInfoPanel(engineData.Name, engineData.Manufacturer, engineData.Description, engineData.Specifications);

            if (_currentEngineId != engineId)
            {
                _currentEngineId = engineId;
                if (_currentModuleLoader != null) _currentModuleLoader.LoadEngineById(engineId);
                if (_spawnedShip.TryGetComponent(out PreviewModeAdapter adapter)) adapter.CheckAndPrepareAllModulesForPreview();
            }

            UpdateActionPanel("Engines", engineId, engineData?.priceCredits ?? 0);
            applyAudio.Play();
        }

        private void PreviewGun(int gunId)
        {
            var gunData = db.Guns.FirstOrDefault(s => s.Id == gunId);
            if (gunData != null) UpdateItemInfoPanel(gunData.Name, gunData.Manufacturer, gunData.Description, gunData.Specifications);

            if (_currentGunId != gunId)
            {
                _currentGunId = gunId;
                if (_currentModuleLoader != null) _currentModuleLoader.LoadGunsById(gunId);
                if (_spawnedShip.TryGetComponent(out PreviewModeAdapter adapter)) adapter.CheckAndPrepareAllModulesForPreview();
            }

            UpdateActionPanel("Guns", gunId, gunData?.priceCredits ?? 0);
            applyAudio.Play();
        }
        
        private void PreviewShield(int shieldId)
        {
            var shieldData = db.Shields.FirstOrDefault(s => s.Id == shieldId);
            if (shieldData != null) UpdateItemInfoPanel(shieldData.Name, shieldData.Manufacturer, shieldData.Description, shieldData.Specifications);

            if (_currentShieldId != shieldId)
            {
                _currentShieldId = shieldId;
                if (_currentModuleLoader != null) _currentModuleLoader.LoadShieldById(shieldId);
                if (_spawnedShip.TryGetComponent(out PreviewModeAdapter adapter)) adapter.CheckAndPrepareAllModulesForPreview();
            }

            UpdateActionPanel("Shields", shieldId, shieldData?.priceCredits ?? 0);
            applyAudio.Play();
        }

        private void OnPurchaseClicked()
        {
            string category;
            int id;
            int price;

            switch (_currentState)
            {
                case MenuState.Ships: 
                    category = "Ships"; id = _currentShipId; price = db.Ships.FirstOrDefault(s => s.Id == id)?.priceCredits ?? 0; break;
                case MenuState.Engines: 
                    category = "Engines"; id = _currentEngineId; price = db.Engines.FirstOrDefault(e => e.Id == id)?.priceCredits ?? 0; break;
                case MenuState.Guns: 
                    category = "Guns"; id = _currentGunId; price = db.Guns.FirstOrDefault(g => g.Id == id)?.priceCredits ?? 0; break;
                case MenuState.Shields: 
                    category = "Shields"; id = _currentShieldId; price = db.Shields.FirstOrDefault(s => s.Id == id)?.priceCredits ?? 0; break;
                default: return;
            }

            var profile = ShipConfigManager.LoadProfile();
            if (profile.mainCredits >= price)
            {
                profile.mainCredits -= price;
                ShipConfigManager.SaveProfile(profile);
                ShipConfigManager.PurchaseItem(category, id);

                if (successAudio != null) successAudio.Play();

                UpdateCreditsUI();
                SaveConfiguration(); 
                OpenMenu(_currentState, false); 
            }
        }

        private void SaveConfiguration()
        {
            if (!ValidateEntireShipConfig())
            {
                Debug.LogWarning("[MenuMainController] Попытка сохранить конфигурацию с неоплаченными модулями прервана. Откат на сохраненную версию.");
                RevertToLastValidConfiguration(); // Вызываем откат
                return;
            }

            ShipConfigData newConfig = new ShipConfigData();
            newConfig.shipId = _currentShipId;
            
            newConfig.installedModules.Add(new ModuleSaveData("Engine", new[] { _currentEngineId }));
            newConfig.installedModules.Add(new ModuleSaveData("Guns", new[] { _currentGunId, _currentGunId, _currentGunId }));
            newConfig.installedModules.Add(new ModuleSaveData("Shields", new[] { _currentShieldId }));

            ShipConfigManager.SaveConfig(newConfig);
            SaveConfigToGarage();

            applyButton.gameObject.SetActive(false);
            purchaseUI.SetActive(false);
        }

        // === НОВЫЙ МЕТОД: Откат визуальной части к легальному сохранению ===
        private void RevertToLastValidConfiguration()
        {
            // Проверяем, куплен ли вообще текущий корабль
            var ship = db.Ships.FirstOrDefault(s => s.Id == _currentShipId);
            bool shipOk = ship == null || ship.priceCredits <= 0 || ShipConfigManager.IsItemPurchased("Ships", _currentShipId);

            if (!shipOk)
            {
                // Если пытались сохранить некупленный корабль, загружаем глобальный боевой
                ShipConfigData mainConfig = ShipConfigManager.LoadConfig();
                _currentShipId = mainConfig != null ? mainConfig.shipId : (db.Ships.Length > 0 ? db.Ships[0].Id : 0);
            }

            // Грузим сохраненные (легальные) модули из гаража и откатываем переменные
            LoadModulesFromGarageOrDefault(_currentShipId);

            // Перерисовываем корабль в ангаре
            SpawnShip(_currentShipId);

            // "Передергиваем" меню, чтобы обновить кнопки и их состояния
            OpenMenu(_currentState, false);
        }

        private bool ValidateEntireShipConfig()
        {
            var ship = db.Ships.FirstOrDefault(s => s.Id == _currentShipId);
            var eng = db.Engines.FirstOrDefault(e => e.Id == _currentEngineId);
            var gun = db.Guns.FirstOrDefault(g => g.Id == _currentGunId);
            var shld = db.Shields.FirstOrDefault(s => s.Id == _currentShieldId);

            bool shipOk = ship == null || ship.priceCredits <= 0 || ShipConfigManager.IsItemPurchased("Ships", _currentShipId);
            bool engOk = eng == null || eng.priceCredits <= 0 || ShipConfigManager.IsItemPurchased("Engines", _currentEngineId);
            bool gunOk = gun == null || gun.priceCredits <= 0 || ShipConfigManager.IsItemPurchased("Guns", _currentGunId);
            bool shldOk = shld == null || shld.priceCredits <= 0 || ShipConfigManager.IsItemPurchased("Shields", _currentShieldId);

            return shipOk && engOk && gunOk && shldOk;
        }
        
        // ДЕБАГ
        [ContextMenu("Add 100 Credits (Cheat)")]
        private void AddCheatCredits()
        {
            var profile = ShipConfigManager.LoadProfile();
            profile.mainCredits += 100;
            ShipConfigManager.SaveProfile(profile);
            
            // Сразу обновляем текст баланса на экране
            UpdateCreditsUI(); 
            
            // Опционально: можно "передернуть" меню, чтобы обновились состояния кнопок покупок
            if (applyButton != null && applyButton.gameObject.activeInHierarchy == false)
            {
                OpenMenu(_currentState, false);
            }

            Debug.Log($"[Cheat] Начислено 100 кредитов! Текущий баланс: {profile.mainCredits}");
        }
    }
}
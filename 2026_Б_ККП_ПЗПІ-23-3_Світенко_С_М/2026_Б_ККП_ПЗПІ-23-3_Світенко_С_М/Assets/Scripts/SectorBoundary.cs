using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro; 
using FleetGameContent.Scripts;

public class SectorBoundary : MonoBehaviour
{
    [Header("UI References (Assign in Inspector)")]
    public TextMeshProUGUI distanceWarningText;
    public Transform exitMarkerUI; 

    [Header("Scene Loader")]
    public UI.Scripts.SceneLoader myLoader;

    private Transform _playerShip;
    private Camera _mainCamera;
    
    private float _exitRadius = 20000f;
    private string _returnScene;
    private float _warningDist;
    private bool _isExiting; 
    private Vector3 _exitPointInSpace; 

    void Start()
    {
        SectorProfile profile = LevelTransferData.CurrentSector;
        
        if (profile != null)
        {
            _exitRadius = profile.asteroidFieldRadius + profile.safeSpawnDistance + profile.extraDistanceToExit;
            _returnScene = profile.returnSceneName;
            _warningDist = profile.warningDistance;
        }
        else
        {
            Debug.LogWarning("[SectorBoundary] SectorProfile not found! Using default settings.");
            _exitRadius = 20000f;
            _returnScene = "GlobalMapScene";
            _warningDist = 100f;
        }

        // Отключаем UI на старте
        if (distanceWarningText != null) distanceWarningText.gameObject.SetActive(false);
        if (exitMarkerUI != null) exitMarkerUI.gameObject.SetActive(false);

        Invoke(nameof(FindPlayer), 0.6f);
    }

    void FindPlayer()
    {
        // Ищем ТОЛЬКО корабль, UI больше не ищем
        var loader = Object.FindFirstObjectByType<UniversalShipLoader>();
        if (loader != null && loader.SpawnedShip != null)
        {
            _playerShip = loader.SpawnedShip;
        }
        else
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) _playerShip = p.transform;
        }

        if (_playerShip != null)
        {
            _mainCamera = Camera.main;
        }
    }

    void Update()
    {
        if (_playerShip == null || _isExiting) return;

        if (_playerShip.position != Vector3.zero)
            _exitPointInSpace = _playerShip.position.normalized * _exitRadius;
        else
            _exitPointInSpace = Vector3.forward * _exitRadius; 

        float distance = Vector3.Distance(Vector3.zero, _playerShip.position);
        float distanceToExit = _exitRadius - distance;

        // Логика компаса
        if (exitMarkerUI != null && _mainCamera != null)
        {
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(_exitPointInSpace);

            if (screenPos.z > 0)
            {
                if (!exitMarkerUI.gameObject.activeSelf) 
                    exitMarkerUI.gameObject.SetActive(true);
                
                exitMarkerUI.position = screenPos; 
            }
            else 
            {
                if (exitMarkerUI.gameObject.activeSelf) 
                    exitMarkerUI.gameObject.SetActive(false);
            }
        }

        // Логика текста предупреждения
        if (distanceToExit <= _warningDist && distanceToExit > 0f)
        {
            if (distanceWarningText != null)
            {
                if (!distanceWarningText.gameObject.activeSelf) 
                    distanceWarningText.gameObject.SetActive(true);
                
                distanceWarningText.text = $"WARNING! Leaving sector in: {Mathf.CeilToInt(distanceToExit)} m";
            }
        }
        else
        {
            if (distanceWarningText != null && distanceWarningText.gameObject.activeSelf)
                distanceWarningText.gameObject.SetActive(false);
        }

        // Выход
        if (distance > _exitRadius)
        {
            _isExiting = true;

            if (distanceWarningText != null) distanceWarningText.gameObject.SetActive(false);
            if (exitMarkerUI != null) exitMarkerUI.gameObject.SetActive(false);

            LeaveSector();
        }
    }

    private void LeaveSector()
    {
        Debug.Log($"<color=orange>Exited sector bounds! Returning to map...</color>");
        if (myLoader != null) myLoader.LoadSceneFromProfile(_returnScene);
        else SceneManager.LoadScene(_returnScene);
    }
}
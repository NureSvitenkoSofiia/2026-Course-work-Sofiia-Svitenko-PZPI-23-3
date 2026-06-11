using UnityEngine;
using System.Collections;
using TMPro;

public class LocationLifecycleManager : MonoBehaviour
{
    [Header("Sector Data")]
    public SectorProfile currentProfile;

    [Header("UI References (Assign in Inspector)")]
    [Tooltip("Drag the TextMeshPro UI element from the Scene here")]
    public TextMeshProUGUI alertTextUI; // Прямая ссылка на UI

    private float _totalLifetime;

    void Start()
    {
        if (currentProfile == null)
        {
            Debug.LogError("LocationLifecycleManager: SectorProfile is not assigned!");
            return;
        }

        if (currentProfile.blackHolePrefab == null)
        {
            Debug.Log($"Sector {currentProfile.locationName} is safe. Black hole disabled.");
            return;
        }

        _totalLifetime = Random.Range(currentProfile.minLifetime, currentProfile.maxLifetime);
        if (_totalLifetime < 160f) _totalLifetime = 160f;

        // Отключаем текст на старте, чтобы он не висел на экране
        if (alertTextUI != null) alertTextUI.gameObject.SetActive(false);

        StartCoroutine(LifecycleRoutine());
    }

    private IEnumerator LifecycleRoutine()
    {
        yield return new WaitForSeconds(_totalLifetime - 150f);
        SpawnBlackHole();
    }

    private void SpawnBlackHole()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;

        Vector3 spawnPosition = Vector3.zero;
        int safetyAttempts = 0;

        do
        {
            spawnPosition = Random.insideUnitSphere * currentProfile.asteroidFieldRadius;
            safetyAttempts++;
            if (safetyAttempts > 100)
            {
                spawnPosition = playerPos + Vector3.forward * 250f;
                break;
            }
        } 
        while (Vector3.Distance(spawnPosition, playerPos) < 200f);

        GameObject bh = Instantiate(currentProfile.blackHolePrefab, spawnPosition, Quaternion.identity);
        
        BlackHoleBehaviour bhScript = bh.GetComponent<BlackHoleBehaviour>();
        if (bhScript != null)
        {
            // Передаем прямую ссылку в черную дыру
            bhScript.Initialize(currentProfile.finalBlackHoleScale, alertTextUI);
        }
    }
}
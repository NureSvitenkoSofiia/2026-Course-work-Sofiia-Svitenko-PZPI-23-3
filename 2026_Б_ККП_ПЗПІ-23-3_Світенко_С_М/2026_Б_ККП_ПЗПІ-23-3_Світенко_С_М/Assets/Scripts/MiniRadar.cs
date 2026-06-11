using UnityEngine;
using UnityEngine.UI; 
using FleetGameContent.Scripts;

public class MiniRadar : MonoBehaviour
{
    [Header("UI Elements (Drag & Drop)")]
    [Tooltip("The main dark green circular background image.")]
    public RectTransform radarBackground;
    
    [Tooltip("The green arrow icon indicating the player.")]
    public RectTransform playerDot;

    [Header("Settings")]
    [Tooltip("Correction for the arrow sprite's base orientation (try -90).")]
    public float spriteRotationOffset = -90f; 

    [Header("Colors")]
    public Color normalDotColor = Color.green;
    public Color warningDotColor = Color.red;

    // Private fields
    private Transform _playerShip;
    private float _worldExitRadius; 
    private float _warningDistance;
    private float _radarUiRadius;   
    private Image _playerDotImage;

    void Start()
    {
        if (radarBackground != null)
        {
            _radarUiRadius = radarBackground.rect.width / 2f;
        }

        if (playerDot != null)
        {
            _playerDotImage = playerDot.GetComponent<Image>();
        }

        // Sync with SectorProfile (matching SectorBoundary logic exactly)
        SectorProfile profile = LevelTransferData.CurrentSector;
        if (profile != null)
        {
            _worldExitRadius = profile.asteroidFieldRadius + profile.safeSpawnDistance + profile.extraDistanceToExit;
            _warningDistance = profile.warningDistance;
            Debug.Log($"<color=green>[Radar]</color> World radius synced: {_worldExitRadius} meters.");
        }
        else
        {
            // Fallback for direct scene testing
            _worldExitRadius = 20000f; 
            _warningDistance = 300f;
            Debug.LogWarning("[Radar] SectorProfile not found! Using default settings.");
        }

        // Delay player search to ensure ship is spawned
        Invoke(nameof(FindPlayer), 0.6f);
    }

    private void FindPlayer()
    {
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
    }

    void Update()
    {
        if (_playerShip == null || radarBackground == null || playerDot == null) return;

        // --- 1. ACCURATE 3D DISTANCE MATH ---
        // Calculate the real distance from the center (0,0,0) to the ship in 3D space
        float dist3D = _playerShip.position.magnitude;

        // --- 2. WARNING COLOR LOGIC ---
        if (_playerDotImage != null)
        {
            float distanceToExit = _worldExitRadius - dist3D;
            _playerDotImage.color = distanceToExit <= _warningDistance ? warningDotColor : normalDotColor;
        }

        // --- 3. RADAR DIRECTION CALCULATION ---
        // Project the position onto the X and Z plane to determine arrow direction on UI
        Vector2 radarDir = new Vector2(_playerShip.position.x, _playerShip.position.z);

        // CRITICAL FIX FOR VERTICAL FLIGHT:
        // If the player flies strictly up/down (X and Z are almost zero)
        if (radarDir.sqrMagnitude < 0.001f)
        {
            // Take the ship's forward direction so the dot crawls "forward"
            radarDir = new Vector2(_playerShip.forward.x, _playerShip.forward.z);
            
            // If the nose is also pointing straight up, just push the dot up on the radar
            if (radarDir.sqrMagnitude < 0.001f)
            {
                radarDir = Vector2.up;
            }
        }

        // Normalize the direction vector (make its length exactly 1)
        radarDir.Normalize();

        // --- 4. SCALING AND POSITIONING ---
        // Convert 3D distance to a percentage from 0.0 (center) to 1.0 (edge of sphere)
        float den = (_worldExitRadius > 0f) ? _worldExitRadius : 1f;
        float normalizedDist = Mathf.Clamp01(dist3D / den);

        // Multiply direction by current pixel radius. 
        // Mathematically, the dot cannot leave the circle bounds!
        playerDot.anchoredPosition = radarDir * (normalizedDist * _radarUiRadius);

        // --- 5. ARROW ROTATION ---
        float targetUiRotation = -_playerShip.eulerAngles.y + spriteRotationOffset;
        playerDot.localEulerAngles = new Vector3(0, 0, targetUiRotation);
    }
}
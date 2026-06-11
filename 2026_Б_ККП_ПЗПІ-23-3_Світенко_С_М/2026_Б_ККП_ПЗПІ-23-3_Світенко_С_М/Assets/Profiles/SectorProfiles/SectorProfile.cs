using UnityEngine;

#region Helper Classes & Structs
public enum Difficulty { Easy, Normal, Hard }

[System.Serializable]
public class SectorSkybox
{
    public Material skybox;
    public Color sectorColor;
}

[System.Serializable]
public class AsteroidPalette
{
    public string groupName = "Asteroid Group";
    [Tooltip("List of prefabs that will be grouped in this folder")]
    public GameObject[] prefabs;
    public Vector2 scaleRange = new Vector2(0.8f, 1.2f);
}

[System.Serializable]
public class SectorNpcSpawnRule
{
    public NpcProfile npcProfile;
    [Tooltip("Шанс спавна этого профиля")]
    [Range(0, 100)] public float spawnWeight = 10f;
}

[System.Serializable]
public class OreResource
{
    public string name; 
    [ColorUsage(true, true)] public Color oreColor; 
    [Range(0, 100)] public float spawnWeight = 10f; 
}
#endregion

[CreateAssetMenu(fileName = "NewSectorProfile", menuName = "SpaceGame/Sector Profile")]
public class SectorProfile : ScriptableObject
{
    #region Global & UI Settings
    [Header("Global Map Settings (UI)")]
    public string locationName = "New Location";
    public string sceneToLoad = "SpaceSectorScene";
    [TextArea(2, 3)] public string generalDescription = "Location description...";
    public Difficulty locationDifficulty = Difficulty.Normal; 
    public string spawningResources = "Iron, Copper";
    public bool isPvPZone = false;
    #endregion

    #region Environment & Planets
    [Header("Skyboxes & Lighting (Random)")]
    public SectorSkybox[] skyboxes;

    [Header("Planets (Base)")]
    public int minPlanets = 0;
    public int maxPlanets = 3;
    public float sectorRadius = 40000f; 

    [Header("Planet Textures")]
    public Texture2D[] aridPlanets;
    public Texture2D[] barrenPlanets;
    public Texture2D[] dustyPlanets;
    public Texture2D[] grassPlanets;
    public Texture2D[] junglePlanets;
    public Texture2D[] marshPlanets;
    public Texture2D[] martianPlanets;
    public Texture2D[] methanePlanets;
    public Texture2D[] sandyPlanets;
    public Texture2D[] snowyPlanets;
    public Texture2D[] tundraPlanets;
    public Texture2D[] gasGiantPlanets;
    #endregion

    #region Asteroids & Resources
    [Header("Asteroids: Amount")]
    public int minAsteroids = 150; 
    public int maxAsteroids = 300;
    [Tooltip("How many times the script will attempt to spawn a rock (should be higher than Max Asteroids)")]
    public int spawnAttempts = 1000;

    [Header("Asteroids: Eye of the Storm")]
    public float asteroidFieldRadius = 10000f;
    public float solidCoreRadius = 500f;
    public AnimationCurve densityDropoffCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    
    [Header("Asteroids: Physics")]
    public Vector2 asteroidMassRange = new Vector2(500f, 5000f);

    [Header("EVE Style Resources")]
    [Range(0f, 1f)] public float resourceSpawnChance = 0.3f;
    public OreResource[] oreTypes;

    [Header("Asteroid Prefabs")]
    public AsteroidPalette[] asteroidPalettes;
    #endregion

    #region Loot & Points of Interest
    [Header("Alternative Loot (Containers, Debris)")]
    public GameObject[] lootPrefabs;
    public int minLootContainers = 5;
    public int maxLootContainers = 15;
    public float lootClusterRadius = 400f; 

    [Header("Points of Interest (Stations, Megastructures)")]
    [Tooltip("Префабы больших станций или уникальных объектов")]
    public GameObject[] stationPrefabs;
    public int minStations = 0;
    public int maxStations = 1;
    [Tooltip("Радиус вокруг станции, где НЕ БУДУТ спавниться астероиды")]
    public float clearSpaceRadius = 1500f;
    #endregion

    #region NPC Settings
    [Header("NPC Spawning")]
    public int minNpcs = 1;
    public int maxNpcs = 3;
    public float safeNpcDistanceFromPlayer = 300f;
    public SectorNpcSpawnRule[] npcSpawns;
    #endregion

    #region Sector Events & Boundaries
    [Header("Player Spawn")]
    public float safeSpawnDistance = 1000f;

    [Header("Sector End (Black Hole)")]
    [Tooltip("If no prefab is assigned, the black hole will not spawn in this sector.")]
    public GameObject blackHolePrefab;
    [Tooltip("Minimum time until sector collapse (seconds).")]
    public float minLifetime = 300f;
    [Tooltip("Maximum time until sector collapse (seconds).")]
    public float maxLifetime = 600f;
    [Tooltip("Final scale of the black hole (matching sector radius is recommended).")]
    public float finalBlackHoleScale = 40000f; 
  
    [Header("Sector Boundaries")]
    [Tooltip("The name of the scene to load when the player leaves the sector.")]
    public string returnSceneName = "GlobalMapScene";
    [Tooltip("Extra distance beyond the asteroid field that defines the sector boundary.")]
    public float extraDistanceToExit = 800f;
    [Tooltip("Distance to the boundary at which the warning text appears.")]
    public float warningDistance = 100f;
    #endregion
}
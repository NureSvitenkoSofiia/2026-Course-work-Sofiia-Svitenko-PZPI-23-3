using UnityEngine;
using System.Collections.Generic;
using FleetGameContent.Scripts;

public class SectorGenerator : MonoBehaviour
{
    #region Inspector Configuration
    [Header("Seed & Core")]
    public int seed = 12345;

    [Header("Player Spawn")]
    public Transform playerShip; 
    
    [Header("Skyboxes & Lighting")]
    public SectorSkybox[] skyboxes;
    public Light starLight;

    [Header("Planets (Фон)")]
    public GameObject planetPrefab;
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

    [Header("Asteroids: Optimization (Атлас)")]
    public Material masterAsteroidMaterial;
    public int atlasColumns = 4;
    public int atlasRows = 2;
    public string shaderUVPropertyName = "_BaseMap_ST";

    [Header("Asteroids: Amount")]
    public int minAsteroids = 150; 
    public int maxAsteroids = 300;
    public int spawnAttempts = 1000;

    [Header("Asteroids: Eye of the Storm")]
    public float asteroidFieldRadius = 10000f;
    public float solidCoreRadius = 500f;
    public AnimationCurve densityDropoffCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    
    [Header("Asteroid Prefabs")]
    public AsteroidPalette[] asteroidPalettes;
    
    [Header("Asteroids: Physics")]
    public bool addPhysicsToAsteroids = true;
    public Vector2 asteroidMassRange = new Vector2(500f, 5000f);
    
    [Header("EVE Style Resources")]
    [Range(0f, 1f)] public float resourceSpawnChance = 0.3f;
    public OreResource[] oreTypes;
    
    [Header("Asteroid Loot Setup")]
    public GameObject coinPrefab;
    public GameObject asteroidExplosionPrefab;
    #endregion

    #region Private State Variables
    private List<Vector3> spawnedStationPositions = new List<Vector3>();
    private SectorProfile currentProfile;
    private int currentAsteroidsCount = 0;
    private int currentTargetAsteroids = 0; 
    private float currentSafeSpawnDistance = 1000f; 
    private Transform planetsContainer;
    private Transform asteroidsContainer;
    private MaterialPropertyBlock propertyBlock;
    private Dictionary<string, Transform> groupContainers = new Dictionary<string, Transform>();
    #endregion

    #region Unity Lifecycle & Initialization
    void Start()
    {
        ApplyMapData(); 
        GenerateSector();
    }

    void ApplyMapData()
    {
        SectorProfile profile = LevelTransferData.CurrentSector;

        if (profile == null)
        {
            Debug.Log("<color=yellow>Тестовый запуск (без карты).</color> Используются параметры из Инспектора.");
            return;
        }
        currentProfile = profile;
        seed = LevelTransferData.Seed;

        currentSafeSpawnDistance = profile.safeSpawnDistance;
        if (profile.skyboxes != null && profile.skyboxes.Length > 0) skyboxes = profile.skyboxes;

        minPlanets = profile.minPlanets;
        maxPlanets = profile.maxPlanets;
        sectorRadius = profile.sectorRadius;
        
        aridPlanets = profile.aridPlanets;
        barrenPlanets = profile.barrenPlanets;
        dustyPlanets = profile.dustyPlanets;
        grassPlanets = profile.grassPlanets;
        junglePlanets = profile.junglePlanets;
        marshPlanets = profile.marshPlanets;
        martianPlanets = profile.martianPlanets;
        methanePlanets = profile.methanePlanets;
        sandyPlanets = profile.sandyPlanets;
        snowyPlanets = profile.snowyPlanets;
        tundraPlanets = profile.tundraPlanets;
        gasGiantPlanets = profile.gasGiantPlanets;

        minAsteroids = profile.minAsteroids;
        maxAsteroids = profile.maxAsteroids;
        spawnAttempts = profile.spawnAttempts;

        asteroidFieldRadius = profile.asteroidFieldRadius;
        solidCoreRadius = profile.solidCoreRadius;
        densityDropoffCurve = profile.densityDropoffCurve;
        asteroidMassRange = profile.asteroidMassRange;

        resourceSpawnChance = profile.isPvPZone ? Mathf.Clamp(profile.resourceSpawnChance + 0.2f, 0f, 1f) : profile.resourceSpawnChance;
        
        if (profile.oreTypes != null && profile.oreTypes.Length > 0) oreTypes = profile.oreTypes;
        if (profile.asteroidPalettes != null && profile.asteroidPalettes.Length > 0) asteroidPalettes = profile.asteroidPalettes;
    }
    #endregion

    #region Core Generation Flow
    [ContextMenu("Generate New Sector")]
    public void GenerateSector()
    {
        ClearSector();
        Random.InitState(seed); 
        propertyBlock = new MaterialPropertyBlock();
        CreateContainers();
        SpawnStations();
        currentTargetAsteroids = Random.Range(minAsteroids, maxAsteroids + 1);

        if (skyboxes != null && skyboxes.Length > 0)
        {
            SectorSkybox sector = skyboxes[Random.Range(0, skyboxes.Length)];
            RenderSettings.skybox = sector.skybox;
            
            if (starLight != null) 
            {
                starLight.color = sector.sectorColor;
                starLight.transform.rotation = Quaternion.Euler(Random.Range(10f, 80f), Random.Range(0f, 360f), 0f);
            }
            
            GeneratePlanets(sector.sectorColor);
        }

        if (asteroidPalettes != null && asteroidPalettes.Length > 0 && masterAsteroidMaterial != null)
        {
            int attemptsPerGroup = spawnAttempts / asteroidPalettes.Length;
            int maxPerGroup = currentTargetAsteroids / asteroidPalettes.Length;

            foreach (var group in asteroidPalettes)
            {
                if (group.prefabs == null || group.prefabs.Length == 0) continue;
                List<GameObject> groupModelsForSector = PickLimitedModelsFromSpecificList(group.prefabs, 3);
                if (groupContainers.TryGetValue(group.groupName, out Transform parentFolder))
                {
                    GenerateEyeOfTheStormForGroup(groupModelsForSector, parentFolder, group.scaleRange, attemptsPerGroup, maxPerGroup);
                }
            }
            Debug.Log($"<color=cyan>Сектор сгенерирован!</color> Итого астероидов: {currentAsteroidsCount} (Цель сектора была: {currentTargetAsteroids}).");
        }
        else
        {
            Debug.LogError("Назначь Master Asteroid Material и Asteroid Palettes!");
        }
        
        SpawnLootContainers();
        
        if (playerShip == null)
        {
            var shipLoader = Object.FindFirstObjectByType<FleetGameContent.Scripts.UniversalShipLoader>();
            if (shipLoader != null && shipLoader.SpawnedShip != null)
            {
                playerShip = shipLoader.SpawnedShip;
            }
        }

        if (playerShip != null) PlacePlayerInSector();
        else Debug.LogWarning("Корабль игрока не найден на сцене! Спавн на краю отменен.");
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;

        SpawnNpcs(playerPos);
    }

    void ClearSector()
    {
        currentAsteroidsCount = 0;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        groupContainers.Clear();
    }

    void CreateContainers()
    {
        planetsContainer = new GameObject("--- PLANETS ---").transform;
        planetsContainer.SetParent(this.transform);

        asteroidsContainer = new GameObject("--- ASTEROIDS ---").transform;
        asteroidsContainer.SetParent(this.transform);

        groupContainers.Clear();
        if (asteroidPalettes != null)
        {
            foreach (var group in asteroidPalettes)
            {
                if (!string.IsNullOrEmpty(group.groupName) && !groupContainers.ContainsKey(group.groupName))
                {
                    GameObject groupFolder = new GameObject(group.groupName);
                    groupFolder.transform.SetParent(asteroidsContainer);
                    groupContainers.Add(group.groupName, groupFolder.transform);
                }
            }
        }
    }
    #endregion

    #region Environment & Planets
    void GeneratePlanets(Color sectorColor)
    {
        if (planetPrefab == null) return;
        int planetCount = Random.Range(minPlanets, maxPlanets + 1);
        List<Vector3> planetPositions = new List<Vector3>();
        for (int i = 0; i < planetCount; i++)
        {
            Vector3 position;
            int attempts = 0;
            do { 
                position = Random.onUnitSphere * sectorRadius; attempts++;
            } while (IsTooClose(position, planetPositions, 20000f) && attempts < 50);
            
            planetPositions.Add(position);
            GameObject planet = Instantiate(planetPrefab, position, Quaternion.identity, planetsContainer);
            planet.name = $"Planet_{i}"; 
            SetupPlanet(planet, sectorColor);
        }
    }

    void SetupPlanet(GameObject planet, Color sectorColor)
    {
        if (planet.GetComponent<PlanetRotation>() == null)
        {
            planet.AddComponent<PlanetRotation>();
        }
        
        Renderer renderer = planet.GetComponentInChildren<Renderer>();
        if (renderer == null) return;
        
        int type = Random.Range(0, 12); 
        Texture2D texture = GetPlanetTexture(type);
        
        MaterialPropertyBlock planetBlock = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(planetBlock);
        if (texture != null) planetBlock.SetTexture("_BaseMap", texture);
        renderer.SetPropertyBlock(planetBlock);
        
        float size = (type == 11) ? Random.Range(15000f, 25000f) : Random.Range(5000f, 12000f);
        planet.transform.localScale = Vector3.one * size;
        planet.transform.rotation = Quaternion.Euler(Random.Range(-35f, 35f), Random.Range(0f, 360f), 0f);
        
        Transform atmosphere = planet.transform.Find("PlanetAtmosphere");
        if (atmosphere != null) {
            Renderer atmRenderer = atmosphere.GetComponent<Renderer>();
            if (atmRenderer != null) {
                MaterialPropertyBlock atmBlock = new MaterialPropertyBlock();
                atmRenderer.GetPropertyBlock(atmBlock);
                atmBlock.SetColor("_BaseColor", sectorColor);
                atmRenderer.SetPropertyBlock(atmBlock);
            }
        }
    }

    bool IsTooClose(Vector3 pos, List<Vector3> existing, float minDistance)
    {
        foreach (Vector3 p in existing) if (Vector3.Distance(pos, p) < minDistance) return true;
        return false;
    }

    Texture2D GetPlanetTexture(int type)
    {
        return type switch {
            0 => GetRandom(aridPlanets), 1 => GetRandom(barrenPlanets), 2 => GetRandom(dustyPlanets),
            3 => GetRandom(grassPlanets), 4 => GetRandom(junglePlanets), 5 => GetRandom(marshPlanets),
            6 => GetRandom(martianPlanets), 7 => GetRandom(methanePlanets), 8 => GetRandom(sandyPlanets),
            9 => GetRandom(snowyPlanets), 10 => GetRandom(tundraPlanets), 11 => GetRandom(gasGiantPlanets), _ => null
        };
    }
    #endregion

    #region POI & Loot
    private void SpawnStations()
    {
        spawnedStationPositions.Clear();

        if (currentProfile == null || currentProfile.stationPrefabs == null || currentProfile.stationPrefabs.Length == 0) return;

        int stationCount = Random.Range(currentProfile.minStations, currentProfile.maxStations + 1);
        if (stationCount == 0) return;

        Transform stationsParent = new GameObject("--- STATIONS ---").transform;
        stationsParent.SetParent(this.transform);

        for (int i = 0; i < stationCount; i++)
        {
            Vector3 spawnPos = Random.insideUnitSphere * (asteroidFieldRadius * 0.5f);
            GameObject prefab = currentProfile.stationPrefabs[Random.Range(0, currentProfile.stationPrefabs.Length)];
            Quaternion rotation = Random.rotation; 

            GameObject station = Instantiate(prefab, spawnPos, rotation, stationsParent);
            spawnedStationPositions.Add(spawnPos);
        
            Debug.Log($"[SectorGenerator] Станция {station.name} построена на координатах {spawnPos}");
        }
    }

    private void SpawnLootContainers()
    {
        if (currentProfile == null || currentProfile.lootPrefabs == null || currentProfile.lootPrefabs.Length == 0) return;

        int targetLootCount = Random.Range(currentProfile.minLootContainers, currentProfile.maxLootContainers + 1);
        if (targetLootCount == 0) return;

        Transform lootParent = new GameObject("--- LOOT CONTAINERS ---").transform;
        lootParent.SetParent(this.transform);

        Vector3 clusterCenter;
        if (spawnedStationPositions.Count > 0)
        {
            clusterCenter = spawnedStationPositions[Random.Range(0, spawnedStationPositions.Count)];
        }
        else
        {
            clusterCenter = Random.insideUnitSphere * (asteroidFieldRadius * 0.3f);
        }

        int spawnedCount = 0;
        int attempts = 0;
        int maxAttempts = targetLootCount * 5;

        while (spawnedCount < targetLootCount && attempts < maxAttempts)
        {
            attempts++;
            
            Vector3 randomPos = clusterCenter + Random.insideUnitSphere * currentProfile.lootClusterRadius;
            GameObject prefab = currentProfile.lootPrefabs[Random.Range(0, currentProfile.lootPrefabs.Length)];
            
            GameObject container = Instantiate(prefab, randomPos, Random.rotation, lootParent);
            
            MeshCollider mc = container.GetComponent<MeshCollider>();
            if (mc == null) mc = container.AddComponent<MeshCollider>();
            mc.convex = true;

            Rigidbody rb = container.GetComponent<Rigidbody>();
            if (rb == null) rb = container.AddComponent<Rigidbody>();

            rb.useGravity = false;
            rb.mass = Random.Range(200f, 500f); 
            rb.linearDamping = 0.5f;
            rb.angularDamping = 0.5f;

            spawnedCount++;
        }
    }
    #endregion

    #region Asteroids Generation
    void GenerateEyeOfTheStormForGroup(List<GameObject> modelsForGroup, Transform parent, Vector2 scaleRange, int attempts, int maxForThisGroup)
    {
        float fadeRange = asteroidFieldRadius - solidCoreRadius;
        int spawnedForThisGroup = 0;

        for (int i = 0; i < attempts; i++)
        {
            if (currentAsteroidsCount >= currentTargetAsteroids) break;
            if (spawnedForThisGroup >= maxForThisGroup) break;

            Vector3 randomPos = Random.insideUnitSphere * asteroidFieldRadius;
            bool isTooCloseToStation = false;
            foreach (Vector3 stationPos in spawnedStationPositions)
            {
                if (Vector3.Distance(randomPos, stationPos) < currentProfile.clearSpaceRadius)
                {
                    isTooCloseToStation = true;
                    break;
                }
            }   
            if (isTooCloseToStation) continue;
            
            float distFromCenter = randomPos.magnitude;
            float spawnChance = 0f;
         
            if (distFromCenter <= solidCoreRadius) spawnChance = 1f; 
            else
            {
                float normalizedDist = (distFromCenter - solidCoreRadius) / fadeRange;
                spawnChance = densityDropoffCurve.Evaluate(normalizedDist);
            }

            if (Random.value < spawnChance)
            {
                GameObject proto = modelsForGroup[Random.Range(0, modelsForGroup.Count)];
                SpawnOptimizedAsteroid(randomPos, proto, parent, scaleRange);
                spawnedForThisGroup++;
            }
        }
    }

    void SpawnOptimizedAsteroid(Vector3 pos, GameObject proto, Transform parent, Vector2 scaleRange)
    {
        GameObject asteroid = Instantiate(proto, pos, Random.rotation, parent);
        float scale = Random.Range(scaleRange.x, scaleRange.y);
        asteroid.transform.localScale = Vector3.one * scale;

        int oreTierIndex = -1; // Флаг для определения тира руды

        Renderer r = asteroid.GetComponentInChildren<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = masterAsteroidMaterial;
            
            int totalTextures = atlasColumns * atlasRows;
            int randomTexIndex = Random.Range(0, totalTextures);

            float scaleX = 1f / atlasColumns;
            float scaleY = 1f / atlasRows;

            int col = randomTexIndex % atlasColumns;
            int row = randomTexIndex / atlasColumns;
            int invertedRow = (atlasRows - 1) - row; 

            float offsetX = col * scaleX;
            float offsetY = invertedRow * scaleY;
            Vector4 uvTransform = new Vector4(scaleX, scaleY, offsetX, offsetY);

            Color currentOreColor = Color.black; 

            if (Random.value <= resourceSpawnChance)
            {
                // Метод теперь возвращает и цвет, и индекс руды в массиве (Тир)
                currentOreColor = GetRandomOreColor(out oreTierIndex);
            }

            r.GetPropertyBlock(propertyBlock);
            propertyBlock.SetVector(shaderUVPropertyName, uvTransform);
            propertyBlock.SetColor("_OreColor", currentOreColor); 
            r.SetPropertyBlock(propertyBlock);
        }

        if (addPhysicsToAsteroids)
        {
            MeshCollider mc = asteroid.GetComponent<MeshCollider>();
            if (mc == null) mc = asteroid.AddComponent<MeshCollider>();
            
            mc.convex = true; 

            Rigidbody rb = asteroid.GetComponent<Rigidbody>();
            if (rb == null) rb = asteroid.AddComponent<Rigidbody>();
            
            rb.useGravity = false; 
            rb.mass = Random.Range(asteroidMassRange.x, asteroidMassRange.y) * scale;
            rb.linearDamping = 0.5f; 
            rb.angularDamping = 0.5f; 
        }

        // === ИНТЕГРАЦИЯ СИСТЕМЫ ЛУТА ===
        if (oreTierIndex != -1) // Если астероид оказался рудным
        {
            LootHealth lootHealth = asteroid.AddComponent<LootHealth>();
            
            int credits = 0;
            // Определяем тир на основе позиции руды в массиве OreTypes в инспекторе
            // (Индекс 0 = 1 Тир, Индекс 1 = 2 Тир и т.д.)
            switch (oreTierIndex)
            {
                case 0: credits = Random.Range(5, 11); break; // Тир 1
                case 1: credits = Random.Range(3, 9); break;  // Тир 2
                case 2: credits = Random.Range(2, 6); break;  // Тир 3
                default: credits = Random.Range(1, 4); break; // Тир 4 и ниже
            }

            // Здоровье равно луту умноженному на 100.
            lootHealth.InitializeFromGenerator(credits * 100, credits, coinPrefab, asteroidExplosionPrefab);
        }
        // =================================

        currentAsteroidsCount++;
    }

    // Изменена сигнатура: теперь метод возвращает еще и индекс (Тир)
    Color GetRandomOreColor(out int oreTierIndex)
    {
        oreTierIndex = -1;
        if (oreTypes == null || oreTypes.Length == 0) return Color.black;

        float totalWeight = 0;
        foreach (var ore in oreTypes) totalWeight += ore.spawnWeight;

        float roll = Random.Range(0f, totalWeight);
        float currentWeight = 0;

        for (int i = 0; i < oreTypes.Length; i++)
        {
            currentWeight += oreTypes[i].spawnWeight;
            if (roll <= currentWeight) 
            {
                oreTierIndex = i; // Сохраняем индекс руды
                return oreTypes[i].oreColor;
            }
        }

        return Color.black;
    }

    List<GameObject> PickLimitedModelsFromSpecificList(GameObject[] availablePrefabs, int count)
    {
        List<GameObject> tempPool = new List<GameObject>(availablePrefabs);
        List<GameObject> result = new List<GameObject>();

        if (tempPool.Count == 0) return result;

        int finalCount = Mathf.Min(count, tempPool.Count);
        for (int i = 0; i < finalCount; i++)
        {
            int index = Random.Range(0, tempPool.Count);
            result.Add(tempPool[index]);
            tempPool.RemoveAt(index);
        }
        return result;
    }
    #endregion

    #region NPC Generation
    private void SpawnNpcs(Vector3 playerPosition)
    {
        if (currentProfile == null || currentProfile.npcSpawns == null || currentProfile.npcSpawns.Length == 0) return;

        int npcCount = Random.Range(currentProfile.minNpcs, currentProfile.maxNpcs + 1);
        
        for (int i = 0; i < npcCount; i++)
        {
            NpcProfile selectedProfile = GetRandomNpcProfile();
            
            // === ПРОВЕРЯЕМ, ЧТО МАССИВ НЕ ПУСТОЙ ===
            if (selectedProfile == null || selectedProfile.shipPrefabs == null || selectedProfile.shipPrefabs.Length == 0) continue;

            Vector3 spawnPosition = Vector3.zero;
            int safetyAttempts = 0;
            do
            {
                spawnPosition = Random.insideUnitSphere * currentProfile.asteroidFieldRadius;
                safetyAttempts++;
                if (safetyAttempts > 100)
                {
                    spawnPosition = playerPosition + Vector3.left * (currentProfile.safeNpcDistanceFromPlayer + 50f) + Random.insideUnitSphere * 20f;
                    break;
                }
            } 
            while (Vector3.Distance(spawnPosition, playerPosition) < currentProfile.safeNpcDistanceFromPlayer);

            // === ВЫБИРАЕМ РАНДОМНЫЙ ПРЕФАБ ИЗ ПРОФИЛЯ ===
            GameObject randomPrefabToSpawn = selectedProfile.shipPrefabs[Random.Range(0, selectedProfile.shipPrefabs.Length)];
            GameObject spawnedNpc = Instantiate(randomPrefabToSpawn, spawnPosition, Quaternion.identity);
            
            if (selectedProfile.loadRandomModules)
            {
                if (spawnedNpc.TryGetComponent(out ModuleLoader moduleLoader))
                {
                    moduleLoader.LoadRandomCompatibleModules();
                }
            }

            if (spawnedNpc.TryGetComponent(out FleetGameContent.Scripts.NpcFlightController flightCtrl))
                flightCtrl.InitializeFromProfile(selectedProfile);

            if (spawnedNpc.TryGetComponent(out FleetGameContent.Scripts.NpcGunsMainController gunsCtrl))
                gunsCtrl.InitializeFromProfile(selectedProfile);

            if (spawnedNpc.TryGetComponent(out FleetGameContent.Scripts.CargoStorage cargoCtrl))
            {
                int randomLoot = Random.Range(selectedProfile.minDropCredits, selectedProfile.maxDropCredits + 1);
                cargoCtrl.InitializeNpcLoot(randomLoot);
            }

            if (selectedProfile.statSource == NpcStatSource.OverrideInProfile)
            {
                if (spawnedNpc.TryGetComponent(out FleetGameContent.Scripts.Health healthCtrl))
                {
                    healthCtrl.InitializeNpcStats(selectedProfile.overrideMaxHealth, selectedProfile.overrideMaxShield, selectedProfile.shieldRegenerationPerSecond);
                }
            }

        }
    }
    

    private NpcProfile GetRandomNpcProfile()
    {
        float totalWeight = 0;
        foreach (var rule in currentProfile.npcSpawns) totalWeight += rule.spawnWeight;

        float roll = Random.Range(0f, totalWeight);
        float currentWeight = 0;

        foreach (var rule in currentProfile.npcSpawns)
        {
            currentWeight += rule.spawnWeight;
            if (roll <= currentWeight) return rule.npcProfile;
        }
        return null;
    }
    #endregion

    #region Utilities & Player Spawn
    private void PlacePlayerInSector()
    {
        Vector3 spawnPos = GetSafeSpawnPosition();
        playerShip.position = spawnPos;
        playerShip.LookAt(Vector3.zero); 
        Debug.Log($"<color=green>Игрок прибыл на окраину:</color> {spawnPos}");
    }

    public Vector3 GetSafeSpawnPosition()
    {
        Vector3 randomDirection = Random.onUnitSphere;
        float spawnRadius = asteroidFieldRadius + currentSafeSpawnDistance;
        return randomDirection * spawnRadius;
    }

    T GetRandom<T>(T[] array) => (array == null || array.Length == 0) ? default : array[Random.Range(0, array.Length)];
    #endregion
}
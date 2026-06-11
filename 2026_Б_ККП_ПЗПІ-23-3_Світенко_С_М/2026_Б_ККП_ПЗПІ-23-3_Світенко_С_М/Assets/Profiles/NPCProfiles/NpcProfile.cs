using UnityEngine;
using FleetGameContent.Scripts;

public enum NpcStatSource 
{ 
    UsePrefabStats, 
    OverrideInProfile 
}
[CreateAssetMenu(fileName = "NewNpcProfile", menuName = "SpaceGame/NPC Profile")]
public class NpcProfile : ScriptableObject
{
    [Header("Base Setup")]
    public string botName = "Space Bot";
    
    public GameObject[] shipPrefabs;
    
    public NpcBehaviorMode behaviorMode = NpcBehaviorMode.PvP;

    [Header("Module Settings")]
    public bool loadRandomModules = true;

    [Header("Stats (Health & Shields)")]
    public NpcStatSource statSource = NpcStatSource.UsePrefabStats;
    public int overrideMaxHealth = 1000;
    public int overrideMaxShield = 500;
    public int shieldRegenerationPerSecond = 10;

    [Header("AI & Flight (Flight Controller)")]
    public float optimalCombatDistance = 200f;
    public float combatOrientationAngle = 0f;
    public float fireAngleTolerance = 15f;
    [Range(0f, 1f)] public float panicHealthThreshold = 0.3f;

    [Header("Weapons (Guns Controller)")]
    public float sensorRadius = 2000f;
    public float maxFireRange = 1500f;
    public float minFireDelay = 1f;
    public float maxFireDelay = 2f;

    [Header("Loot & Rewards (Cargo Storage)")]
    public int minDropCredits = 10;
    public int maxDropCredits = 50;
}
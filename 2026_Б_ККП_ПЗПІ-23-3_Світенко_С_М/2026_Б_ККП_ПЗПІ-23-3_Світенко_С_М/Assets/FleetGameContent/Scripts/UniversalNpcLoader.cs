using UnityEngine;

namespace FleetGameContent.Scripts
{
    public class UniversalNpcLoader : MonoBehaviour
    {
        private enum NpcBehaviorSetting { Roaming, PvP, Random }
        private enum ShipLoadMode { ByIndex, Random }
        private enum NpcCombatSkills {Easy, Medium, Hard, Impossible}
        
        [Header("Ship load options")]
        [SerializeField] private GameObject[] npcPrefabs;
        [SerializeField] private ShipLoadMode shipLoadMode = ShipLoadMode.Random;
        [SerializeField] private int shipIndex;

        [Header("AI settings")]
        [SerializeField] private NpcBehaviorSetting npcBehaviorSetting;
        [SerializeField] private NpcCombatSkills npcCombatSkills;

        [Header("Loot Settings")]
        [SerializeField] private int minRandomCredits;
        [SerializeField] private int maxRandomCredits;
        
        private void Start()
        {
            int index;
            if (shipLoadMode == ShipLoadMode.Random) index = Random.Range(0, npcPrefabs.Length);
            else index = shipIndex;
            
            GameObject newShip = Instantiate(npcPrefabs[index], transform.position, Quaternion.identity);
            
            newShip.GetComponent<ModuleLoader>().LoadRandomCompatibleModules();
            
            NpcBehaviorMode behaviorMode;
            if (npcBehaviorSetting == NpcBehaviorSetting.Random) behaviorMode = Random.Range(0, 2) == 0 ? NpcBehaviorMode.Roaming : NpcBehaviorMode.PvP;
            else if (npcBehaviorSetting == NpcBehaviorSetting.Roaming) behaviorMode = NpcBehaviorMode.Roaming;
            else behaviorMode = NpcBehaviorMode.PvP;
            
            newShip.GetComponent<NpcFlightController>().SetBehaviorMode(behaviorMode);
            
            NpcGunsMainController npcGunsMainController = newShip.GetComponent<NpcGunsMainController>();
            if (npcCombatSkills == NpcCombatSkills.Easy)
            {
                npcGunsMainController.SetMinFireRange(1);
                npcGunsMainController.SetMaxFireRange(2);
                npcGunsMainController.SetAimUpdateInterval(1);
                npcGunsMainController.SetAccuracyErrorRadius(20);
            }
            else if (npcCombatSkills == NpcCombatSkills.Medium)
            {
                npcGunsMainController.SetMinFireRange(0.8f);
                npcGunsMainController.SetMaxFireRange(2);
                npcGunsMainController.SetAimUpdateInterval(0.5f);
                npcGunsMainController.SetAccuracyErrorRadius(10);
            }
            else if (npcCombatSkills == NpcCombatSkills.Hard)
            {
                npcGunsMainController.SetMinFireRange(0.5f);
                npcGunsMainController.SetMaxFireRange(2);
                npcGunsMainController.SetAimUpdateInterval(0.2f);
                npcGunsMainController.SetAccuracyErrorRadius(5);
            }
            else if (npcCombatSkills == NpcCombatSkills.Impossible)
            {
                npcGunsMainController.SetMinFireRange(0f);
                npcGunsMainController.SetMaxFireRange(2);
                npcGunsMainController.SetAimUpdateInterval(0.2f);
                npcGunsMainController.SetAccuracyErrorRadius(1);
            }
            
            int loot =  Random.Range(minRandomCredits, maxRandomCredits);
            newShip.GetComponent<CargoStorage>().PutCredits(loot);
        }
    }
}

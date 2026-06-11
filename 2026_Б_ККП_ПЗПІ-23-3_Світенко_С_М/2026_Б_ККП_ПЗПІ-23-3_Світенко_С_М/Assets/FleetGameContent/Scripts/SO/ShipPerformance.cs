using UnityEngine;

namespace FleetGameContent.Scripts.SO
{
    [CreateAssetMenu(fileName = "ShipPerformance", menuName = "Fleet data/Ship performance")]
    public class ShipPerformance : ScriptableObject
    {
        [field: SerializeField] public int Id { get; private set; }
        
        [field: Space(15)]
        [field: SerializeField] public GameObject PrefabReference { get; private set; }
        
        [field: Space(15)]
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public string Manufacturer { get; private set; }
        [field: TextArea] [field: SerializeField] public string Description { get; private set; }
        [field: TextArea] [field: SerializeField] public string Specifications { get; private set; }
        [field: SerializeField] public int priceCredits;
    }
}

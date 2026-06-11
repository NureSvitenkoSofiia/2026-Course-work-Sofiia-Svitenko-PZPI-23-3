using UnityEngine;

[CreateAssetMenu(fileName = "NewLocation", menuName = "Map/Location")]
public class MapLocation : ScriptableObject
{
    public string locationName;
    public string sceneToLoad; // Имя сцены для загрузки
    public Vector2 mapCoordinates; // Координаты X и Y на глобальной карте
    
    [Header("Сложность и Тип")]
    public int difficultyLevel; // 1 - зелёная, 2 - жёлтая, 3 - красная
    public bool isTemporaryEvent; // Для гуманитарных грузов или разбитых самолетов
    public float eventDurationSeconds; // Сколько "живет" локация

    [Header("Лут")]
    public string[] possibleLootTags; 
}
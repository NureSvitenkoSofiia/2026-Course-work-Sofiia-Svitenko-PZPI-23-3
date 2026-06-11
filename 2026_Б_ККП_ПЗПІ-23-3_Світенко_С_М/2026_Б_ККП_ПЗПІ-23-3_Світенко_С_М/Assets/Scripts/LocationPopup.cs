using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement; 

public class LocationPopup : MonoBehaviour
{
    public static LocationPopup Instance; 
    [Header("Загрузчик")]
    public UI.Scripts.SceneLoader myLoader;
    [Header("Ссылки на элементы окна")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public Button flyButton; 

    [Header("Элементы сложности (Черепки)")]
    public GameObject[] skulls; 

    // Наша "флешка" с данными текущей локации
    private SectorProfile currentProfile;

    private Color transparentWhite = new Color(1f, 1f, 1f, 0.3f); 

    void Awake()
    {
        Instance = this;
        if (flyButton != null) flyButton.onClick.AddListener(FlyToLocation);
        gameObject.SetActive(false);
    }

    // ТЕПЕРЬ ПРИНИМАЕМ ТОЛЬКО ПРОФИЛЬ СЕКТОРА
    public void ShowInfo(SectorProfile profile)
    {
        if (profile == null) return;
        
        currentProfile = profile; // Запоминаем профиль

        // 1. Настраиваем тексты
        titleText.text = profile.locationName;
        
        string zoneTypeStyle = profile.isPvPZone ? "<color=red><b>Pv P</b></color>" : "<color=green><b>PvE</b></color>";
        descriptionText.text = $"{profile.generalDescription}\n\n" +
                               $"<b>Resources:</b> {profile.spawningResources}\n" +
                               $"<b>Mode:</b> {zoneTypeStyle}";

        // 2. Настраиваем черепки (сложность)
        foreach (var skull in skulls) { skull.SetActive(true); }
        
        // Убрали приставку MapPin. перед Difficulty
        switch (profile.locationDifficulty)
        {
            case Difficulty.Easy:
                SetSkullColor(0, Color.green); SetSkullColor(1, transparentWhite); SetSkullColor(2, transparentWhite); break;
            case Difficulty.Normal:
                SetSkullColor(0, Color.yellow); SetSkullColor(1, Color.yellow); SetSkullColor(2, transparentWhite); break;
            case Difficulty.Hard:
                SetSkullColor(0, Color.red); SetSkullColor(1, Color.red); SetSkullColor(2, Color.red); break;
        }
        
        gameObject.SetActive(true);
    }

    void SetSkullColor(int index, Color newColor)
    {
        if (index < skulls.Length && skulls[index] != null)
        {
            Image skullImage = skulls[index].GetComponent<Image>();
            if (skullImage != null) skullImage.color = newColor; 
        }
    }

    void FlyToLocation()
    {
        if (currentProfile == null) return;
        
        LevelTransferData.CurrentSector = currentProfile;
        LevelTransferData.Seed = Random.Range(1000, 999999); 

        if (myLoader != null)
        {
            // Передаем имя сцены из профиля в лоадер!
            myLoader.LoadSceneFromProfile(currentProfile.sceneToLoad);
        }
        else
        {
            SceneManager.LoadScene(currentProfile.sceneToLoad);
        }
    }

    public void ClosePopup()
    {
        gameObject.SetActive(false);
    }
}
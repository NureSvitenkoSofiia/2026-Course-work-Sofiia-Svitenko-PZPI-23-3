using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement; // <--- Добавили для загрузки сцен

public class MapPin : MonoBehaviour
{
    public enum PinType { Hub, ResourceLocation }
    [Header("Загрузчик для Хаба")]
    public UI.Scripts.SceneLoader myLoader;
    [Header("Тип этой локации")]
    public PinType pinType = PinType.ResourceLocation;

    [Header("Профиль локации")]
    public SectorProfile profile; 

    [Header("UI Ссылки")]
    public TextMeshProUGUI nameLabel;

    void Start()
    {
        if (nameLabel != null && profile != null) 
        {
            nameLabel.text = profile.locationName;
        }
    }

    public void OnPinClick()
    {
        if (profile == null) return;

        if (pinType == PinType.Hub)
        {
            if (myLoader != null)
            {
                myLoader.LoadSceneFromProfile(profile.sceneToLoad);
            }
            return; 
        }

        if (pinType == PinType.ResourceLocation)
        {
            if (LocationPopup.Instance != null)
            {
                // Передаем весь профиль целиком во всплывающее окно
                LocationPopup.Instance.ShowInfo(profile);
                
                if (MapZoom.Instance != null)
                {
                    MapZoom.Instance.FocusOnPin(GetComponent<RectTransform>());
                }
            }
        }
    }
}
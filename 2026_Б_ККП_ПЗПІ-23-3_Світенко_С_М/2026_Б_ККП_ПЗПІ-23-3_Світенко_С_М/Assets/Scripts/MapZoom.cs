using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class MapZoom : MonoBehaviour
{
    public static MapZoom Instance; 

    [Header("Настройки скорости")]
    public float zoomSpeedMobile = 0.005f; 
    public float zoomSpeedMouse = 0.001f; 
    
    [Header("Ограничения (Лимиты)")]
    public float minZoom = 0.5f;           
    public float maxZoom = 2f;             

    private RectTransform mapRect;
    private Coroutine focusCoroutine;

    void Awake()
    {
        Instance = this;
        mapRect = GetComponent<RectTransform>();
    }

    void Update()
    {
        // УМНАЯ ОТМЕНА: Если игрок сам коснулся экрана или крутит колесико, отменяем авто-полет камеры
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) StopFocus();
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) StopFocus();

        // 1. ЗУМ КОЛЕСИКОМ
        if (Mouse.current != null)
        {
            Vector2 scroll = Mouse.current.scroll.ReadValue();
            if (scroll.y != 0)
            {
                StopFocus();
                ZoomMap(scroll.y * zoomSpeedMouse);
            }
        }

        // 2. ЗУМ ПАЛЬЦАМИ
        if (Touchscreen.current != null && Touchscreen.current.touches.Count >= 2)
        {
            var touch0 = Touchscreen.current.touches[0];
            var touch1 = Touchscreen.current.touches[1];

            if (touch0.isInProgress && touch1.isInProgress)
            {
                StopFocus();
                Vector2 touch0PrevPos = touch0.position.ReadValue() - touch0.delta.ReadValue();
                Vector2 touch1PrevPos = touch1.position.ReadValue() - touch1.delta.ReadValue();

                float prevMagnitude = (touch0PrevPos - touch1PrevPos).magnitude;
                float currentMagnitude = (touch0.position.ReadValue() - touch1.position.ReadValue()).magnitude;

                ZoomMap((currentMagnitude - prevMagnitude) * zoomSpeedMobile);
            }
        }

        // 3. ЗУМ КЛАВИАТУРОЙ
        if (Keyboard.current != null)
        {
            if (Keyboard.current.minusKey.isPressed || Keyboard.current.numpadMinusKey.isPressed) { StopFocus(); ZoomMap(-0.01f); }
            if (Keyboard.current.equalsKey.isPressed || Keyboard.current.numpadPlusKey.isPressed) { StopFocus(); ZoomMap(0.01f); }
        }
    }

    void ZoomMap(float increment)
    {
        if (mapRect == null) return;
        Vector3 scale = mapRect.localScale;
        scale += new Vector3(increment, increment, 0);
        scale.x = Mathf.Clamp(scale.x, minZoom, maxZoom);
        scale.y = Mathf.Clamp(scale.y, minZoom, maxZoom);
        scale.z = 1f; 
        mapRect.localScale = scale;
    }

    // --- БЕЗОПАСНЫЙ ФОКУС (Работает через мировые координаты) ---
    public void FocusOnPin(RectTransform pin, float targetZoomLevel = 1.3f) // 1.3f - комфортное приближение
    {
        if (focusCoroutine != null) StopCoroutine(focusCoroutine);
        focusCoroutine = StartCoroutine(FocusRoutine(pin, targetZoomLevel));
    }

    public void StopFocus()
    {
        if (focusCoroutine != null) StopCoroutine(focusCoroutine);
    }

    IEnumerator FocusRoutine(RectTransform pin, float targetZoomLevel)
    {
        targetZoomLevel = Mathf.Clamp(targetZoomLevel, minZoom, maxZoom);
        Vector3 targetScale = new Vector3(targetZoomLevel, targetZoomLevel, 1f);
        
        // Центр Canvas'а (то есть центр твоего экрана)
        Vector3 screenCenter = mapRect.parent.position; 

        // Выполняем плавный полет, пока не долетим
        while (Vector3.Distance(mapRect.localScale, targetScale) > 0.005f || Vector3.Distance(pin.position, screenCenter) > 0.05f)
        {
            // 1. Плавно зумим
            mapRect.localScale = Vector3.Lerp(mapRect.localScale, targetScale, Time.deltaTime * 6f);
            
            // 2. Плавно смещаем карту на разницу между центром экрана и пином
            Vector3 offset = screenCenter - pin.position;
            offset.z = 0; 
            mapRect.position = Vector3.Lerp(mapRect.position, mapRect.position + offset, Time.deltaTime * 6f);

            yield return null;
        }
    }
}
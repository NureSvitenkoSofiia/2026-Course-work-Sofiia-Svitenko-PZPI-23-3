using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace UI.Scripts
{
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] private string targetSceneName;
        [SerializeField] private float panelAnimSpeed = 2f; 
        [SerializeField] private Image panel; 
        [SerializeField] private GameObject progressBarObj; 

        public void LoadScene()
        {
            SetHighestSortingOrder();
            StartCoroutine(LoadSceneRoutine());
        }
        public void LoadSceneFromProfile(string sceneNameFromProfile)
        {
            targetSceneName = sceneNameFromProfile;
            LoadScene(); 
        }
        private void SetHighestSortingOrder()
        {
            Canvas myCanvas = GetComponentInParent<Canvas>();
            
            if (myCanvas == null)
            {
                Debug.LogWarning("SceneLoader не находится внутри Canvas!");
                return;
            }
            
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            int maxOrder = -int.MaxValue;

            foreach (Canvas canvas in allCanvases)
            {
                if (canvas != myCanvas && canvas.sortingOrder > maxOrder)
                {
                    maxOrder = canvas.sortingOrder;
                }
            }
            
            if (maxOrder != -int.MaxValue)
            {
                myCanvas.sortingOrder = maxOrder + 1;
            }
        }

        private IEnumerator LoadSceneRoutine()
        {
            // Убеждаемся, что панель активна перед началом анимации
            panel.gameObject.SetActive(true);
            
            // Задаем стартовую прозрачность (0)
            Color color = panel.color;
            color.a = 0f;
            panel.color = color;

            // --- ЭТАП 1: АНИМАЦИЯ ПАНЕЛИ ---
            // Крутим цикл, пока альфа не достигнет 1
            while (color.a < 1f)
            {
                color.a += Time.deltaTime * panelAnimSpeed;
                panel.color = color;
                yield return null; // Ждем следующего кадра, чтобы не заморозить игру
            }

            // Жестко фиксируем альфу на 1, чтобы избежать погрешностей (например, 1.00001)
            color.a = 1f;
            panel.color = color;

            // --- ЭТАП 2: ВКЛЮЧЕНИЕ ПРОГРЕСС-БАРА ---
            if (progressBarObj != null)
            {
                progressBarObj.SetActive(true);
            }

            // --- ЭТАП 3: АСИНХРОННАЯ ЗАГРУЗКА СЦЕНЫ ---
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetSceneName);

            // Ждем, пока сцена полностью загрузится
            while (asyncLoad is { isDone: false })
            {
                // Здесь можно получать asyncLoad.progress (от 0 до 0.9) 
                // и передавать его в UI-слайдер прогресс-бара, если нужно.
                yield return null;
            }
        }
    }
}
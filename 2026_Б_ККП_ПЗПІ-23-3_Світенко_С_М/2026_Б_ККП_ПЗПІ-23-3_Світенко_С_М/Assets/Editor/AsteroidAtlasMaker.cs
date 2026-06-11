using UnityEngine;
using UnityEditor;
using System.IO;

public class AsteroidAtlasMaker : EditorWindow
{
    // Теперь массив ровно на 4 текстуры
    public Texture2D[] textures = new Texture2D[4]; 
    public int textureResolution = 512; 

    // Обновили название в меню
    [MenuItem("Tools/Asteroid Atlas Maker (2x2)")]
    public static void ShowWindow()
    {
        GetWindow<AsteroidAtlasMaker>("Atlas Maker");
    }

    void OnGUI()
    {
        GUILayout.Label("Генератор Атласа Астероидов (2x2)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Убедитесь, что у всех 4 текстур стоит галочка 'Read/Write Enabled' в настройках импорта!", MessageType.Warning);

        textureResolution = EditorGUILayout.IntField("Размер одной картинки (px)", textureResolution);

        GUILayout.Space(10);

        // Отрисовываем 4 слота
        for (int i = 0; i < 4; i++)
        {
            textures[i] = (Texture2D)EditorGUILayout.ObjectField($"Текстура {i + 1}", textures[i], typeof(Texture2D), false);
        }

        GUILayout.Space(20);

        if (GUILayout.Button("СГЕНЕРИРОВАТЬ АТЛАС 2x2", GUILayout.Height(40)))
        {
            GenerateAtlas();
        }
    }

    void GenerateAtlas()
    {
        // Сетка 2 на 2
        int cols = 2; 
        int rows = 2; 
        
        Texture2D atlas = new Texture2D(textureResolution * cols, textureResolution * rows, TextureFormat.RGBA32, false);

        for (int i = 0; i < 4; i++)
        {
            if (textures[i] == null)
            {
                Debug.LogError($"[Atlas Maker] Ошибка: Текстура {i + 1} не назначена!");
                return;
            }

            if (textures[i].width != textureResolution || textures[i].height != textureResolution)
            {
                Debug.LogError($"[Atlas Maker] Ошибка: Текстура {i + 1} имеет неправильный размер! Ожидается {textureResolution}x{textureResolution}.");
                return;
            }

            int col = i % cols;
            int row = i / cols;
            int invertedRow = (rows - 1) - row; 

            Color[] pixels = textures[i].GetPixels();
            atlas.SetPixels(col * textureResolution, invertedRow * textureResolution, textureResolution, textureResolution, pixels);
        }

        atlas.Apply();

        byte[] bytes = atlas.EncodeToPNG();
        // Сохраняем с новым именем
        string path = Application.dataPath + "/AsteroidAtlas_2x2_Generated.png";
        File.WriteAllBytes(path, bytes);
        
        AssetDatabase.Refresh(); 
        Debug.Log("<color=green>УСПЕХ!</color> Идеальный квадратный атлас 2x2 сохранен в корне папки Assets.");
    }
}
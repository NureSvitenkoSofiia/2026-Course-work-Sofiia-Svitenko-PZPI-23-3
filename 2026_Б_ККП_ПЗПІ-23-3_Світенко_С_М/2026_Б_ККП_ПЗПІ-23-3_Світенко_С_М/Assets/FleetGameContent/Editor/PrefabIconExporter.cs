using System.IO;
using UnityEditor;
using UnityEngine;

namespace FleetGameContent.Editor
{
    public class PrefabIconExporter : EditorWindow
    {
        private Object _databaseAsset;
        private string _exportPath = "Assets/FleetGameContent/Icons";

        [MenuItem("Tools/Export Fleet Icons")]
        public static void ShowWindow()
        {
            // Открываем окно настроек
            GetWindow<PrefabIconExporter>("Icon Exporter");
        }

        private void OnEnable()
        {
            // Пытаемся автоматически загрузить вашу БД по умолчанию
            if (_databaseAsset == null)
            {
                _databaseAsset = AssetDatabase.LoadAssetAtPath<Object>("Assets/FleetGameContent/DB/Database.asset");
            }
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            GUILayout.Label("Настройки экспорта иконок", EditorStyles.boldLabel);
            
            // Поле для перетаскивания базы данных
            _databaseAsset = EditorGUILayout.ObjectField("Database Asset", _databaseAsset, typeof(ScriptableObject), false);
            
            GUILayout.Space(5);
            _exportPath = EditorGUILayout.TextField("Папка для сохранения", _exportPath);

            GUILayout.Space(15);
            
            if (GUILayout.Button("Сгенерировать иконки", GUILayout.Height(30)))
            {
                if (_databaseAsset == null)
                {
                    EditorUtility.DisplayDialog("Ошибка", "Пожалуйста, укажите файл базы данных (Database) в поле выше.", "ОК");
                    return;
                }
                
                ExportIconsFromDatabase(_databaseAsset, _exportPath);
            }
        }

        private void ExportIconsFromDatabase(Object db, string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            int count = 0;
            SerializedObject dbObj = new SerializedObject(db);
            
            // Имена массивов в вашем Database.cs с учетом [field: SerializeField]
            string[] arrayNames = { 
                "<Ships>k__BackingField", 
                "<Engines>k__BackingField", 
                "<Guns>k__BackingField", 
                "<Shields>k__BackingField" 
            };

            // Проходим по каждому массиву в базе данных
            foreach (string arrayName in arrayNames)
            {
                SerializedProperty arrayProp = dbObj.FindProperty(arrayName);
                if (arrayProp != null && arrayProp.isArray)
                {
                    for (int i = 0; i < arrayProp.arraySize; i++)
                    {
                        SerializedProperty itemProp = arrayProp.GetArrayElementAtIndex(i);
                        if (itemProp.objectReferenceValue != null)
                        {
                            if (ExportIconFromItem(itemProp.objectReferenceValue, path))
                            {
                                count++;
                            }
                        }
                    }
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Icon Exporter] Успех! Экспортировано иконок: {count} в {path}");
        }

        private bool ExportIconFromItem(Object item, string path)
        {
            SerializedObject itemObj = new SerializedObject(item);
            
            // Ищем префаб внутри конкретного модуля
            SerializedProperty prefabProp = itemObj.FindProperty("<PrefabReference>k__BackingField") ?? itemObj.FindProperty("PrefabReference");

            if (prefabProp != null && prefabProp.objectReferenceValue != null)
            {
                GameObject prefab = prefabProp.objectReferenceValue as GameObject;
                if (prefab != null)
                {
                    Texture2D preview = null;
                    int attempts = 0;
                    
                    // Unity рендерит превью асинхронно, иногда нужно подождать
                    while (preview == null && attempts < 100)
                    {
                        preview = AssetPreview.GetAssetPreview(prefab);
                        System.Threading.Thread.Sleep(15);
                        attempts++;
                    }

                    if (preview != null)
                    {
                        byte[] bytes = preview.EncodeToPNG();
                        string fileName = $"{item.name}.png"; 
                        File.WriteAllBytes(Path.Combine(path, fileName), bytes);
                        return true;
                    }
                    else
                    {
                        Debug.LogWarning($"[Icon Exporter] Не удалось отрендерить превью для префаба: {prefab.name}");
                    }
                }
            }
            return false;
        }
    }
}
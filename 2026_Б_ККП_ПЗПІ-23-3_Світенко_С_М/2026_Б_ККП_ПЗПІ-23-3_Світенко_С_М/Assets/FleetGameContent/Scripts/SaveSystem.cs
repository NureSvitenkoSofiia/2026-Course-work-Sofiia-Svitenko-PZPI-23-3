using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace FleetGameContent.Scripts
{
    // ==========================================
    // СТРУКТУРЫ ДЛЯ КОНФИГА КОРАБЛЯ
    // ==========================================
    [Serializable]
    public class ModuleSaveData
    {
        public string slotType; // "Engine", "Guns", "Shields" и т.д.
        public int[] moduleIds; // Массив ID. Для движка будет 1 элемент, для пушек - несколько.

        public ModuleSaveData(string slotType, int[] moduleIds)
        {
            this.slotType = slotType;
            this.moduleIds = moduleIds;
        }
    }

    [Serializable]
    public class ShipConfigData
    {
        public int shipId;
        public List<ModuleSaveData> installedModules = new List<ModuleSaveData>();
    }

    // ==========================================
    // СТРУКТУРЫ ДЛЯ ПРОФИЛЯ ИГРОКА (ЭКОНОМИКА)
    // ==========================================
    [Serializable]
    public class PurchasedCategory
    {
        public string category; // Тип: "Ships", "Engines", "Guns", "Shields"
        public List<int> purchasedIds = new List<int>();

        public PurchasedCategory(string category)
        {
            this.category = category;
        }
    }

    [Serializable]
    public class PlayerProfileData
    {
        public int mainCredits;  // Кредиты в ангаре (безопасные)
        public int cargoCredits; // Кредиты в трюме (могут отобрать)
        
        public List<PurchasedCategory> purchasedCategories = new List<PurchasedCategory>();
    }

    // ==========================================
    // МЕНЕДЖЕР СОХРАНЕНИЙ
    // ==========================================
    public static class ShipConfigManager
    {
        private const string ConfigSaveKey = "Fleet_ActiveShipConfig";
        private const string ProfileSaveKey = "Fleet_PlayerProfile";
        private const string CryptoKey = "S0meS3cr3tSp4ceK3y"; 

        // --------------------------------------------------
        // ЛОГИКА КОНФИГА КОРАБЛЯ (ОСТАЛАСЬ БЕЗ ИЗМЕНЕНИЙ)
        // --------------------------------------------------
        public static void SaveConfig(ShipConfigData config)
        {
            string json = JsonUtility.ToJson(config);
            PlayerPrefs.SetString(ConfigSaveKey, Encrypt(json));
            PlayerPrefs.Save();
            Debug.Log("[ShipConfigManager] Configuration saved successfully.");
        }

        public static ShipConfigData LoadConfig()
        {
            if (!PlayerPrefs.HasKey(ConfigSaveKey)) return null; 

            try 
            {
                string decrypted = Decrypt(PlayerPrefs.GetString(ConfigSaveKey));
                return JsonUtility.FromJson<ShipConfigData>(decrypted);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShipConfigManager] Failed to load config: {e.Message}");
                return null;
            }
        }

        // --------------------------------------------------
        // ЛОГИКА ПРОФИЛЯ ИГРОКА (ЭКОНОМИКА И КРАФТ)
        // --------------------------------------------------
        public static void SaveProfile(PlayerProfileData profile)
        {
            string json = JsonUtility.ToJson(profile);
            PlayerPrefs.SetString(ProfileSaveKey, Encrypt(json));
            PlayerPrefs.Save();
        }

        public static PlayerProfileData LoadProfile()
        {
            if (!PlayerPrefs.HasKey(ProfileSaveKey)) 
            {
                // Если профиля нет, создаем новый (можно сразу выдать стартовый капитал)
                return new PlayerProfileData { mainCredits = 0, cargoCredits = 0 }; 
            }

            try 
            {
                string decrypted = Decrypt(PlayerPrefs.GetString(ProfileSaveKey));
                return JsonUtility.FromJson<PlayerProfileData>(decrypted);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShipConfigManager] Failed to load profile: {e.Message}");
                return new PlayerProfileData();
            }
        }

        // --- УДОБНЫЕ МЕТОДЫ-ПОМОЩНИКИ ДЛЯ РАБОТЫ С ЭКОНОМИКОЙ ---

        // Перенос кредитов из трюма в ангар (вызывать при успешном возвращении на базу)
        public static void SecureCargoCredits()
        {
            var profile = LoadProfile();
            if (profile.cargoCredits > 0)
            {
                profile.mainCredits += profile.cargoCredits;
                profile.cargoCredits = 0;
                SaveProfile(profile);
                Debug.Log($"[ShipConfigManager] Груз сохранен! Текущий баланс: {profile.mainCredits}");
            }
        }

        // Потеря кредитов из трюма (вызывать при смерти/уничтожении корабля)
        public static void LoseCargoCredits()
        {
            var profile = LoadProfile();
            profile.cargoCredits = 0;
            SaveProfile(profile);
            Debug.Log("[ShipConfigManager] Груз потерян!");
        }

        // Проверка: куплен ли предмет?
        public static bool IsItemPurchased(string category, int id)
        {
            var profile = LoadProfile();
            var cat = profile.purchasedCategories.FirstOrDefault(c => c.category == category);
            
            if (cat != null) return cat.purchasedIds.Contains(id);
            return false;
        }

        // Добавить предмет в купленные
        public static void PurchaseItem(string category, int id)
        {
            var profile = LoadProfile();
            var cat = profile.purchasedCategories.FirstOrDefault(c => c.category == category);
            
            if (cat == null)
            {
                cat = new PurchasedCategory(category);
                profile.purchasedCategories.Add(cat);
            }

            if (!cat.purchasedIds.Contains(id))
            {
                cat.purchasedIds.Add(id);
                SaveProfile(profile);
            }
        }

        // --------------------------------------------------
        // ШИФРОВАНИЕ
        // --------------------------------------------------
        private static string Encrypt(string data)
        {
            string xored = ApplyXor(data);
            byte[] bytes = Encoding.UTF8.GetBytes(xored);
            return Convert.ToBase64String(bytes);
        }

        private static string Decrypt(string data)
        {
            byte[] bytes = Convert.FromBase64String(data);
            string xored = Encoding.UTF8.GetString(bytes);
            return ApplyXor(xored);
        }

        private static string ApplyXor(string text)
        {
            StringBuilder result = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                result.Append((char)(text[i] ^ CryptoKey[i % CryptoKey.Length]));
            }
            return result.ToString();
        }
    }
}
// ============================================================================
// GRINNERS — профиль игрока и сохранения (JSON в persistentDataPath).
// Профиль: ник, ID, статистика, секрету, unlocks, косметика, настройки.
// Никаких покупок за реальные деньги — вся валюта зарабатывается в игре.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Grinner
{
    [Serializable]
    public class GameSettings
    {
        public float sensL = 1.0f;        // чувствительность левого джойстика
        public float sensR = 1.0f;        // правого
        public float stickScale = 1.0f;   // размер джойстиков
        [Range(0.15f, 1f)] public float stickOpacity = 0.75f;
        public float camSens = 1.0f;
        public bool camInvert = false;
        public int qualityIndex = 2;      // 0..6 (Very Low..Ultimate); маппинг Низкая/Средняя/Высокая/Макс
        public int fpsCap = 60;           // 0 = без ограничения
        [Range(0f, 1f)] public float masterVol = 1f;
        [Range(0f, 1f)] public float musicVol = 0.7f;
        [Range(0f, 1f)] public float sfxVol = 1f;
        public bool vibration = true;
        public float stickLx = 0.17f, stickLy = 0.20f; // позиции джойстиков (норм. координаты экрана)
        public float stickRx = 0.83f, stickRy = 0.20f;
        public int uiScale = 0;           // 0 — авто
        public string masterHost = "127.0.0.1"; // мастер-сервер поиска комнат (Server/)
        public int masterPort = 7777;
    }

    [Serializable]
    public class MapStat
    {
        public string mapId;
        public int races = 0;
        public long bestRaceMs = -1;
        public int collected = 0;
    }

    [Serializable]
    public class PlayerProfile
    {
        public string nick = "";
        public string id = "";
        public long createdUnix = 0;

        public float playSeconds = 0f;
        public int jumps = 0;
        public int pushes = 0;
        public float climbMeters = 0f;
        public float distanceMeters = 0f;
        public int bananasEarnedTotal = 0;
        public int bananas = 0;                 // валюта (только зарабатывается)
        public int gamesPlayed = 0;
        public int wins = 0;
        public int secretsFound = 0;

        public List<string> secretsFoundIds = new List<string>();   // "mapId:spotId"
        public List<string> mapsVisited = new List<string>();
        public List<string> unlockedAccessories = new List<string>();
        public List<string> achievements = new List<string>();
        public List<MapStat> mapStats = new List<MapStat>();

        // внешность
        public string bodyColor = "#ECEAF4";
        public string headColor = "#ECEAF4";
        public string handColor = "#DCD9E8";
        public string faceColor = "#14141C";
        public int eyeStyle = 0;
        public int grinStyle = 0;
        public List<string> equipped = new List<string>();
        public List<string> friends = new List<string>();
        public long bestParkourMs = -1;

        public GameSettings settings = new GameSettings();
    }

    public static class SaveSystem
    {
        public static PlayerProfile Profile;
        public static bool Exists;

        static string FilePath => Path.Combine(Application.persistentDataPath, "profile.json");
        static string BackupPath => Path.Combine(Application.persistentDataPath, "profile_backup.json");

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    Profile = JsonUtility.FromJson<PlayerProfile>(json);
                    Exists = true;
                }
                else if (File.Exists(BackupPath))
                {
                    Profile = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(BackupPath));
                    Exists = Profile != null && !string.IsNullOrEmpty(Profile.nick);
                }
                if (Profile == null)
                {
                    Profile = new PlayerProfile();
                    Profile.id = NewId();
                    Exists = false;
                }
                EnsureDefaults(Profile);
            }
            catch (Exception e)
            {
                Debug.LogError("[Grinner] ошибка загрузки профиля: " + e);
                Profile = new PlayerProfile { id = NewId() };
                Exists = false;
            }
        }

        static void EnsureDefaults(PlayerProfile p)
        {
            if (p.settings == null) p.settings = new GameSettings();
            if (p.equipped == null) p.equipped = new List<string>();
            if (p.unlockedAccessories == null) p.unlockedAccessories = new List<string>();
            if (p.achievements == null) p.achievements = new List<string>();
            if (p.friends == null) p.friends = new List<string>();
            if (p.secretsFoundIds == null) p.secretsFoundIds = new List<string>();
            if (p.mapsVisited == null) p.mapsVisited = new List<string>();
            if (p.mapStats == null) p.mapStats = new List<MapStat>();
        }

        public static void Save()
        {
            if (Profile == null) return;
            try
            {
                string json = JsonUtility.ToJson(Profile, true);
                if (File.Exists(FilePath))
                {
                    try { File.Copy(FilePath, BackupPath, true); } catch { }
                }
                File.WriteAllText(FilePath, json);
            }
            catch (Exception e) { Debug.LogError("[Grinner] ошибка сохранения: " + e); }
        }

        public static void CreateProfile(string nick)
        {
            Profile = new PlayerProfile
            {
                nick = nick.Trim(),
                id = NewId(),
                createdUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            EnsureDefaults(Profile);
            Exists = true;
            Save();
        }

        public static string NewId()
        {
            // короткий уникальный ID для отображения/ID-приглашений
            var g = Guid.NewGuid().ToString("N");
            return g.Substring(0, 8).ToUpperInvariant();
        }

        public static MapStat GetMapStat(string mapId)
        {
            foreach (var m in Profile.mapStats) if (m.mapId == mapId) return m;
            var nm = new MapStat { mapId = mapId };
            Profile.mapStats.Add(nm);
            return nm;
        }

        public static void AddFriend(string nick)
        {
            nick = (nick ?? "").Trim();
            if (nick.Length == 0 || Profile.friends.Contains(nick)) return;
            Profile.friends.Add(nick);
            Save();
        }

        public static void RemoveFriend(string nick)
        {
            if (Profile.friends.Remove(nick)) Save();
        }
    }
}

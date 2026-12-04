// ============================================================================
// GRINNERS — прогрессия: бананы (валюта, только зарабатывается!), разблокировки,
// достижения-задания, секреты. Всё бесплатно: контент открывается игрой.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Grinner
{
    public class Progression : MonoBehaviour
    {
        public static Progression I { get; private set; }

        public event Action<int> OnBananasChanged;
        public event Action<string> OnToast;          // уведомление сверху экрана
        public event Action<string> OnUnlocked;       // id аксессуара
        public event Action<string> OnSecretFound;    // "mapId:spotId"

        public class ChallengeDef
        {
            public string id, title, desc;
            public int rewardBananas;
            public string rewardAcc;
            public Func<PlayerProfile, float> progress; // 0..1
            public string ProgressText(PlayerProfile p)
            {
                float v = progress(p);
                return Mathf.Clamp01(v).ToString("P0");
            }
        }

        static List<ChallengeDef> challenges;

        public static List<ChallengeDef> Challenges()
        {
            if (challenges != null) return challenges;
            challenges = new List<ChallengeDef>();
            void Add(string id, string title, string desc, int bananas, string acc, Func<PlayerProfile, float> prog)
                => challenges.Add(new ChallengeDef { id = id, title = title, desc = desc, rewardBananas = bananas, rewardAcc = acc, progress = prog });

            Add("push50", "Первый заход", "Толкнись 50 раз руками", 20, null, p => p.pushes / 50f);
            Add("push250", "Кенгуру", "Толкнись 250 раз", 50, null, p => p.pushes / 250f);
            Add("push1000", "Мастер отталкивания", "Толкнись 1000 раз", 120, "acc_glow_stick", p => p.pushes / 1000f);
            Add("jump100", "Попрыгун", "Прыгни 100 раз", 20, null, p => p.jumps / 100f);
            Add("jump500", "Кангуру-про", "Прыгни 500 раз", 60, null, p => p.jumps / 500f);
            Add("climb100", "Скалолаз", "Взберись на 100 метров", 30, null, p => p.climbMeters / 100f);
            Add("climb500", "Паук", "Взберись на 500 метров", 100, "acc_horns", p => p.climbMeters / 500f);
            Add("secret5", "Любопытный", "Найди 5 секретов", 30, null, p => p.secretsFound / 5f);
            Add("secret20", "Искатель", "Найди 20 секретов", 80, "acc_crown", p => p.secretsFound / 20f);
            Add("secret50", "Легенда тайн", "Найди 50 секретов", 200, "acc_halo", p => p.secretsFound / 50f);
            Add("play30", "Завсегдатай", "Наиграй 30 минут", 30, null, p => p.playSeconds / 1800f);
            Add("play120", "Свой в доске", "Наиграй 2 часа", 80, "acc_wings_white", p => p.playSeconds / 7200f);
            Add("maps5", "Путешественник", "Посети 5 карт", 60, null, p => p.mapsVisited.Count / 5f);
            Add("maps10", "Коллекционер миров", "Посети все 10 карт", 150, "acc_bananahat", p => p.mapsVisited.Count / 10f);
            Add("collect100", "Банановый магнат", "Собери 100 бананов", 40, null, p => p.bananasEarnedTotal / 100f);
            Add("race3", "Паркурист", "Заверши 3 гонки", 60, null, p => TotalRaces(p) / 3f);
            return challenges;
        }

        static int TotalRaces(PlayerProfile p)
        {
            int n = 0;
            foreach (var m in p.mapStats) n += m.races;
            return n;
        }

        void Awake()
        {
            I = this;
            DontDestroyOnLoad(gameObject);
        }

        public static PlayerProfile P => SaveSystem.Profile;

        // ---------------- бананы ----------------
        public void AddBananas(int n)
        {
            if (P == null || n <= 0) return;
            P.bananas += n;
            P.bananasEarnedTotal += n;
            OnBananasChanged?.Invoke(P.bananas);
            SaveSystem.Save();
        }

        public bool SpendBananas(int n)
        {
            if (P == null || P.bananas < n) return false;
            P.bananas -= n;
            OnBananasChanged?.Invoke(P.bananas);
            SaveSystem.Save();
            return true;
        }

        public bool HasBananas(int n) => P != null && P.bananas >= n;

        // ---------------- аксессуары ----------------
        public bool IsUnlocked(string accId)
        {
            if (P == null) return false;
            if (P.unlockedAccessories.Contains(accId)) return true;
            var def = Character.AccessoryCatalog.Find(accId);
            return def != null && def.unlockKind == Character.UnlockKind.Default;
        }

        public void Unlock(string accId, bool notify = true)
        {
            if (P == null || string.IsNullOrEmpty(accId)) return;
            if (!P.unlockedAccessories.Contains(accId))
            {
                P.unlockedAccessories.Add(accId);
                SaveSystem.Save();
                if (notify)
                {
                    var def = Character.AccessoryCatalog.Find(accId);
                    OnUnlocked?.Invoke(accId);
                    Toast("Открыт аксессуар: " + (def != null ? def.title : accId));
                    AudioManager.I?.Play2D("sfx_achieve", 0.9f);
                }
            }
        }

        // ---------------- секреты ----------------
        public void SecretFound(string mapId, string spotId, int reward, string rewardAcc)
        {
            if (P == null) return;
            string key = mapId + ":" + spotId;
            if (P.secretsFoundIds.Contains(key)) return;
            P.secretsFoundIds.Add(key);
            P.secretsFound++;
            AddBananas(reward);
            if (!string.IsNullOrEmpty(rewardAcc)) Unlock(rewardAcc);
            OnSecretFound?.Invoke(key);
            SaveSystem.Save();
            CheckChallenges();
        }

        public bool IsSecretFound(string mapId, string spotId)
            => P != null && P.secretsFoundIds.Contains(mapId + ":" + spotId);

        // ---------------- хуки событий ----------------
        public void OnJump() { if (P != null) { P.jumps++; CheckChallenges(); } }
        public void OnPush() { if (P != null) { P.pushes++; CheckChallenges(); } }
        public void OnClimb(float meters)
        {
            if (P == null) return;
            P.climbMeters += meters;
            if (P.climbMeters > 5 && (int)(P.climbMeters / 5) != (int)((P.climbMeters - meters) / 5)) CheckChallenges();
        }
        public void OnMapVisited(string mapId)
        {
            if (P == null || P.mapsVisited.Contains(mapId)) return;
            P.mapsVisited.Add(mapId);
            SaveSystem.Save();
            CheckChallenges();
        }
        public void TickPlaytime(float dt) { CheckChallenges(); }

        public void OnGameFinished(bool won)
        {
            if (P == null) return;
            P.gamesPlayed++;
            if (won) P.wins++;
            SaveSystem.Save();
            CheckChallenges();
        }

        // ---------------- достижения ----------------
        public void CheckChallenges()
        {
            if (P == null) return;
            foreach (var c in Challenges())
            {
                if (P.achievements.Contains(c.id)) continue;
                if (c.progress(P) >= 1f)
                {
                    P.achievements.Add(c.id);
                    AddBananas(c.rewardBananas);
                    if (!string.IsNullOrEmpty(c.rewardAcc)) Unlock(c.rewardAcc, false);
                    Toast("Задание выполнено: " + c.title + "  +" + c.rewardBananas + "🍌");
                    AudioManager.I?.Play2D("sfx_achieve");
                    OnUnlocked?.Invoke(c.rewardAcc ?? "");
                }
            }
        }

        public void Toast(string msg)
        {
            OnToast?.Invoke(msg);
            UI.HUD.Instance?.Toast(msg);
        }
    }
}

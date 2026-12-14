using System;
using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    [Serializable]
    public sealed class PlayerProgress
    {
        private const string PreviousSaveKey = "TreeMates.PlayerProgress";
        private const string SaveKey = PreviousSaveKey + ".Campaign60";
        private const string LegacyProgress = "TreeMates.Progress.";
        private const string Onboarding = "TreeMates.Onboarding.";
        public const bool AdsEnabled = false;
        public const int ExtraMovesAmount = 3;
        public const int HintPrice = 30;
        public const int ExtraMovesPrice = 20;

        [Serializable]
        private sealed class LevelRecord
        {
            public string id;
            public int stars;
            public bool wonWithoutHint;
        }

        [Serializable]
        public sealed class Settings
        {
            public float masterVolume = 1f;
            public float musicVolume = 1f;
            public float effectsVolume = 1f;
            public bool plantVoice = true;
            public bool vibration;
            public bool colorShapes = true;
            // Đo dữ liệu chơi ẩn danh: 0 = chưa hỏi, 1 = đồng ý, 2 = không.
            public int dataConsent;
            // Độ tuổi người chơi tự chọn: 0 = chưa hỏi, 1..6 = các nhóm tuổi, 7 = không muốn nói.
            public int ageBand;
            // Giới tính tự chọn: 0 = chưa hỏi, 1 = nam, 2 = nữ, 3 = khác, 4 = không muốn nói.
            public int genderBand;
            public bool surveyComplete;
            public int puzzleExperience;
            public int puzzleFrequency;
            public int treeMateExperience;
        }

        [Serializable]
        public sealed class PlantAppearance
        {
            public int model = 1;
            public int effect = 1;
        }

        private static PlayerProgress shared;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearCache()
        {
            shared = null;
#if UNITY_EDITOR
            temporary = null;
#endif
        }

        public static PlayerProgress Shared
        {
            get
            {
#if UNITY_EDITOR
                if (UseTemporaryProfile)
                {
                    return temporary ?? (temporary = new PlayerProgress());
                }
#endif
                return shared ?? (shared = Load());
            }
        }
        public int version = 1;
        public int seeds;
        public int hints;
        public int extraMoves;
        public Settings settings = new Settings();
        public PlantAppearance[] appearances =
        {
            new PlantAppearance(), new PlantAppearance(), new PlantAppearance(),
            new PlantAppearance(), new PlantAppearance()
        };
        public List<int> unlockedJournalPages = new List<int>();
        public List<int> readJournalPages = new List<int>();
        public List<string> seenOnboarding = new List<string>();
        [SerializeField] private List<LevelRecord> levels = new List<LevelRecord>();
        // Unity JSON serialization may materialize a missing inline object.
        [SerializeField] private UnfinishedLevel unfinished;

        /// <summary>Returns the latest appearance tier earned in the campaign.</summary>
        public int UnlockedAppearanceTier => unlockedJournalPages.Contains(4) ? 3 :
            unlockedJournalPages.Contains(2) ? 2 : 1;

        /// <summary>Returns whether the latest appearance tier still has an unread notice.</summary>
        public bool HasNewAppearance => UnlockedAppearanceTier > 1 &&
            !HasSeen("plantBookTier" + (UnlockedAppearanceTier - 1) * 2);

        /// <summary>Clears the notice for the latest earned appearance tier.</summary>
        public void MarkAppearancesSeen()
        {
            if (HasNewAppearance)
            {
                MarkSeen("plantBookTier" + (UnlockedAppearanceTier - 1) * 2);
            }
        }

        /// <summary>Buys an item for the bag without applying it to an attempt.</summary>
        public bool BuyItem(bool hint)
        {
            var price = hint ? HintPrice : ExtraMovesPrice;
            if (seeds < price)
            {
                return false;
            }

            seeds -= price;
            if (hint)
            {
                hints++;
            }
            else
            {
                extraMoves++;
            }

            Save();
            return true;
        }

        /// <summary>Marks an unlocked journal page as read.</summary>
        public void ReadJournalPage(int page)
        {
            if (unlockedJournalPages.Contains(page) && !readJournalPages.Contains(page))
            {
                readJournalPages.Add(page);
                Save();
            }
        }

        public int WinsWithoutHint => levels.FindAll(record => record.wonWithoutHint).Count;

#if UNITY_EDITOR
        private const string TemporaryProfileKey = "TreeMates.PlayerProgress.UseTemporaryProfile";
        private static PlayerProgress temporary;

        /// <summary>Uses an in-memory profile across the Editor's Play Mode domain reload.</summary>
        public static bool UseTemporaryProfile
        {
            get => UnityEditor.SessionState.GetBool(TemporaryProfileKey, false);
            set
            {
                temporary = null;
                UnityEditor.SessionState.SetBool(TemporaryProfileKey, value);
            }
        }
#endif

        /// <summary>Serializes the current player data.</summary>
        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Reads a versioned save, falling back to defaults for missing or damaged data.</summary>
        public static PlayerProgress FromJson(string json)
        {
            var progress = new PlayerProgress();
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    JsonUtility.FromJsonOverwrite(json, progress);
                }
                catch (ArgumentException)
                {
                    return new PlayerProgress();
                }
            }

            return progress;
        }

        /// <summary>Persists the active profile in one PlayerPrefs entry.</summary>
        public void Save()
        {
#if UNITY_EDITOR
            if (UseTemporaryProfile)
            {
                return;
            }
#endif
            if (!ReferenceEquals(this, shared))
            {
                return;
            }

            PlayerPrefs.SetString(SaveKey, ToJson());
            PlayerPrefs.Save();
        }

        /// <summary>Restores all fields to their new-player defaults.</summary>
        public void ResetAll()
        {
            JsonUtility.FromJsonOverwrite(new PlayerProgress().ToJson(), this);
            unfinished = null;
            Save();
        }

        /// <summary>Returns the highest star count earned for a level.</summary>
        public const int ResetAt = 5, HintAt = 6, ExtraAt = 8;

        public bool BoosterUnlocked(LevelDefinition level, int milestone) =>
            level != null && (level.chapterIndex > 1 || level.levelIndex >= milestone ||
            BestStars($"c1-l{milestone - 1:00}") > 0);

        public int BestStars(string levelId) => FindRecord(levelId)?.stars ?? 0;

        /// <summary>Credits new stars and any first-win reward and returns the seeds earned.</summary>
        public int RecordVictory(LevelDefinition level, int stars, bool usedHint)
        {
            if (stars < 1 || stars > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(stars));
            }

            var record = FindRecord(level.levelId);
            var reward = Mathf.Max(0, stars - (record?.stars ?? 0)) * 10;
            if (record == null)
            {
                record = new LevelRecord { id = level.levelId };
                levels.Add(record);
                if (level.kind == LevelKind.Bonus)
                {
                    reward += 50;
                }
                else if (level.kind == LevelKind.Challenge)
                {
                    reward += 100;
                    hints++;
                    extraMoves++;
                }
            }

            record.stars = Mathf.Max(record.stars, stars);
            record.wonWithoutHint |= !usedHint;
            seeds += reward;
            if (level.chapterIndex > 0 && level.levelIndex == LevelCatalog.LevelsPerChapter &&
                !unlockedJournalPages.Contains(level.chapterIndex))
            {
                unlockedJournalPages.Add(level.chapterIndex);
                if (level.chapterIndex == 2 || level.chapterIndex == 4)
                {
                    var tier = level.chapterIndex / 2 + 1;
                    foreach (var appearance in appearances)
                    {
                        if (tier == UnlockedAppearanceTier)
                        {
                            appearance.model = tier;
                            appearance.effect = tier;
                        }
                    }
                }
            }

            return reward;
        }

        /// <summary>Consumes one inventory hint or deducts its seed price.</summary>
        public HelpResult SpendHint() => Spend(ref hints, HintPrice);

        /// <summary>Consumes one extra-moves item or deducts its seed price.</summary>
        public HelpResult SpendExtraMoves() => Spend(ref extraMoves, ExtraMovesPrice);

        private HelpResult Spend(ref int inventory, int price)
        {
            if (inventory > 0)
            {
                inventory--;
            }
            else if (seeds >= price)
            {
                seeds -= price;
            }
            else
            {
                return HelpResult.NotEnoughSeeds;
            }

            return HelpResult.Applied;
        }

        /// <summary>Returns a detached copy of the unfinished board, if present.</summary>
        public bool TryGetUnfinished(out UnfinishedLevel snapshot)
        {
            snapshot = null;
            if (string.IsNullOrEmpty(unfinished?.levelId))
            {
                return false;
            }

            snapshot = JsonUtility.FromJson<UnfinishedLevel>(JsonUtility.ToJson(unfinished));
            return true;
        }

        /// <summary>Discards the current unfinished board.</summary>
        public void Abandon()
        {
            unfinished = null;
            Save();
        }

        /// <summary>Saves an active board or clears its snapshot on completion or defeat.</summary>
        public void Checkpoint(LevelRuntime level)
        {
            if (level.Status == GameState.Playing || level.Status == GameState.Paused)
            {
                unfinished = new UnfinishedLevel(level);
            }
            else
            {
                unfinished = null;
            }

            Save();
        }

        /// <summary>Checks whether an onboarding prompt has already been seen.</summary>
        public bool HasSeen(string key) => seenOnboarding.Contains(key);

        /// <summary>Records a completed onboarding prompt.</summary>
        public void MarkSeen(string key)
        {
            if (!HasSeen(key))
            {
                seenOnboarding.Add(key);
                Save();
            }
        }

        private LevelRecord FindRecord(string id) => levels.Find(record => record.id == id);

        /// <summary>Transfers account settings and inventory without carrying over reused level IDs.</summary>
        public static PlayerProgress FromPreviousCampaign(string json)
        {
            var previous = FromJson(json);
            return new PlayerProgress
            {
                settings = previous.settings ?? new Settings(),
                seeds = previous.seeds,
                hints = previous.hints,
                extraMoves = previous.extraMoves
            };
        }

        private static PlayerProgress Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                return FromJson(PlayerPrefs.GetString(SaveKey));
            }

            // Campaign IDs are reused for different boards. Keep the original profile restorable.
            if (PlayerPrefs.HasKey(PreviousSaveKey))
            {
                var campaign = FromPreviousCampaign(PlayerPrefs.GetString(PreviousSaveKey));
                PlayerPrefs.SetString(SaveKey, campaign.ToJson());
                PlayerPrefs.Save();
                return campaign;
            }

            var progress = new PlayerProgress();
            for (var index = 1; index <= 10; index++)
            {
                progress.ImportLevel("level-" + index.ToString("00"));
            }

            for (var index = 1; index <= 5; index++)
            {
                var id = "demo-d" + index;
                progress.ImportLevel(id);
                progress.ImportSeen(Onboarding + "Dialogue." + id);
            }

            progress.ImportSeen(Onboarding + "D1");
            foreach (PlantNeedType need in Enum.GetValues(typeof(PlantNeedType)))
            {
                progress.ImportSeen(Onboarding + "Need." + need);
            }

            progress.settings.musicVolume = PlayerPrefs.GetFloat("TreeMates.Audio.Music", 1f);
            progress.settings.effectsVolume = PlayerPrefs.GetFloat("TreeMates.Audio.Effects", 1f);
            PlayerPrefs.SetString(SaveKey, progress.ToJson());
            PlayerPrefs.Save();
            return progress;
        }

        private void ImportLevel(string id)
        {
            var stars = PlayerPrefs.GetInt(LegacyProgress + "Stars." + id);
            if (stars > 0 || PlayerPrefs.GetInt(LegacyProgress + id) == 1)
            {
                levels.Add(new LevelRecord { id = id, stars = Mathf.Clamp(stars, 1, 3) });
            }
        }

        private void ImportSeen(string key)
        {
            if (PlayerPrefs.GetInt(key) == 1)
            {
                seenOnboarding.Add(key);
            }
        }
    }
}

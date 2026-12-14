using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TreeMates
{
    /// <summary>Một dòng dữ liệu gửi lên Google Sheet (một cột = một trường).</summary>
    [Serializable]
    public sealed class TelemetryRow
    {
        public string eid, time, type, player, session, version, platform, device, os, lang, screen;
        public string level, result, info;
        public int chapter, levelNo, attemptNo, moves, moveLimit, hints, extraMoves, resets, pickups, rejects,
            placements, happy, plants, stars, seeds, memoryMb;
        public float seconds, wallSeconds;
        public string age, gender;
    }

    [Serializable]
    internal sealed class TelemetryBatch
    {
        public string token;
        public List<TelemetryRow> rows = new List<TelemetryRow>();
    }

    /// <summary>
    /// Đo dữ liệu chơi ẩn danh (không tên, không email): mã người chơi ngẫu nhiên, thiết bị, từng lượt chơi từng màn.
    /// Chỉ chạy khi có địa chỉ Google Sheet trong TelemetrySettings VÀ người chơi đã đồng ý.
    /// Không có mạng thì giữ trong máy rồi gửi sau.
    /// </summary>
    public static class Telemetry
    {
        private const string PlayerKey = "tm_player";
        private const string FirstSeenKey = "tm_first_seen";
        private static string Session = Guid.NewGuid().ToString("N").Substring(0, 12);
        private static readonly List<TelemetryRow> Queue = new List<TelemetryRow>();
        private static TelemetryRunner runner;
        private static bool loaded;
        private static bool sending;
        private static float sinceFlush;
        private static bool dirty;

        internal static TelemetryAttempt CurrentAttempt { get; set; }
        internal static int QueueCount => Queue.Count;

        private static TelemetrySettings Settings => TelemetrySettings.Current;

        /// <summary>Đã cấu hình địa chỉ Sheet và chưa bị tắt.</summary>
        public static bool Configured => Settings != null && Settings.enabled &&
            !string.IsNullOrWhiteSpace(Settings.endpointUrl);

        /// <summary>Cần hỏi người chơi (chưa chọn Đồng ý / Không).</summary>
        public static bool NeedsConsent => Configured && PlayerProgress.Shared.settings.dataConsent == 0;

        public static bool Active => Configured && PlayerProgress.Shared.settings.dataConsent == 1;

        /// <summary>Đã đồng ý chia sẻ nhưng chưa trả lời độ tuổi.</summary>
        public static bool NeedsAge => Active && PlayerProgress.Shared.settings.ageBand == 0;

        /// <summary>Đã đồng ý chia sẻ, đã trả lời tuổi nhưng chưa trả lời giới tính.</summary>
        public static bool NeedsGender => Active && PlayerProgress.Shared.settings.ageBand != 0 &&
            PlayerProgress.Shared.settings.genderBand == 0;

        private static readonly string[] GenderLabels = { "", "male", "female", "other", "skip" };

        public static string GenderLabel(int band) => band > 0 && band < GenderLabels.Length ? GenderLabels[band] : "";

        public static void SetGender(int band)
        {
            PlayerProgress.Shared.settings.genderBand = Mathf.Clamp(band, 1, GenderLabels.Length - 1);
            PlayerProgress.Shared.Save();
        }

        /// <summary>Người chơi bấm Đặt lại hồ sơ: ghi dòng kết thúc cho người cũ, rồi cho người mới mã mới.</summary>
        internal static void OnProfileReset()
        {
            CurrentAttempt?.Close("leave");
            Track("profile_reset");
            Flush();
            Session = Guid.NewGuid().ToString("N").Substring(0, 12);
            PlayerPrefs.DeleteKey(PlayerKey);
            PlayerPrefs.DeleteKey(FirstSeenKey);
            PlayerPrefs.Save();
        }

        private static readonly string[] AgeLabels =
            { "", "<10", "10-12", "13-17", "18-24", "25-34", "35+", "skip" };

        /// <summary>Nhóm tuổi 1..6 hoặc 7 = không muốn nói; số khác = rỗng (chưa hỏi).</summary>
        public static string AgeLabel(int band) => band > 0 && band < AgeLabels.Length ? AgeLabels[band] : "";

        public static void SetAge(int band)
        {
            PlayerProgress.Shared.settings.ageBand = Mathf.Clamp(band, 1, AgeLabels.Length - 1);
            PlayerProgress.Shared.Save();
        }

        public static void CompleteSurvey(PlayerProgress profile, int[] answers)
        {
            var settings = profile.settings;
            if (settings.dataConsent != 1 || settings.surveyComplete)
            {
                return;
            }

            int Choice(int index, int max) =>
                answers[index] >= 1 && answers[index] <= max ? answers[index] : max + 1;
            settings.ageBand = Choice(0, 6);
            settings.genderBand = Choice(1, 3);
            settings.puzzleExperience = Choice(2, 3);
            settings.puzzleFrequency = Choice(3, 3);
            settings.treeMateExperience = Choice(4, 3);
            settings.surveyComplete = true;
            if (ReferenceEquals(profile, PlayerProgress.Shared) && Active)
            {
                Track("player_profile", row => row.info = SurveyInfo(settings));
                Save();
            }
            profile.Save();
        }

        public static string SurveyInfo(PlayerProgress.Settings settings)
        {
            return $"survey=1|experience={settings.puzzleExperience}|frequency={settings.puzzleFrequency}" +
                $"|prior={settings.treeMateExperience}";
        }

        public static string PlayerId
        {
            get
            {
                var id = PlayerPrefs.GetString(PlayerKey, "");
                if (string.IsNullOrEmpty(id))
                {
                    id = Guid.NewGuid().ToString("N").Substring(0, 16);
                    PlayerPrefs.SetString(PlayerKey, id);
                    PlayerPrefs.SetString(FirstSeenKey, UtcNow());
                    PlayerPrefs.Save();
                }

                return id;
            }
        }

        public static void SetConsent(bool agreed)
        {
            var settings = PlayerProgress.Shared.settings;
            settings.dataConsent = agreed ? 1 : 2;
            PlayerProgress.Shared.Save();
        }

        /// <summary>Gọi khi vào game (sau khi đã có đồng ý): ghi một dòng phiên chơi mới.</summary>
        public static void StartSession()
        {
            if (!Active)
            {
                return;
            }

            EnsureRunner();
            Track("session_start", row => row.info = "first_seen=" + PlayerPrefs.GetString(FirstSeenKey, ""));
        }

        public static void Track(string type, Action<TelemetryRow> fill = null)
        {
            if (!Active)
            {
                return;
            }

            Load();
            var row = new TelemetryRow
            {
                eid = Guid.NewGuid().ToString("N"),
                time = UtcNow(),
                type = type,
                player = PlayerId,
                session = Session,
                version = Application.version,
                platform = Application.platform.ToString(),
                device = SystemInfo.deviceModel,
                os = SystemInfo.operatingSystem,
                lang = Application.systemLanguage.ToString(),
                screen = Screen.width + "x" + Screen.height,
                memoryMb = SystemInfo.systemMemorySize,
                seeds = PlayerProgress.Shared.seeds,
                age = AgeLabel(PlayerProgress.Shared.settings.ageBand),
                gender = GenderLabel(PlayerProgress.Shared.settings.genderBand)
            };
            fill?.Invoke(row);
            Queue.Add(row);
            var cap = Settings.maxQueue;
            if (Queue.Count > cap)
            {
                Queue.RemoveRange(0, Queue.Count - cap);
            }

            dirty = true;
            EnsureRunner();
        }

        internal static void Tick(float deltaTime)
        {
            if (!Active || Queue.Count == 0)
            {
                return;
            }

            sinceFlush += deltaTime;
            if (sinceFlush >= Settings.flushSeconds || Queue.Count >= Settings.batchSize)
            {
                Flush();
            }
        }

        /// <summary>Ghi hàng đợi ra file (phòng mất mạng / thoát game) rồi thử gửi.</summary>
        public static void Flush()
        {
            sinceFlush = 0f;
            Save();
            if (!Active || sending || Queue.Count == 0 || runner == null)
            {
                return;
            }

            var count = Mathf.Min(Queue.Count, Settings.batchSize);
            var batch = new TelemetryBatch { token = Settings.token };
            batch.rows.AddRange(Queue.GetRange(0, count));
            runner.StartCoroutine(Send(batch));
        }

        internal static void OnPause()
        {
            CurrentAttempt?.Pause();
            Flush();
        }

        internal static void OnQuit()
        {
            CurrentAttempt?.Close("quit");
            Save();
        }

        private static IEnumerator Send(TelemetryBatch batch)
        {
            sending = true;
            var ok = false;
            var body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(batch));
            using (var request = new UnityWebRequest(Settings.endpointUrl, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 20;
                yield return request.SendWebRequest();
                ok = request.result == UnityWebRequest.Result.Success && request.responseCode < 400 &&
                    request.downloadHandler.text.Contains("\"ok\":true");
            }

            if (ok)
            {
                var sent = new HashSet<string>();
                foreach (var row in batch.rows)
                {
                    sent.Add(row.eid);
                }

                Queue.RemoveAll(row => sent.Contains(row.eid));
                dirty = true;
                Save();
            }

            sending = false;
        }

        private static string QueuePath => Path.Combine(Application.persistentDataPath, "telemetry_queue.json");

        private static void Load()
        {
            if (loaded)
            {
                return;
            }

            loaded = true;
            try
            {
                if (File.Exists(QueuePath))
                {
                    var saved = JsonUtility.FromJson<TelemetryBatch>(File.ReadAllText(QueuePath));
                    if (saved?.rows != null)
                    {
                        Queue.InsertRange(0, saved.rows);
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Telemetry: cannot read queue file: " + exception.Message);
            }
        }

        private static void Save()
        {
            if (!dirty)
            {
                return;
            }

            try
            {
                var batch = new TelemetryBatch();
                batch.rows.AddRange(Queue);
                File.WriteAllText(QueuePath, JsonUtility.ToJson(batch));
                dirty = false;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Telemetry: cannot save queue file: " + exception.Message);
            }
        }

        private static void EnsureRunner()
        {
            if (runner != null || !Application.isPlaying)
            {
                return;
            }

            var host = new GameObject("TelemetryRunner") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(host);
            runner = host.AddComponent<TelemetryRunner>();
        }

        private static string UtcNow() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Queue.Clear();
            runner = null;
            loaded = false;
            sending = false;
            dirty = false;
            CurrentAttempt = null;
        }
    }

    internal sealed class TelemetryRunner : MonoBehaviour
    {
        private void Update() => Telemetry.Tick(Time.unscaledDeltaTime);

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Telemetry.OnPause();
            }
        }

        private void OnApplicationQuit() => Telemetry.OnQuit();
    }

    /// <summary>Theo dõi từng lượt chơi một màn: bắt đầu, kết thúc (thắng/thua/bỏ), số lần thao tác, thời gian.</summary>
    internal sealed class TelemetryAttempt : IDisposable
    {
        private readonly GameManager game;
        private LevelRuntime level;
        private bool open;
        private float active;
        internal int ElapsedSeconds => Mathf.FloorToInt(active);
        private float startedAt;
        private int attemptNo;
        private int pickups;
        private int rejects;
        private int placements;
        private int hints;
        private int extraMoves;
        private int resets;
        private int happy;
        private bool awaitingRescue;

        internal TelemetryAttempt(GameManager game)
        {
            this.game = game;
            var events = game.Events;
            events.LevelLoaded += OnLoaded;
            events.PlantPickedUp += OnPicked;
            events.PlacementCommitted += OnCommitted;
            events.PlacementRejected += OnRejected;
            events.HintProvided += OnHint;
            events.MovesAdded += OnMovesAdded;
            events.LevelRestarted += OnRestarted;
            events.ConditionStateChanged += OnConditions;
            events.LevelCompleted += OnCompleted;
            events.LevelFailed += OnFailed;
            Telemetry.CurrentAttempt = this;
        }

        public void Dispose()
        {
            Close("leave");
            var events = game.Events;
            events.LevelLoaded -= OnLoaded;
            events.PlantPickedUp -= OnPicked;
            events.PlacementCommitted -= OnCommitted;
            events.PlacementRejected -= OnRejected;
            events.HintProvided -= OnHint;
            events.MovesAdded -= OnMovesAdded;
            events.LevelRestarted -= OnRestarted;
            events.ConditionStateChanged -= OnConditions;
            events.LevelCompleted -= OnCompleted;
            events.LevelFailed -= OnFailed;
            if (Telemetry.CurrentAttempt == this)
            {
                Telemetry.CurrentAttempt = null;
            }
        }

        // Thời gian chơi thật: chỉ cộng khi đang chơi (không tính phần mở màn, tạm dừng, đã thắng/thua).
        internal void Tick(float deltaTime)
        {
            if (open && level != null && level.Status == GameState.Playing && !game.IsIntroPlaying)
            {
                active += deltaTime;
            }
        }

        internal void Pause() { }

        private void OnLoaded(LevelRuntime loaded)
        {
            Close("leave");
            level = loaded;
            open = true;
            awaitingRescue = false;
            active = 0f;
            startedAt = Time.realtimeSinceStartup;
            pickups = rejects = placements = hints = extraMoves = resets = happy = 0;
            if (!Telemetry.Active)
            {
                attemptNo = 0;
                return;
            }
            var key = "tm_att_campaign60_" + Telemetry.PlayerId + "_" + loaded.LevelId;
            attemptNo = PlayerPrefs.GetInt(key, 0) + 1;
            PlayerPrefs.SetInt(key, attemptNo);
            Telemetry.Track("level_start", Fill);
        }

        private void OnPicked(PlacementEvent value) => pickups++;
        private void OnCommitted(PlacementEvent value) => placements++;
        private void OnRejected(PlacementEvent value) => rejects++;
        private void OnHint(HintEvent value) { hints++; Booster("hint"); }
        private void OnMovesAdded(MovesAddedEvent value)
        {
            extraMoves++;
            Booster("extra_moves");
            awaitingRescue = false;
        }
        private void OnRestarted(LevelRuntime value) { resets++; Booster("reset"); }

        private void Booster(string kind)
        {
            if (!open) return;
            Telemetry.Track("booster", row =>
            {
                Fill(row);
                row.info = kind;
                row.result = awaitingRescue ? "rescue" : "playing";
                row.moves = level.MovesUsed;
                row.seconds = Mathf.Round(active * 10f) / 10f;
                row.hints = kind == "hint" ? 1 : 0;
                row.extraMoves = kind == "extra_moves" ? 1 : 0;
                row.resets = kind == "reset" ? 1 : 0;
            });
        }

        private void OnConditions(ConditionStateEvent value)
        {
            happy = 0;
            foreach (var condition in value.Conditions)
            {
                if (condition.IsSatisfied)
                {
                    happy++;
                }
            }
        }

        private void OnCompleted(LevelRuntime value) => Close("win");
        private void OnFailed(LevelRuntime value)
        {
            // A defeat with an available +3 is provisional until the player chooses.
            awaitingRescue = !value.Moves.BonusUsed && game.Progress != null &&
                game.Progress.BoosterUnlocked(value.Definition, PlayerProgress.ExtraAt);
            if (!awaitingRescue) Close("lose");
        }

        internal void Close(string result)
        {
            if (!open || level == null)
            {
                return;
            }

            if (awaitingRescue) result = "lose";
            open = false;
            Telemetry.Track("level_end", row =>
            {
                Fill(row);
                row.result = result;
                row.moves = level.MovesUsed;
                row.stars = level.Stars;
                row.seconds = Mathf.Round(active * 10f) / 10f;
                row.wallSeconds = Mathf.Round((Time.realtimeSinceStartup - startedAt) * 10f) / 10f;
                row.pickups = pickups;
                row.rejects = rejects;
                row.placements = placements;
                row.hints = hints;
                row.extraMoves = extraMoves;
                row.resets = resets;
                row.happy = happy;
            });
        }

        private void Fill(TelemetryRow row)
        {
            row.level = level.LevelId;
            row.chapter = level.Definition.chapterIndex;
            row.levelNo = level.Definition.levelIndex;
            row.attemptNo = attemptNo;
            row.moveLimit = level.MoveLimit;
            row.plants = level.PlantCount;
            row.info = "tutorial=" + CampaignOnboarding.Topic(level.LevelId) +
                "|board=" + level.Definition.boardWidth + "x" + level.Definition.boardHeight +
                "|environment=" + level.Definition.environment;
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TreeMates
{
    [DisallowMultipleComponent]
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }
        public bool PlantVoiceEnabled => PlayerProgress.Shared.settings.plantVoice;

        private static readonly string[] ChapterSpaces = { "shop", "garden", "balcony", "market", "greenhouse" };

        private IAudioBackend backend;
        private readonly Dictionary<string, float> lastTick = new Dictionary<string, float>();
        private GameManager game;
        private string music;
        private string ambience;
        private string tensionLayer;
        private string joyLayer;
        private int shopCount;
        private bool raining;
        private int seeds;
        private int popupCount;
        private int levelRevision;
        private bool appPaused;
        private bool hinted;
        private bool wilted;
        private string placedPlant;
        private readonly Dictionary<string, PlantMood> moods = new Dictionary<string, PlantMood>();
        private readonly List<PlantMoodChangedEvent> happy = new List<PlantMoodChangedEvent>();
        private Coroutine voices;
        private Coroutine lowMoves;
        private Coroutine coin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => EnsureInitialized();

        /// <summary>Returns the persistent audio manager.</summary>
        public static GameAudio EnsureInitialized()
        {
            return Instance ? Instance : new GameObject("GameAudio").AddComponent<GameAudio>();
        }

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            backend = new FmodAudioBackend(this);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Replaces the output or restores FMOD on the next scene load when output is null.</summary>
        public void SetBackend(IAudioBackend output)
        {
            lastTick.Clear();
            backend.Dispose();
            backend = output ?? new FmodAudioBackend(this);
            tensionLayer = null;
            joyLayer = null;
            if (output == null)
            {
                music = null;
                ambience = null;
                return;
            }

            RefreshMix();
            if (appPaused)
            {
                backend.SetPaused(true);
            }
            if (music != null)
            {
                backend.StartLoop(music);
            }
            if (ambience != null)
            {
                backend.StartLoop(ambience);
            }
            ApplySpace();
            backend.SetParameter("Night", game?.Current?.Definition.IsNight == true ? 1f : 0f);
            backend.SetParameter("Rain", raining ? 1f : 0f);
            if (raining)
            {
                backend.StartLoop(AudioEvents.S_rain_loop);
            }
            backend.SetSnapshot(AudioEvents.Popup, popupCount > 0);
            OnStateChangedCore(game?.Current?.Status ?? GameState.Playing);
            backend.SetSnapshot(AudioEvents.Intro, game?.IsIntroPlaying == true);
        }

        /// <summary>Plays a non-voice event.</summary>
        public void Play(string path) => backend.PlayOneShot(path);

        /// <summary>Saves and applies the master (overall) volume slider value.</summary>
        public void SetMasterVolume(float value)
        {
            PlayerProgress.Shared.settings.masterVolume = Mathf.Clamp01(value);
            PlayerProgress.Shared.Save();
            RefreshMix();
        }

        /// <summary>Saves and applies the music slider value.</summary>
        public void SetMusicVolume(float value)
        {
            PlayerProgress.Shared.settings.musicVolume = Mathf.Clamp01(value);
            PlayerProgress.Shared.Save();
            RefreshMix();
        }

        /// <summary>Saves and applies the effects slider value.</summary>
        public void SetEffectsVolume(float value)
        {
            PlayerProgress.Shared.settings.effectsVolume = Mathf.Clamp01(value);
            PlayerProgress.Shared.Save();
            RefreshMix();
        }

        /// <summary>Applies the saved audio settings.</summary>
        public void RefreshMix()
        {
            var settings = PlayerProgress.Shared.settings;
            backend.SetVca("Master", Mathf.Clamp01(settings.masterVolume));
            backend.SetVca("Music", Mathf.Clamp01(settings.musicVolume));
            backend.SetVca("Effects", Mathf.Clamp01(settings.effectsVolume));
            backend.SetVca("Voice", settings.plantVoice ? 1f : 0f);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Bind(null);
            if (scene.name == GameSession.GameplayScene)
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    var controller = root.GetComponentInChildren<GameplayController>();
                    if (controller)
                    {
                        Bind(controller.Game);
                        break;
                    }
                }
            }
            else if (scene.name != GameSession.ResultsScene)
            {
                backend.SetSnapshot(AudioEvents.Result, false);
                SetLoop(ref ambience, null);
                if (scene.name == GameSession.SplashScene || scene.name == GameSession.StartScene ||
                    scene.name == GameSession.ChapterScene)
                {
                    SetLoop(ref music, AudioEvents.M1_Menu, 1f);
                }
            }
            else
            {
                backend.SetSnapshot(AudioEvents.Result, true);
            }

            if (game == null)
            {
                ApplySpace();
                backend.SetParameter("Night", 0f);
                backend.SetParameter("Rain", 0f);
                UpdateAdaptiveMusic();
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                {
                    if (!button.GetComponent<UIAudioFeedback>())
                    {
                        button.gameObject.AddComponent<UIAudioFeedback>();
                    }
                }
            }
            RefreshMix();
        }

        /// <summary>Routes events from the specified game until it is replaced.</summary>
        public void Bind(GameManager value)
        {
            if (game == value)
            {
                return;
            }
            if (game != null)
            {
                Subscribe(game.Events, false);
            }
            ResetLevelAudio();
            game = value;
            if (game != null)
            {
                Subscribe(game.Events, true);
                seeds = game.Progress?.seeds ?? 0;
                if (game.Current != null)
                {
                    OnLoaded(game.Current);
                    return;
                }
            }

            ApplySpace();
            backend.SetParameter("Night", 0f);
            UpdateAdaptiveMusic();
        }

        private void Subscribe(GameplayEvents events, bool subscribe)
        {
            if (subscribe)
            {
                events.LevelLoaded += OnLoaded;
                events.LevelRestarted += OnRestarted;
                events.PlantPickedUp += OnPicked;
                events.PlacementCommitted += OnPlaced;
                events.PlacementRejected += OnRejected;
                events.PlantMoodChanged += OnMood;
                events.PlantCheered += OnCheer;
                events.MoveCountChanged += OnMoves;
                events.MovesAdded += OnMovesAdded;
                events.HintProvided += OnHint;
                events.SeedsChanged += OnSeeds;
                events.RewardGranted += OnReward;
                events.LevelCompleted += OnWon;
                events.LevelFailed += OnLost;
                events.GameStateChanged += OnState;
                events.LevelIntroStarted += OnIntroStarted;
                events.LevelIntroFinished += OnIntroFinished;
            }
            else
            {
                events.LevelLoaded -= OnLoaded;
                events.LevelRestarted -= OnRestarted;
                events.PlantPickedUp -= OnPicked;
                events.PlacementCommitted -= OnPlaced;
                events.PlacementRejected -= OnRejected;
                events.PlantMoodChanged -= OnMood;
                events.PlantCheered -= OnCheer;
                events.MoveCountChanged -= OnMoves;
                events.MovesAdded -= OnMovesAdded;
                events.HintProvided -= OnHint;
                events.SeedsChanged -= OnSeeds;
                events.RewardGranted -= OnReward;
                events.LevelCompleted -= OnWon;
                events.LevelFailed -= OnLost;
                events.GameStateChanged -= OnState;
                events.LevelIntroStarted -= OnIntroStarted;
                events.LevelIntroFinished -= OnIntroFinished;
            }
        }

        private void SetLoop(ref string current, string next, float fadeIn = 0f)
        {
            if (current == next)
            {
                return;
            }
            if (current != null)
            {
                backend.StopLoop(current);
            }
            current = next;
            if (current != null)
            {
                backend.StartLoop(current, fadeIn);
            }
        }

        private void OnLoaded(LevelRuntime level)
        {
            ResetLevelAudio();
            ApplySpace();
            backend.SetParameter("Night", level.Definition.IsNight ? 1f : 0f);
            SetLoop(ref music, AudioEvents.Music(level.Definition), 1f);
            for (var i = 0; i < level.PlantCount; i++)
            {
                moods[level.PlantIdAt(i)] = level.MoodOf(i);
            }
            if (!game.IsIntroPlaying)
            {
                StartAmbience(level.Definition);
            }
            else
            {
                var desired = Ambience(level.Definition);
                if (ambience != desired)
                {
                    SetLoop(ref ambience, null);
                }
            }
            OnStateChangedCore(level.Status);
        }

        private void ResetLevelAudio()
        {
            levelRevision++;
            StopPending(ref voices);
            StopPending(ref lowMoves);
            StopPending(ref coin);
            happy.Clear();
            placedPlant = null;
            moods.Clear();
            hinted = false;
            StopIntro();
            backend.SetSnapshot(AudioEvents.Pause, false);
            backend.SetSnapshot(AudioEvents.Result, false);
        }

        private void OnRestarted(LevelRuntime level)
        {
            OnLoaded(level);
            Play(AudioEvents.S_return);
        }

        private void OnPicked(PlacementEvent value)
        {
            Play(AudioEvents.S_pick);
            Voice(AudioEvents.V_Pick, value.PlantIndex);
        }

        internal void Think(int plant) => Voice(AudioEvents.V_Think, plant);

        private void Voice(string path, int plant)
        {
            if (!PlantVoiceEnabled || game?.Current == null)
            {
                return;
            }
            backend.PlayOneShot(path, game.Current.Definition.plants[plant].color.ToString().ToLowerInvariant(),
                pan: PanOf(plant));
        }

        // Stereo position of a plant: its pot's column from the board's left edge (0) to right edge (1);
        // plants still in the tray sit in the middle.
        private float PanOf(int plant)
        {
            var level = game.Current;
            var slot = level.PositionOf(plant);
            if (slot < 0)
            {
                return .5f;
            }
            int left = int.MaxValue, right = int.MinValue;
            for (var index = 0; index < level.SlotCount; index++)
            {
                var column = level.GridPositionOf(index).x;
                left = Mathf.Min(left, column);
                right = Mathf.Max(right, column);
            }
            return right > left ? (float)(level.GridPositionOf(slot).x - left) / (right - left) : .5f;
        }

        private void OnHint(HintEvent value)
        {
            hinted = true;
            Play(AudioEvents.S_hint);
        }

        private void OnPlaced(PlacementEvent value)
        {
            StopPending(ref voices);
            happy.Clear();
            wilted = false;
            placedPlant = value.PlantId;
            if (hinted)
            {
                hinted = false;
                return;
            }
            if (value.TargetSlot < 0)
            {
                Play(AudioEvents.S_return);
            }
            else if (value.DisplacedPlantIndex >= 0)
            {
                Play(AudioEvents.S_swap);
                // Each swap owns its drop, including when a second swap follows immediately.
                StartCoroutine(PlayAfter(AudioEvents.S_drop, .15f, levelRevision));
            }
            else
            {
                Play(AudioEvents.S_drop);
            }
        }

        private void OnRejected(PlacementEvent value)
        {
            if (value.Reason != PlacementRejection.Unchanged && value.Reason != PlacementRejection.NotPlaying)
            {
                Play(value.TargetSlot < 0 ? AudioEvents.S_return : AudioEvents.U_locked);
            }
        }

        private void OnMood(PlantMoodChangedEvent value)
        {
            var changed = !moods.TryGetValue(value.PlantId, out var previous) || previous != value.Mood;
            moods[value.PlantId] = value.Mood;
            if (!changed || placedPlant == null || game.Current.Status != GameState.Playing)
            {
                return;
            }
            if (value.Mood == PlantMood.Happy)
            {
                if (value.PlantId == placedPlant)
                {
                    happy.Insert(0, value);
                }
                else
                {
                    happy.Add(value);
                }
                if (voices == null)
                {
                    voices = StartCoroutine(PlayHappyVoices());
                }
            }
            else if (value.Mood == PlantMood.Sad || value.Mood == PlantMood.Cry)
            {
                if (!wilted)
                {
                    Play(AudioEvents.S_wilt);
                }
                wilted = true;
                VoiceForId(value.Mood == PlantMood.Sad ? AudioEvents.V_Sad : AudioEvents.V_Cry, value.PlantId);
            }
        }

        private IEnumerator PlayHappyVoices()
        {
            yield return null;
            if (happy.Count > 0)
            {
                VoiceForId(AudioEvents.V_Happy, happy[0].PlantId);
            }
            if (happy.Count > 1)
            {
                yield return new WaitForSecondsRealtime(.08f);
                VoiceForId(AudioEvents.V_Happy, happy[1].PlantId);
            }
            happy.Clear();
            voices = null;
        }

        private void VoiceForId(string path, string id)
        {
            for (var index = 0; index < game.Current.PlantCount; index++)
            {
                if (game.Current.PlantIdAt(index) == id)
                {
                    Voice(path, index);
                    return;
                }
            }
        }

        private void OnCheer(PlantMoodChangedEvent value) => Play(AudioEvents.S_bloom);

        private void OnMoves(MoveCountEvent value)
        {
            UpdateAdaptiveMusic();
            if (value.Limit - value.Current > GameTuning.Current.lowMovesThreshold || game.Current.Status != GameState.Playing)
            {
                StopPending(ref lowMoves);
                return;
            }
            if (placedPlant != null && value.Current > value.Previous)
            {
                StopPending(ref lowMoves);
                lowMoves = StartCoroutine(PlayAfter(AudioEvents.S_move_low, .3f, levelRevision));
            }
        }

        private IEnumerator PlayAfter(string path, float delay, int revision)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (revision == levelRevision)
            {
                Play(path);
            }
        }

        private void OnMovesAdded(MovesAddedEvent value) => Play(AudioEvents.S_extra_moves);

        private void OnSeeds(int value)
        {
            if (value > seeds && coin == null)
            {
                coin = StartCoroutine(PlayCoin());
            }
            seeds = value;
        }

        private IEnumerator PlayCoin()
        {
            yield return new WaitForSecondsRealtime(.2f);
            coin = null;
            Play(AudioEvents.S_coin);
        }

        private void OnReward(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            StopPending(ref coin);
            Play(AudioEvents.S_reward);
        }

        private void OnState(GameStateEvent value) => OnStateChangedCore(value.Current);

        private void OnStateChangedCore(GameState state)
        {
            UpdateAdaptiveMusic();
            backend.SetSnapshot(AudioEvents.Pause, state == GameState.Paused);
            backend.SetSnapshot(AudioEvents.Result, state == GameState.Won || state == GameState.Lost);
        }

        private void OnWon(LevelRuntime level)
        {
            Play(AudioEvents.S_win);
            if (PlantVoiceEnabled)
            {
                Play(AudioEvents.V_Win);
            }
        }

        private void OnLost(LevelRuntime level) => Play(AudioEvents.S_lose);

        private void OnIntroStarted(LevelRuntime level)
        {
            UpdateAdaptiveMusic();
            backend.SetSnapshot(AudioEvents.Intro, true);
        }

        private void OnIntroFinished(LevelRuntime level)
        {
            StopIntro(false);
            StartAmbience(level.Definition);
            UpdateAdaptiveMusic();
        }

        internal void StopIntroSounds() => backend.StopIntro();

        /// <summary>Plays repetitive feedback, skipping repeats of the same event inside the gap.</summary>
        internal void Tick(string path, float gap = .07f)
        {
            var now = Time.unscaledTime;
            if (lastTick.TryGetValue(path, out var last) && now - last < gap)
            {
                return;
            }
            lastTick[path] = now;
            Play(path);
        }

        internal void PlayIntro(string path) => backend.PlayOneShot(path, intro: true);
        internal void StartRain()
        {
            raining = true;
            backend.SetParameter("Rain", 1f);
            backend.StartLoop(AudioEvents.S_rain_loop);
        }

        internal void StopRain(bool immediate = false)
        {
            raining = false;
            backend.SetParameter("Rain", 0f);
            backend.StopLoop(AudioEvents.S_rain_loop, immediate);
        }

        internal void StopIntro(bool immediate = true)
        {
            StopRain(immediate);
            backend.StopIntro(immediate);
            backend.SetSnapshot(AudioEvents.Intro, false);
        }

        internal void ShopChanged(bool opened)
        {
            shopCount = Mathf.Max(0, shopCount + (opened ? 1 : -1));
            ApplySpace();
        }

        private void ApplySpace()
        {
            var chapter = game?.Current?.Definition.chapterIndex ?? 0;
            var space = "menu";
            if (shopCount > 0)
            {
                space = "shop";
            }
            else if (chapter >= 1 && chapter <= ChapterSpaces.Length)
            {
                space = ChapterSpaces[chapter - 1];
            }

            backend.SetParameter("Space", space);
        }

        private void UpdateAdaptiveMusic()
        {
            var level = game?.Current;
            var playing = level != null && level.Status == GameState.Playing && !game.IsIntroPlaying;
            var tension = playing && level.Moves.Remaining <= GameTuning.Current.lowMovesThreshold;
            var joy = 0f;
            if (playing && level.PlantCount > 0)
            {
                // MoveCountChanged fires after evaluation, for every placement and hint.
                var happyCount = 0;
                for (var i = 0; i < level.PlantCount; i++)
                {
                    if (level.MoodOf(i) == PlantMood.Happy)
                    {
                        happyCount++;
                    }
                }

                joy = (float)happyCount / level.PlantCount;
            }

            backend.SetParameter("Tension", tension ? 1f : 0f);
            backend.SetParameter("Joy", joy);
            SetLoop(ref tensionLayer, tension ? AudioEvents.Layer_Tension : null);
            SetLoop(ref joyLayer, joy > 0f ? AudioEvents.Layer_Joy : null);
        }

        private static string Ambience(LevelDefinition level)
        {
            if (level.IsNight)
            {
                return AudioEvents.A_night_amb;
            }
            return level.chapterIndex == 4 ? AudioEvents.A_market_amb : AudioEvents.A_day_amb;
        }

        internal void StartAmbience(LevelDefinition level) => SetLoop(ref ambience, Ambience(level), 1.5f);

        internal void PopupChanged(bool opened, bool duck)
        {
            if (!duck)
            {
                return;
            }
            popupCount = Mathf.Max(0, popupCount + (opened ? 1 : -1));
            backend.SetSnapshot(AudioEvents.Popup, popupCount > 0);
        }

        private void StopPending(ref Coroutine pending)
        {
            if (pending == null)
            {
                return;
            }
            StopCoroutine(pending);
            pending = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (appPaused == paused)
            {
                return;
            }

            appPaused = paused;
            backend?.SetPaused(paused);
        }

        private void LateUpdate()
        {
            if (backend is FmodAudioBackend fmod)
            {
                fmod.CollectFinishedShots();
            }
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Bind(null);
            backend.Dispose();
            Instance = null;
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
namespace TreeMates
{
    [RequireComponent(typeof(PlacementResolver))]
    public sealed class GameplayController : MonoBehaviour
    {
        [SerializeField] private LevelDefinition level;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private string initialLevelId = "level-01";
        [SerializeField, Min(0)] private int levelIndex;
        [SerializeField] private Transform boardRoot;
        [SerializeField] private Transform waitingArea;
        [SerializeField] private PlantView plantPrefab;
        [SerializeField] private SlotView slotPrefab;
        [SerializeField] private Camera worldCamera;
        private PlantRuntime[] plants;
        private SlotRuntime[] slots;
        private Vector3[] waitingPositions;
        private PlantDragController activePress;
        private BoardTapSurface tapSurface;
        private PlantRuntime inspectedPlant;
        private LevelRuntime abandoned;
        private CampaignGameplayUI campaignUI;
        private Rect cameraSafeArea;
        private Vector2Int cameraScreen;
        private Rect boardArea;
        private Bounds trayBounds;
        private Vector2 campaignGridOrigin;
        private float campaignCellSize;
        private float campaignRowPitch = 1f;
        private const float BoardMargin = .24f;
        private const float PotScale = .8f;
        private const float PlantScale = .72f;
        // The visual stack extends above the center of the touch cell.
        private const float BoardVisualTop = PotScale * .25f + PlantScale * (.43f + .575f);
        private const float BoardVisualBottom = PotScale * (.065f + .495f);

        /// <summary>Returns the padded campaign floor in world coordinates.</summary>
        public Rect BoardArea => boardArea;
        internal float WishStripScale { get; private set; } = 1f;
        internal float WishStripY => UsesCampaignUI
            ? trayBounds.max.y + BoardMargin + PlantNeedBubble.PanelHeight * WishStripScale * .5f
            : TrayY + 1.55f + PlantNeedBubble.PanelHeight * .5f;
        private float trayOffset;
        private float trayTravel;
        private int waitingCount;
        // GDD 11 S05: the waiting plants stand inside the brown trough of the wooden tray (GameTuning).
        private static float TrayPitch => GameTuning.Current.trayPitch;
        internal static float CampaignTrayWidth => GameTuning.Current.trayWidth;
        internal static float CampaignTrayHeight => GameTuning.Current.trayHeight;
        private static int TrayVisibleCount => GameTuning.Current.trayVisibleCount;
        internal static float CampaignTrayY => GameTuning.Current.trayBottomY + CampaignTrayHeight * .5f;
        internal bool UsesCampaignUI => catalog != null && catalog.chapters.Length > 0 &&
            catalog.chapters[0].levels.Length > 1;
        internal Canvas IntroCanvas => campaignUI ? campaignUI.Canvas : FindObjectOfType<Canvas>();
        internal bool CanScrollTray => UsesCampaignUI && waitingCount > TrayVisibleCount &&
            State.Status == GameState.Playing && !Game.IsIntroPlaying;
        private float TrayY => UsesCampaignUI ? CampaignTrayY : -3.55f;
        public PlantRuntime SelectedPlant { get; private set; }
        public GameManager Game { get; } = new GameManager();
        public LevelRuntime State => Game.Current;
        public Camera WorldCamera => worldCamera;
        public PlacementResolver Placement { get; private set; }
        public LevelLoader Loader { get; private set; }
        public LevelCatalog Catalog => catalog;
        public ChapterDefinition Chapter => catalog != null ? catalog.FindChapter(State?.Definition) : null;
        public LevelProgressService Progress { get; private set; }
        public static bool SkipIntroForTests { get; set; }

        private TelemetryAttempt telemetry;
        private LevelIntroView intro;
        private Coroutine hintFlight;
        private PlantRuntime flyingPlant;
        private int flyingTarget;
        internal bool IsHintAnimating => hintFlight != null;
        // True while the layout is refitted to a new screen size: views jump instead of gliding.
        private bool snapViews;
        private void Awake()
        {
            var request = GameSession.RequestedLevelId;
            var prototype = !string.IsNullOrEmpty(request) && catalog != null &&
                System.Array.Exists(catalog.levels, item => item != null && item.levelId == request);
            if (!prototype)
            {
                var useDemo = request != null && request.StartsWith("demo-d", System.StringComparison.Ordinal);
                var requestedCatalog = Resources.Load<LevelCatalog>(useDemo ? "DemoCatalog" : "GameCatalog");
                if (requestedCatalog != null && requestedCatalog.levels.Length > 0)
                {
                    catalog = requestedCatalog;
                    initialLevelId = catalog.levels[0].levelId;
                }
            }

            Placement = GetComponent<PlacementResolver>();
            Loader = new LevelLoader(catalog, Game);
            Game.Progress = PlayerProgress.Shared;
            Progress = new LevelProgressService(catalog, Game.Events, Game.Progress);
            telemetry = new TelemetryAttempt(Game);
            if(GetComponent<GameplaySceneFlow>()==null) gameObject.AddComponent<GameplaySceneFlow>();
        }
        private void OnEnable()
        {
            Game.PlayLevelIntros = !SkipIntroForTests;
            Game.Events.LevelLoaded += BuildViews;
            Game.Events.LevelIntroStarted += StartIntro;
            Game.Events.PlacementCommitted += OnPlacementCommitted;
            Game.Events.PlacementRejected += OnPlacementRejected;
            Game.Events.LevelRestarted += OnRestarted;
            Game.Events.GameStateChanged += OnGameState;
            Game.Events.HintProvided += OnHintProvided;
            Game.Events.PlantMoodChanged += OnMoodChanged;
            Game.Events.PlantCheered += OnPlantCheered;
            Game.Events.ConditionStateChanged += OnConditionsChanged;
        }
        private void OnDisable()
        {
            Game.PlayLevelIntros = false;
            Game.Events.LevelLoaded -= BuildViews;
            Game.Events.LevelIntroStarted -= StartIntro;
            if (intro)
            {
                intro.Discard();
                intro = null;
            }
            Game.Events.PlacementCommitted -= OnPlacementCommitted;
            Game.Events.PlacementRejected -= OnPlacementRejected;
            Game.Events.LevelRestarted -= OnRestarted;
            Game.Events.GameStateChanged -= OnGameState;
            Game.Events.HintProvided -= OnHintProvided;
            Game.Events.PlantMoodChanged -= OnMoodChanged;
            Game.Events.PlantCheered -= OnPlantCheered;
            Game.Events.ConditionStateChanged -= OnConditionsChanged;
            CancelPointer();
            StopHintFlight();
            if(Placement!=null) Placement.ClearSession();
            GameFx.StopAmbient();
        }
        private void OnDestroy() { telemetry?.Dispose(); if(Progress!=null) Progress.Dispose(); }
        private void OnPlacementCommitted(PlacementEvent value)
        {
            OnPlacement(value);
            if (!Game.IsIntroPlaying && CanShowPlacementFeedback(value) && value.PlantIndex >= 0)
            {
                slots[value.TargetSlot].GetComponent<SlotView>().ShowPlacementFeedback(
                    State.ConditionOf(value.PlantIndex) ? UiSkin.Green : UiSkin.Orange);
            }
        }

        private void OnPlacementRejected(PlacementEvent value)
        {
            OnPlacement(value);
            if (value.Reason == PlacementRejection.Locked && CanShowPlacementFeedback(value))
            {
                slots[value.TargetSlot].GetComponent<SlotView>().ShowPlacementFeedback(UiSkin.DangerInk);
            }
        }

        private bool CanShowPlacementFeedback(PlacementEvent value) =>
            UsesCampaignUI && slots != null && value.TargetSlot >= 0 && value.TargetSlot < slots.Length &&
            slots[value.TargetSlot];

        private void OnPlacement(PlacementEvent value)
        {
            if (flyingPlant != null && (flyingPlant.Index == value.DisplacedPlantIndex ||
                (flyingPlant.Index == value.PlantIndex && State.PositionOf(flyingPlant.Index) != flyingTarget)))
            {
                StopHintFlight();
            }

            RestoreViews();
            if (State != null && State.Definition.chapterIndex >= 3 &&
                (SelectedPlant || inspectedPlant || Placement.ActivePlant))
            {
                RefreshPositionWishes();
            }
        }

        private void OnMoodChanged(PlantMoodChangedEvent value)
        {
            FindPlantView(value.PlantId)?.SetMood(value.Mood);
        }

        private void OnPlantCheered(PlantMoodChangedEvent value)
        {
            FindPlantView(value.PlantId)?.PlayCheer();
            DropCheerPetals(value.PlantId);
        }

        /// <summary>
        /// Cây vừa vui thả vài cánh hoa rơi xuống đất trong chậu của nó (vật lý thật, xem PetalDrop).
        /// </summary>
        private void DropCheerPetals(string plantId)
        {
            if (GameTuning.Current.reduceUiMotion)
            {
                return;
            }
            for (var i = 0; i < plants.Length; i++)
            {
                var plant = plants[i];
                if (State.PlantIdAt(i) != plantId || !plant || !plant.CurrentSlot)
                {
                    continue;
                }

                var tuning = GameTuning.Current;
                var pot = plant.CurrentSlot.transform.position;
                var groundY = pot.y + PotHeight * tuning.cheerPetalGroundHeight;
                var from = new Vector3(pot.x, groundY + PotHeight * tuning.cheerPetalStartHeight, 0f);
                // Cánh hoa cùng màu với hoa của cây.
                var tint = PrototypeArt.PlantTint(plant.Definition.color);
                PetalDrop.Drop(from, groundY, PotHeight * tuning.cheerPetalGroundWidth, tint);
                return;
            }
        }

        private PlantView FindPlantView(string plantId)
        {
            for (var i = 0; i < plants.Length; i++)
            {
                if (State.PlantIdAt(i) == plantId)
                {
                    return plants[i].GetComponent<PlantView>();
                }
            }

            return null;
        }

        private void OnConditionsChanged(ConditionStateEvent value)
        {
            var visiblePlant = inspectedPlant ? inspectedPlant : SelectedPlant;
            if (visiblePlant)
            {
                visiblePlant.GetComponent<PlantView>().ShowNeeds(visiblePlant);
            }
        }

        private void OnHintProvided(HintEvent value)
        {
            if (plants == null)
            {
                return;
            }

            var plant = plants[value.Placement.PlantIndex];
            var start = plant.transform.position;
            if (UsesCampaignUI && value.Placement.SourceSlot < 0)
            {
                start.x = Mathf.Clamp(start.x, -4f, 4f);
                plant.GetComponent<PlantView>().SetTrayVisible(true);
            }
            StopHintFlight();
            CancelPointer();

            if (IsAtHintTarget(plant, value.Placement.TargetSlot))
            {
                flyingPlant = plant;
                flyingTarget = value.Placement.TargetSlot;
                hintFlight = StartCoroutine(FlyToPot(plant, value.Placement.TargetSlot, start));
            }
        }

        private IEnumerator FlyToPot(PlantRuntime plant, int slot, Vector3 start)
        {
            var tuning = GameTuning.Current;
            var duration = Mathf.Max(.01f, tuning.hintFlightSeconds);
            var target = SeatedPosition(slots[slot]);
            var view = plant.GetComponent<PlantView>();
            view.SetHintHighlighted(true);
            var trailTime = 0f;
            for (var elapsed = 0f; elapsed < duration && IsAtHintTarget(plant, slot); elapsed += Time.unscaledDeltaTime)
            {
                var progress = elapsed / duration;
                var height = tuning.reduceUiMotion ? 0f : Mathf.Sin(progress * Mathf.PI) * .45f;
                plant.SetPosition(Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, progress)) + Vector3.up * height);
                if (UsesCampaignUI && !tuning.reduceUiMotion && elapsed >= trailTime)
                {
                    // GDD 9: a short sparkling trail behind the plant the hint is moving.
                    GameFx.Trail(plant.transform.position);
                    trailTime = elapsed + GameTuning.Current.hintTrailGap;
                }
                yield return null;
            }

            if (IsAtHintTarget(plant, slot))
            {
                GameAudio.Instance?.Play(AudioEvents.S_drop);
                if (UsesCampaignUI)
                {
                    view.PlayLanding();
                }
            }
            StopHintFlight(false);
            RestoreViews();
        }

        private bool IsAtHintTarget(PlantRuntime plant, int slot)
        {
            return plant != null && !plant.IsDragging && State.PositionOf(plant.Index) == slot;
        }

        private void StopHintFlight(bool stopCoroutine = true)
        {
            if (hintFlight != null && stopCoroutine)
            {
                StopCoroutine(hintFlight);
            }

            if (flyingPlant != null)
            {
                flyingPlant.GetComponent<PlantView>().SetHintHighlighted(false);
            }

            hintFlight = null;
            flyingPlant = null;
        }

        private void OnRestarted(LevelRuntime value)
        {
            StopHintFlight();
            CancelPointer();
            RestoreViews();
        }

        private void OnGameState(GameStateEvent value)
        {
            if (value.Current != GameState.Playing)
            {
                CancelPointer();
            }

            RestoreViews();
        }

        private void Start()
        {
            if (UsesCampaignUI)
            {
                var legacy = System.Array.Find(FindObjectsOfType<Canvas>(), canvas => canvas.name == "Canvas");
                if (legacy)
                {
                    campaignUI = gameObject.AddComponent<CampaignGameplayUI>();
                    campaignUI.Bind(this, legacy);
                }
            }

            var resumeRequested = GameSession.ConsumeResumeRequest();
            var requestedLevel = GameSession.ConsumeRequestedLevel();
            if (!resumeRequested && !string.IsNullOrEmpty(requestedLevel))
            {
                initialLevelId = requestedLevel;
            }

            if (boardRoot)
            {
                boardRoot.position = Vector3.zero;
            }

            if (waitingArea)
            {
                waitingArea.position = Vector3.zero;
            }

            RefreshCamera();
            if (catalog != null && (catalog.chapters.Length == 0 ||
                (initialLevelId?.StartsWith("demo-d", System.StringComparison.Ordinal) ?? false)))
            {
                Loader.ValidateAndLogCatalog();
            }

            if (State != null)
            {
                return;
            }

            if (resumeRequested)
            {
                if (Resume())
                {
                    return;
                }

                if (campaignUI)
                {
                    campaignUI.ShowUnavailableLevel("uiResumeUnavailable");
                    return;
                }
                Abandon();
            }

            if (catalog != null)
            {
                if (catalog.levels != null && !Loader.LoadById(initialLevelId) &&
                    levelIndex >= 0 && levelIndex < catalog.levels.Length && catalog.levels[levelIndex])
                {
                    Game.LoadLevel(catalog.levels[levelIndex]);
                }
            }
            else if (level)
            {
                Game.LoadLevel(level);
            }

            if (State == null && campaignUI)
            {
                campaignUI.ShowUnavailableLevel();
            }
        }

        /// <summary>Returns the unfinished session, if saved.</summary>
        public bool TryGetUnfinished(out UnfinishedLevel snapshot) => Game.Progress.TryGetUnfinished(out snapshot);

        /// <summary>Restores the unfinished session from the active catalog.</summary>
        public bool Resume()
        {
            if (!TryGetUnfinished(out var snapshot))
            {
                return false;
            }

            var definition = catalog != null
                ? System.Array.Find(catalog.levels ?? System.Array.Empty<LevelDefinition>(),
                    item => item != null && item.levelId == snapshot.levelId)
                : level;
            // Restart only known resized boards. Incomplete saves still use the recovery dialog.
            if (definition && definition.chapterIndex > 0 && snapshot.plantIds != null)
            {
                var id = definition.levelId;
                var oldSprinkler = id == "c2-l03" && snapshot.plantIds.Length == 4 &&
                    snapshot.slotIds?.Length == 4 && definition.plants.Length == 6;
                var previouslyLarger = snapshot.plantIds.Length > definition.plants.Length &&
                    (CampaignOnboarding.Topic(id).Length > 0 || id == "c2-l02" || id == "c2-l04" || id == "c2-l06" ||
                        id == "c3-l02");
                // The night practice and the next two boards changed size when the light lessons merged.
                var reordered = snapshot.slotIds?.Length == snapshot.plantIds.Length &&
                    ((id == "c4-l08" && snapshot.plantIds.Length == 12 && definition.plants.Length == 6) ||
                     (id == "c4-l09" && snapshot.plantIds.Length == 17 && definition.plants.Length == 12) ||
                     (id == "c4-l10" && snapshot.plantIds.Length == 4 && definition.plants.Length == 17));
                if (oldSprinkler || previouslyLarger || reordered)
                {
                    return LoadLevel(id);
                }
            }

            var resumed = Game.Resume(definition);
            if (resumed)
            {
                abandoned = null;
            }

            return resumed;
        }

        /// <summary>Discards the save before leaving the current attempt.</summary>
        public void Abandon()
        {
            abandoned = State;
            Game.Progress.Abandon();
        }

        /// <summary>Persists the current attempt on exit or when the app enters the background.</summary>
        public void SaveAttempt()
        {
            if (State != null && State != abandoned &&
                (State.Status == GameState.Playing || State.Status == GameState.Paused))
            {
                Game.Progress.Checkpoint(State);
            }
            else
            {
                Game.Progress?.Save();
            }
        }

        private bool appPaused;

        private void Update()
        {
            if (appPaused || telemetry == null)
            {
                return;
            }
            telemetry.Tick(Time.unscaledDeltaTime);
        }

        public int ElapsedPlaySeconds => telemetry?.ElapsedSeconds ?? 0;

        private void OnApplicationPause(bool paused)
        {
            appPaused = paused;
            if (paused)
            {
                SaveAttempt();
            }
        }

        private void OnApplicationQuit() => SaveAttempt();

        internal void ReplayLevel()
        {
            telemetry?.Close("replay");
            LoadLevel(State.LevelId);
        }

        public bool LoadLevel(string levelId)
        {
            bool loaded = Loader != null && Loader.LoadById(levelId);
            if (loaded) level = State.Definition;
            return loaded;
        }
        public bool CanLoadNextLevel(string levelId)
        {
            if(catalog==null || catalog.levels==null) return false;
            for(int i=0;i<catalog.levels.Length-1;i++)
                if(catalog.levels[i]!=null && catalog.levels[i].levelId==levelId) return true;
            return false;
        }
        public bool LoadNextLevel(string levelId)
        {
            if(catalog==null || catalog.levels==null) return false;
            for(int i=0;i<catalog.levels.Length-1;i++)
                if(catalog.levels[i]!=null && catalog.levels[i].levelId==levelId)
                {
                    levelIndex=i+1;
                    return LoadLevel(catalog.levels[levelIndex].levelId);
                }
            return false;
        }
        public bool LoadPreviousLevel(string levelId)
        {
            if(catalog==null || catalog.levels==null) return false;
            for(int i=1;i<catalog.levels.Length;i++)
                if(catalog.levels[i]!=null && catalog.levels[i].levelId==levelId)
                { levelIndex=i-1; return LoadLevel(catalog.levels[levelIndex].levelId); }
            return false;
        }
        public void LoadLevel(int index)
        {
            if (catalog == null || catalog.levels == null || index < 0 || index >= catalog.levels.Length) { Debug.LogError("Invalid catalog level index.",this); return; }
            levelIndex = index; LoadLevel(catalog.levels[index].levelId);
        }
        private void BuildViews(LevelRuntime runtime)
        {
            if (intro)
            {
                intro.Discard();
            }

            StopHintFlight();
            Placement.ClearSession();
            CancelPointer();
            inspectedPlant = null;
            DestroyPieces(plants);
            DestroyPieces(slots);
            PetalDrop.ClearAll();
            level = runtime.Definition;
            RefreshCamera();

            slots = new SlotRuntime[level.slots.Length];
            for (var i = 0; i < slots.Length; i++)
            {
                var view = Instantiate(slotPrefab, boardRoot);
                var slot = view.GetComponent<SlotRuntime>();
                slots[i] = slot;
                slot.Initialize(level.slots[i], this, i);
                PositionSlot(slot);
                view.BuildEnvironment(runtime, i);
                if (!Game.IsIntroPlaying)
                {
                    view.RevealEnvironment();
                }
                view.GetComponent<SpriteRenderer>().sortingOrder = 0;
                if (UsesCampaignUI)
                {
                    view.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder =
                        PotRowOrder(level.slots[i].gridPosition.y);
                }
            }

            DrawFixtures(level.lampCells, true);
            DrawFixtures(level.sprayCells, false);
            plants = new PlantRuntime[level.plants.Length];
            waitingPositions = new Vector3[plants.Length];
            trayOffset = 0f;
            trayTravel = TrayPitch;
            var columns = Mathf.Min(12, plants.Length);
            var rows = TrayRows;
            for (var i = 0; i < plants.Length; i++)
            {
                var view = Instantiate(plantPrefab, waitingArea ? waitingArea : boardRoot);
                plants[i] = view.GetComponent<PlantRuntime>();
                plants[i].Initialize(level.plants[i], this, i);
                view.GetComponent<SpriteRenderer>().sortingOrder = 6;
                var row = i / columns;
                var rowCount = Mathf.Min(columns, plants.Length - row * columns);
                var center = (rowCount - 1) * .5f;
                waitingPositions[i] = new Vector3((i % columns - center) * TrayFlowerHeight,
                    TrayY + ((rows - 1) * .5f - row) * TrayFlowerHeight, 0);
            }

            Placement.Initialize(this, slots);
            RestoreViews();
        }

        private static void DestroyPieces<T>(T[] pieces) where T : Component
        {
            if (pieces == null)
            {
                return;
            }

            foreach (var piece in pieces)
            {
                piece.gameObject.SetActive(false);
                Destroy(piece.gameObject);
            }
        }

        private Transform fixtures;

        private void DrawFixtures(GridCellReference[] cells, bool lamp)
        {
            if (lamp)
            {
                if (fixtures)
                {
                    fixtures.gameObject.SetActive(false);
                    Destroy(fixtures.gameObject);
                }

                fixtures = new GameObject("BoardFixtures").transform;
                fixtures.SetParent(boardRoot, false);
            }

            if (cells == null)
            {
                return;
            }

            foreach (var cell in cells)
            {
                var fixture = new GameObject(lamp ? "Lamp" : "Sprinkler").transform;
                fixture.SetParent(fixtures, false);
                PositionFixture(fixture, cell.gridPosition);
                if (UsesCampaignUI)
                {
                    fixture.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder =
                        PotRowOrder(cell.gridPosition.y);
                }
                if (lamp)
                {
                    var off = new GameObject("UnpoweredLamp").transform;
                    off.SetParent(fixture, false);
                    DrawLampFixture(off, false, 3);
                    var powered = new GameObject("PoweredLamp").transform;
                    powered.SetParent(fixture, false);
                    DrawLampFixture(powered, true, 4);
                    off.gameObject.SetActive(Game.IsIntroPlaying || !level.IsNight);
                    powered.gameObject.SetActive(!Game.IsIntroPlaying && level.IsNight);
                    continue;
                }

                var blue = PrototypeArt.Hex("539EBB");
                var can = ArtLibrary.Find("Pots/watering_can");
                if (can)
                {
                    PrototypeArt.Part(fixture, "SprinklerBase", can, Color.white, Vector2.down * .055f,
                        new Vector2(.48f, .4f), 3);
                }
                else
                {
                    PrototypeArt.Part(fixture, "SprinklerBase", "Rounded", blue, Vector2.down * .12f,
                        new Vector2(.24f, .13f), 3);
                    PrototypeArt.Stroke(fixture, blue, Vector2.down * .1f, Vector2.up * .055f, .095f, 3);
                    PrototypeArt.Stroke(fixture, blue, new Vector2(-.11f, .055f), new Vector2(.11f, .055f), .08f, 3);
                }
                var spray = new GameObject("PoweredSprinkler").transform;
                spray.SetParent(fixture, false);
                spray.gameObject.SetActive(!Game.IsIntroPlaying && level.environment == EnvironmentType.Spray);
                for (var i = -1; i <= 1; i++)
                {
                    PrototypeArt.Part(spray, "SprayDrop", "Drop", blue, new Vector2(i * .14f, .17f - Mathf.Abs(i) * .035f),
                        new Vector2(.065f, .092f), 3);
                }
            }
        }

        private static void DrawLampFixture(Transform parent, bool powered, int order)
        {
            var lamp = ArtLibrary.Find(powered ? "Pots/lamp_on" : "Pots/lamp_off");
            if (lamp)
            {
                PrototypeArt.Part(parent, "LampArt", lamp, Color.white, Vector2.zero, new Vector2(.52f, .63f), order);
            }
            else
            {
                PlantNeedBubble.DrawLamp(parent, powered, order);
            }
        }

        private void StartIntro(LevelRuntime runtime)
        {
            intro = new GameObject("LevelIntro").AddComponent<LevelIntroView>();
            intro.transform.SetParent(transform, false);
            intro.Play(this, runtime, plants, slots, fixtures);
        }

        internal Vector3 GridPosition(Vector2Int cell)
        {
            if (UsesCampaignUI)
            {
                return campaignGridOrigin + GridOffset(cell, campaignRowPitch) * CellSize;
            }

            return new Vector3((cell.x - (level.boardWidth - 1) * .5f) * CellSize,
                1.35f + ((level.boardHeight - 1) * .5f - cell.y) * CellSize, 0f);
        }

        private const float LampBottom = .425f;
        private const float SprinklerBottom = .344f;

        private Vector2 GridOffset(Vector2Int cell, float pitch)
        {
            var y = -cell.y * pitch;
            if (cell.y < 0)
            {
                // The first flower row must not obscure the lamp or the sprinkler above it.
                y = Mathf.Max(y, BoardVisualTop + (level.IsNight ? LampBottom : SprinklerBottom));
            }
            return new Vector2(cell.x, y);
        }

        private static int PotRowOrder(int row) => row * 2;

        internal float CellSize => UsesCampaignUI ? campaignCellSize :
            Mathf.Min(2.55f, 8.4f / level.boardWidth, 5.55f / level.boardHeight);

        private float PotHeight => CellSize * (UsesCampaignUI ? PotScale : .67f);

        private void PositionSlot(SlotRuntime slot)
        {
            slot.transform.position = GridPosition(level.slots[slot.Index].gridPosition);
            slot.transform.localScale = Vector3.one * PotHeight;
            if (UsesCampaignUI)
            {
                slot.GetComponent<BoxCollider2D>().size = new Vector2(1f, campaignRowPitch) / PotScale;
            }
        }

        private void PositionFixture(Transform fixture, Vector2Int cell)
        {
            fixture.position = GridPosition(cell);
            fixture.localScale = Vector3.one * CellSize * 1.35f;
        }

        // RefreshCamera resets the cover scale before each fit. Anchor the floor even with asymmetric insets.
        private void AlignFloor(SpriteRenderer background, float floorStart, float top)
        {
            var viewBottom = worldCamera.transform.position.y - worldCamera.orthographicSize;
            var viewTop = worldCamera.transform.position.y + worldCamera.orthographicSize;
            var heightBelow = (top - viewBottom) / (1f - floorStart);
            var heightAbove = (viewTop - top) / Mathf.Max(.01f, floorStart);
            var requiredHeight = Mathf.Max(heightBelow, heightAbove);
            var art = background.transform;
            art.localScale *= Mathf.Max(1f, requiredHeight / background.bounds.size.y);
            var floorY = Mathf.Lerp(background.bounds.max.y, background.bounds.min.y, floorStart);
            art.position += Vector3.up * (top - floorY);
        }

        private void FitBoard()
        {
            if (!UsesCampaignUI || !level || !worldCamera || level.slots.Length == 0)
            {
                return;
            }

            var background = GameObject.Find("TreeMatesGardenBackground").GetComponent<SpriteRenderer>();
            var floorStart = Chapter ? Chapter.boardAreaTop : .32f;
            var min = Vector2.zero;
            var max = Vector2.zero;
            var firstRow = int.MaxValue;
            var lastRow = int.MinValue;
            Measure(1f);
            var span = max - min + new Vector2(.26f, .38f);
            var tuning = GameTuning.Current;
            // Reserve a stable strip for the entire level, so selecting a plant never shifts the pots.
            var ceiling = Mathf.Min(tuning.maxFloorTop, CampaignGameplayUI.HeaderBottomWorld - BoardMargin);
            var bottom = trayBounds.max.y + BoardMargin;
            var preferredHeight = span.y * tuning.preferredTouchCell;
            var hasStrip = System.Array.Exists(level.plants, plant =>
                plant.needs.Exists(need => need.type != PlantNeedType.Position));
            WishStripScale = 1f;
            if (hasStrip)
            {
                var available = ceiling - bottom - 2f * BoardMargin;
                WishStripScale = Mathf.Clamp(available / (preferredHeight + PlantNeedBubble.PanelHeight),
                    tuning.minWishStripScale, 1f);
                bottom += PlantNeedBubble.PanelHeight * WishStripScale + BoardMargin;
            }
            var naturalTop = (.5f - floorStart) * CampaignLayout.ReferenceSize.y / 100f;
            var preferredTop = bottom + preferredHeight + BoardMargin;
            var top = Mathf.Min(Mathf.Max(naturalTop, preferredTop), ceiling);
            AlignFloor(background, floorStart, top);
            var halfWidth = CampaignLayout.ReferenceSize.x / 200f - BoardMargin;
            boardArea = Rect.MinMaxRect(-halfWidth, bottom, halfWidth, top - BoardMargin);
            var height = Mathf.Max(.01f, boardArea.height);
            var widthCell = Mathf.Min(tuning.maxCellSize, boardArea.width / span.x);
            campaignRowPitch = 1f;
            // GDD 8.3: tall boards limited by the floor height pack rows closer so pots can grow.
            if (height / span.y < widthCell && lastRow > firstRow)
            {
                var rows = lastRow - firstRow;
                var extra = span.y - rows;
                campaignRowPitch = Mathf.Clamp((height / widthCell - extra) / rows, Mathf.Min(tuning.minRowPitch, 1f), 1f);
                Measure(campaignRowPitch);
                span = max - min + new Vector2(.26f, .38f);
            }

            campaignCellSize = Mathf.Min(widthCell, height / span.y);
            campaignGridOrigin = boardArea.center - (min + max) * (.5f * CellSize);

            void Measure(float rowPitch)
            {
                min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                foreach (var slot in level.slots)
                {
                    Include(slot.gridPosition, .4f, BoardVisualTop, BoardVisualBottom, rowPitch);
                }

                foreach (var lamp in level.lampCells ?? System.Array.Empty<GridCellReference>())
                {
                    Include(lamp.gridPosition, .351f, .425f, LampBottom, rowPitch);
                }

                foreach (var spray in level.sprayCells ?? System.Array.Empty<GridCellReference>())
                {
                    Include(spray.gridPosition, .324f, .292f, SprinklerBottom, rowPitch);
                }
            }

            void Include(Vector2Int cell, float halfWidth, float above, float below, float rowPitch)
            {
                firstRow = Mathf.Min(firstRow, cell.y);
                lastRow = Mathf.Max(lastRow, cell.y);
                var center = GridOffset(cell, rowPitch);
                min = Vector2.Min(min, center - new Vector2(halfWidth, below));
                max = Vector2.Max(max, center + new Vector2(halfWidth, above));
            }
        }

        private float MaxTrayOffset => Mathf.Max(0, waitingCount - TrayVisibleCount) * TrayPitch;
        private int TrayRows => UsesCampaignUI ? 1 : Mathf.CeilToInt(plants.Length / 12f);
        private float TrayFlowerHeight => UsesCampaignUI ? GameTuning.Current.trayPlantHeight :
            Mathf.Min(1.9f, 8.2f / Mathf.Min(12, plants.Length), 2.75f / TrayRows);
        // The feet of a waiting plant rest on the floor of the tray trough.
        private float TrayPlantY => GameTuning.Current.trayBottomY + GameTuning.Current.trayPlantFeet +
            TrayFlowerHeight * PlantView.ArtHeight * .5f;
        private float PlantedFlowerHeight => UsesCampaignUI
            ? CellSize * PlantScale
            : CellSize * .65f;

        /// <summary>Returns the resting position of a plant in a pot.</summary>
        public Vector3 SeatedPosition(SlotRuntime slot) =>
            slot.transform.position + Vector3.up * (PotHeight * .25f + PlantedFlowerHeight * .43f);

        /// <summary>Highlights the pot under a dragged pointer.</summary>
        public void PreviewDrop(PlantRuntime plant, Vector2 point) => Placement.Preview(plant, point);

        internal void RefreshCamera()
        {
            if (!worldCamera)
            {
                return;
            }

            cameraSafeArea = PortraitViewport.SafeArea;
            cameraScreen = PortraitViewport.Size;
            worldCamera.rect = new Rect(0f, 0f, 1f, 1f);
            worldCamera.aspect = (float)cameraScreen.x / Mathf.Max(1, cameraScreen.y);
            if (UsesCampaignUI)
            {
                var unitsPerPixel = .01f / PortraitViewport.FitScale(cameraSafeArea);
                worldCamera.orthographicSize = cameraScreen.y * unitsPerPixel * .5f;
                var center = ((Vector2)cameraScreen * .5f - cameraSafeArea.center) * unitsPerPixel;
                worldCamera.transform.position = new Vector3(center.x, center.y, worldCamera.transform.position.z);
            }
            else
            {
                worldCamera.orthographicSize = Mathf.Max(7.2f, 5.4f / worldCamera.aspect);
            }
            var night = State != null && State.Definition.IsNight;
            var chapter = Chapter;
            Color? chapterColor = chapter != null ? (night ? chapter.nightBackground : chapter.dayBackground) : (Color?)null;
            TreeMatesArt.ApplyGameplayBackground(worldCamera, night, UsesCampaignUI ? chapter?.dayBackground : chapterColor,
                UsesCampaignUI ? chapter?.index ?? 0 : 0, State?.Definition.chapterIndex ?? 0);
            var tray = GameObject.Find("GardenFlowerTray");
            if (tray)
            {
                trayBounds = tray.GetComponent<SpriteRenderer>().bounds;
            }
            FitBoard();
            if (UsesCampaignUI && level != null && boardArea.width > 0f)
            {
                // GDD 9 "Nền": slow pollen by day, fireflies by night over the board.
                GameFx.Ambient(boardArea, level.IsNight);
            }
            if (!tapSurface)
            {
                var surface = new GameObject("BoardTapSurface");
                surface.transform.SetParent(transform, false);
                surface.layer = LayerMask.NameToLayer("Ignore Raycast");
                surface.AddComponent<BoxCollider2D>().isTrigger = true;
                tapSurface = surface.AddComponent<BoardTapSurface>();
                tapSurface.Controller = this;
            }

            var raycaster = worldCamera.GetComponent<Physics2DRaycaster>();
            if (raycaster)
            {
                raycaster.eventMask |= (1 << tapSurface.gameObject.layer) | (1 << slotPrefab.gameObject.layer);
            }

            tapSurface.transform.position = new Vector3(worldCamera.transform.position.x, worldCamera.transform.position.y, 5f);
            tapSurface.GetComponent<BoxCollider2D>().size =
                new Vector2(worldCamera.orthographicSize * worldCamera.aspect, worldCamera.orthographicSize) * 2f;
        }

        private void LateUpdate()
        {
            if (cameraSafeArea == PortraitViewport.SafeArea && cameraScreen == PortraitViewport.Size)
            {
                return;
            }

            RefreshCamera();
            if (!UsesCampaignUI || slots == null)
            {
                return;
            }

            StopHintFlight();
            if (activePress || Placement.ActivePlant)
            {
                CancelPointer();
            }

            foreach (var slot in slots)
            {
                PositionSlot(slot);
            }

            var fixtureIndex = 0;
            foreach (var cells in new[] { level.lampCells, level.sprayCells })
            {
                if (cells == null)
                {
                    continue;
                }

                foreach (var cell in cells)
                {
                    PositionFixture(fixtures.GetChild(fixtureIndex++), cell.gridPosition);
                }
            }

            // A new screen size moves everything at once: plants jump to their places instead of gliding.
            snapViews = true;
            RestoreViews();
            snapViews = false;
        }

        internal void ScrollTray(Vector2 wheelDelta)
        {
            var axis = Mathf.Abs(wheelDelta.x) > Mathf.Abs(wheelDelta.y) ? wheelDelta.x : wheelDelta.y;
            ScrollTray(axis * 3f);
        }

        internal void ScrollTray(float horizontalPixels)
        {
            if (!CanScrollTray)
            {
                return;
            }
            ClearSelection();
            var worldDelta = horizontalPixels * .01f / PortraitViewport.FitScale(cameraSafeArea);
            var previous = trayOffset;
            trayOffset = Mathf.Clamp(trayOffset - worldDelta, 0, MaxTrayOffset);
            PlayTrayFeedback(previous, worldDelta);
            RestoreViews();
        }

        private void PlayTrayFeedback(float previous, float requested)
        {
            if (Mathf.Approximately(previous, trayOffset))
            {
                // The player keeps pushing against the first or last plant.
                if (Mathf.Abs(requested) > .02f)
                {
                    GameAudio.Instance?.Tick(AudioEvents.U_locked, .45f);
                }
                return;
            }

            trayTravel += Mathf.Abs(trayOffset - previous);
            var reachedEnd = trayOffset <= 0f || trayOffset >= MaxTrayOffset;
            if (trayTravel >= TrayPitch * .5f || reachedEnd)
            {
                trayTravel = 0f;
                GameAudio.Instance?.Tick(AudioEvents.U_scroll);
            }
        }

        /// <summary>GDD 9 "Thắng màn": petals fall over the whole garden.</summary>
        internal void CelebrateVictory()
        {
            if (!worldCamera || !UsesCampaignUI)
            {
                return;
            }

            var height = worldCamera.orthographicSize * 2f;
            var width = height * worldCamera.aspect;
            var center = (Vector2)worldCamera.transform.position;
            GameFx.Petals(new Rect(center - new Vector2(width, height) * .5f, new Vector2(width, height)));
        }

        internal void SetVictoryBounce(float height)
        {
            foreach (var plant in plants)
            {
                if (plant.CurrentSlot)
                {
                    plant.SetPosition(SeatedPosition(plant.CurrentSlot) + Vector3.up * height);
                }
            }
        }

        internal bool BeginPlantPress(PlantDragController press)
        {
            if (Game.IsIntroPlaying || activePress || Placement.ActivePlant != null)
            {
                return false;
            }

            activePress = press;
            return true;
        }

        internal void EndPlantPress(PlantDragController press)
        {
            if (activePress == press)
            {
                activePress = null;
            }
        }

        internal void ShowInspection(PlantRuntime plant)
        {
            inspectedPlant = plant;
            GameAudio.Instance?.Tick(AudioEvents.S_hover);
            GameAudio.Instance?.Think(plant.Index);
            if (SelectedPlant)
            {
                SelectedPlant.GetComponent<PlantView>().HideNeeds();
            }

            plant.GetComponent<PlantView>().ShowNeeds(plant);
            RefreshPositionWishes();
        }

        internal void HideInspection(PlantRuntime plant)
        {
            if (!plant || inspectedPlant != plant)
            {
                return;
            }

            inspectedPlant = null;
            plant.GetComponent<PlantView>().HideNeeds();
            if (SelectedPlant)
            {
                SelectedPlant.GetComponent<PlantView>().ShowNeeds(SelectedPlant);
            }
            RefreshPositionWishes();
        }

        internal void TapPlant(PlantRuntime plant)
        {
            if (SelectedPlant == plant)
            {
                ClearSelection();
                GameAudio.Instance?.Play(AudioEvents.S_deselect);
            }
            else if (SelectedPlant && plant.CurrentSlot)
            {
                TapPot(plant.CurrentSlot);
            }
            else
            {
                ClearSelection();
                if (Game.PickUp(plant.Index))
                {
                    SelectedPlant = plant;
                    var view = plant.GetComponent<PlantView>();
                    view.SetSelected(true);
                    view.ShowNeeds(plant);
                    RefreshPositionWishes();
                }
                else
                {
                    GameAudio.Instance?.Play(AudioEvents.U_locked);
                }
            }
        }

        internal void TapPot(SlotRuntime slot)
        {
            if (!activePress && SelectedPlant && State.Status == GameState.Playing)
            {
                var index = SelectedPlant.Index;
                ClearSelection();
                Game.TryPlace(index, slot.Index);
            }
            else if (!activePress && !SelectedPlant)
            {
                GameAudio.Instance?.Tick(AudioEvents.S_hover);
            }
        }

        internal bool IsWishStrip(Vector2 point) => UsesCampaignUI &&
            point.y >= trayBounds.max.y && point.y < boardArea.yMin;

        internal void TapBackground(Vector2 point)
        {
            if (activePress || IsWishStrip(point))
            {
                return;
            }
            if (!SelectedPlant)
            {
                GameAudio.Instance?.Tick(AudioEvents.U_scroll);
                return;
            }

            var plant = SelectedPlant;
            ClearSelection();
            if (plant.CurrentSlot && IsTrayDrop(point))
            {
                Game.ReturnToTray(plant.Index);
            }
            else
            {
                GameAudio.Instance?.Play(AudioEvents.S_deselect);
            }
        }

        internal void ClearSelection()
        {
            if (!SelectedPlant)
            {
                return;
            }

            var view = SelectedPlant.GetComponent<PlantView>();
            view.SetSelected(false);
            view.HideNeeds();
            SelectedPlant = null;
            RefreshPositionWishes();
        }

        internal void RefreshPositionWishes()
        {
            if (slots == null)
            {
                return;
            }

            var plant = Placement.ActivePlant ? Placement.ActivePlant : inspectedPlant ? inspectedPlant : SelectedPlant;
            var active = plant && State != null;
            var unrestricted = active && plant.Definition.needs.Count == 0;
            var occupancy = active && !unrestricted && State.Definition.chapterIndex >= 3
                ? State.OccupancySnapshot() : null;
            if (plants != null)
            {
                foreach (var other in plants)
                {
                    if (!other || !other.Definition) continue;
                    bool near = false, avoid = false;
                    if (active && other != plant)
                    {
                        foreach (var need in plant.Definition.needs)
                        {
                            if (need.color != other.Definition.color) continue;
                            near |= need.type == PlantNeedType.Near;
                            avoid |= need.type == PlantNeedType.Avoid;
                        }
                    }
                    other.GetComponent<PlantView>().ShowRelation(near, avoid);
                }
            }
            foreach (var slot in slots)
            {
                // Pointer cancellation can run after pots are disabled or destroyed during scene unload.
                if (!slot || !slot.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var matches = active && NeedEvaluator.FitsPot(State.Definition, plant.Index, slot.Index, occupancy);
                slot.GetComponent<SlotView>().SetWishGlow(matches, unrestricted);
            }
        }

        internal void CancelPointer()
        {
            if (activePress)
            {
                activePress.CancelDrag();
            }

            Placement.CancelActiveDrag();
            HideInspection(inspectedPlant);
            ClearSelection();
        }

        /// <summary>Attempts a drop at a screen coordinate.</summary>
        public bool TryDrop(int plant, Vector2 screenPoint, Camera eventCamera)
        {
            var camera = eventCamera ? eventCamera : worldCamera;
            if (!camera)
            {
                return false;
            }

            var ray = camera.ScreenPointToRay(screenPoint);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            return plane.Raycast(ray, out var distance) && TryDropWorld(plant, ray.GetPoint(distance));
        }

        internal bool IsTrayDrop(Vector2 point)
        {
            return waitingPositions != null && waitingPositions.Length > 0 &&
                (UsesCampaignUI ? trayBounds.Contains(new Vector3(point.x, point.y, trayBounds.center.z)) :
                    Mathf.Abs(point.y - TrayY) <= 1.48f && Mathf.Abs(point.x) <= 4.55f);
        }

        /// <summary>Resolves a drop at a world coordinate.</summary>
        public bool TryDropWorld(int plant, Vector2 point)
        {
            return !Game.IsIntroPlaying && State != null && plants != null && plant >= 0 && plant < plants.Length &&
                Placement.TryResolve(plants[plant], point);
        }

        /// <summary>Resets the board using the current session's move counter.</summary>
        public void Restart()
        {
            if (State == null)
            {
                return;
            }

            CancelPointer();
            Game.Restart();
        }

        /// <summary>Synchronizes the pieces with the current level state.</summary>
        public void RestoreViews()
        {
            if (State == null || plants == null || slots == null)
            {
                return;
            }

            foreach (var slot in slots)
            {
                slot.Occupant = null;
            }

            waitingCount = 0;
            for (var i = 0; i < plants.Length; i++)
            {
                if (State.PositionOf(i) < 0)
                {
                    waitingCount++;
                }
            }
            if (campaignUI)
            {
                campaignUI.UpdateTrayGuide(MaxTrayOffset > 0f && trayOffset > .01f, trayOffset < MaxTrayOffset - .01f);
            }
            trayOffset = Mathf.Min(trayOffset, MaxTrayOffset);
            var trayCenter = (Mathf.Min(waitingCount, TrayVisibleCount) - 1) * .5f;
            var waitingIndex = 0;

            for (var i = 0; i < plants.Length; i++)
            {
                var position = State.PositionOf(i);
                var slot = position < 0 ? null : slots[position];
                var plant = plants[i];
                var previousSlot = plant.CurrentSlot;
                plant.CurrentSlot = slot;
                if (slot)
                {
                    slot.Occupant = plant;
                }

                var positionInTray = waitingPositions[i];
                if (UsesCampaignUI && !slot)
                {
                    positionInTray = new Vector3((waitingIndex - trayCenter) * TrayPitch - trayOffset, TrayPlantY, 0f);
                    waitingIndex++;
                }

                if (plant.IsDragging)
                {
                    continue;
                }

                var view = plant.GetComponent<PlantView>();
                if (UsesCampaignUI)
                {
                    view.SetRowOrder(slot ? PotRowOrder(level.slots[position].gridPosition.y) + 1 : 20);
                }
                view.SetPresentation(slot != null, slot ? PlantedFlowerHeight : TrayFlowerHeight);
                if (plant != flyingPlant)
                {
                    var drawnAt = view.ArtPosition;
                    plant.SetPosition(slot ? SeatedPosition(slot) : positionInTray);
                    if (UsesCampaignUI)
                    {
                        // GDD 9: the artwork glides to its new place (and bounces into a pot).
                        if (snapViews)
                        {
                            view.Snap();
                        }
                        else
                        {
                            view.MoveFrom(drawnAt, slot != null, previousSlot != slot);
                        }
                        view.SetTrayVisible(slot != null || Mathf.Abs(positionInTray.x) <= TrayPitch * (TrayVisibleCount - 1) * .5f + .01f);
                    }
                }

                var state = !slot ? PlantVisualState.Normal :
                    State.ConditionOf(i) ? PlantVisualState.Correct : PlantVisualState.Incorrect;
                view.SetState(state);
            }

            foreach (var slot in slots)
            {
                slot.ClearHighlight();
            }
        }
    }
}

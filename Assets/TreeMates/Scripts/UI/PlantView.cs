using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace TreeMates
{
    public enum PlantVisualState { Normal, Dragging, Correct, Incorrect }

    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlantView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private TMP_Text label;

        private Transform body;
        private SortingGroup sorting;
        private int rowOrder;
        private SpriteRenderer head;
        private SpriteRenderer glow;
        private Transform[] faces;
        private SpriteRenderer[] leaves;
        private SpriteRenderer approvedWaitingFace;
        private Sprite waitingFace;
        private Sprite blinkFace;
        private SpriteRenderer[] joyParticles;
        private GameObject colorBadge;
        private GameObject colorBadgeOutline;
        private bool showColorShapes;
        private bool shapeRequired;
        private Sprite plantWithShape;
        private Sprite plantWithoutShape;
        private readonly SpriteRenderer[] waitingEyes = new SpriteRenderer[2];
        private PlantNeedBubble bubble;
        private Color normalColor;
        private Vector3 normalScale;
        private bool selected;
        private SpriteRenderer heart, forbidden;

        internal void ShowRelation(bool near, bool avoid)
        {
            if (near && !heart)
                heart = PlantNeedBubble.RelationBadge(body, false, new Vector2(-.36f,.30f), .36f, 24);
            if (avoid && !forbidden)
                forbidden = PlantNeedBubble.RelationBadge(body, true, new Vector2(-.36f,.30f), .36f, 24);
            if (heart) heart.enabled = near;
            if (forbidden) forbidden.enabled = avoid;
        }
        private float selectionLift;
        private float selectionScale = 1f;
        private float happyTime = -10f;
        // GDD 9 movement: the artwork glides from where it was drawn, then bounces into a pot.
        private bool settled;
        private Vector3 glideFrom;
        private Vector3 glideOffset;
        private float glideStart = -10f;
        private float glideArc;
        private bool landAfterGlide;
        private float landTime = -10f;
        private float droop;

        /// <summary>Height of the plant artwork in its own units (the head sprite is drawn this tall).</summary>
        internal const float ArtHeight = 1.15f;
        private static readonly Vector2 PlantTouch = new Vector2(.85f, 1f);

        public PlantVisualState State { get; private set; }
        public PlantMood Mood { get; private set; }
        public Color HeadColor => head.color;
        public bool HintHighlighted { get; private set; }

        /// <summary>Builds the plant artwork and interaction feedback.</summary>
        public void Configure(PlantDefinition plant)
        {
            if (!spriteRenderer)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            spriteRenderer.enabled = false;
            if (label)
            {
                label.enabled = false;
            }

            var box = GetComponent<BoxCollider2D>();
            if (box)
            {
                box.size = PlantTouch;
                box.offset = Vector2.zero;
            }

            normalScale = transform.localScale;
            normalColor = PrototypeArt.PlantTint(plant.color);
            body = new GameObject("PlantArt").transform;
            body.SetParent(transform, false);
            glow = PrototypeArt.Part(body, "SelectionOutline", "Flower", PrototypeArt.Hex("FFF2AC"),
                new Vector2(0, .17f), new Vector2(.99f, .91f), 5);
            var progress = PlayerProgress.Shared;
            var appearance = progress.appearances[(int)plant.color];
            var model = Mathf.Clamp(appearance.model, 1, progress.UnlockedAppearanceTier);
            var effect = Mathf.Clamp(appearance.effect, 1, progress.UnlockedAppearanceTier);
            plantWithShape = ArtLibrary.Plant(plant.color, model);
            plantWithoutShape = ArtLibrary.Plant(plant.color, model, false);
            var runtime = GetComponent<PlantRuntime>();
            var board = runtime && runtime.Board ? runtime.Board.State?.Definition : null;
            shapeRequired = board && System.Array.Exists(board.plants,
                p => p.needs.Exists(n => n.byShape && n.color == plant.color));
            showColorShapes = shapeRequired || progress.settings.colorShapes;
            var approvedPlant = showColorShapes ? plantWithShape : plantWithoutShape;
            var faceNames = new[] { "waiting", "happy", "sad", "cry" };
            var approvedFaces = System.Array.ConvertAll(faceNames, name => ArtLibrary.Find("Faces/" + name));
            if (approvedPlant && System.Array.TrueForAll(approvedFaces, face => face))
            {
                normalColor = new Color(.94f, .94f, .94f);
                head = PrototypeArt.Part(body, "Head", approvedPlant, normalColor, Vector2.zero,
                    new Vector2(ArtHeight * approvedPlant.bounds.size.x / approvedPlant.bounds.size.y, ArtHeight), 7);
                faces = new Transform[approvedFaces.Length];
                for (var i = 0; i < faces.Length; i++)
                {
                    var face = approvedFaces[i];
                    faces[i] = PrototypeArt.Part(body, ((PlantMood)i) + "Face", face, Color.white, Vector2.up * .027f,
                        new Vector2(.55f, .55f * face.bounds.size.y / face.bounds.size.x), 8).transform;
                }
                waitingFace = approvedFaces[(int)PlantMood.Waiting];
                approvedWaitingFace = faces[(int)PlantMood.Waiting].GetComponent<SpriteRenderer>();
                blinkFace = ArtLibrary.Find("Faces/blink");
            }
            else
            {
                BuildFallbackPlant(plant);
            }

            RefreshColorShape();
            joyParticles = new SpriteRenderer[5];
            for (var i = 0; i < joyParticles.Length; i++)
            {
                var art = ArtLibrary.Load(ArtLibrary.EffectPath(effect, i), () => PrototypeArt.Shape("Heart"));
                var size = effect == 3 && i == 0 ? .36f : .19f;
                joyParticles[i] = PrototypeArt.Part(transform, "HappyEffect", art, Color.white,
                    Vector2.zero, Vector2.one * size, 40);
                joyParticles[i].enabled = false;
            }

            bubble = gameObject.AddComponent<PlantNeedBubble>();
            ApplyMood(PlantMood.Waiting);
            SetState(PlantVisualState.Normal);
        }

        private void BuildFallbackPlant(PlantDefinition plant)
        {
            var green = PrototypeArt.Hex("70A665");
            PrototypeArt.Part(body, "Stem", "Rounded", green, new Vector2(0, -.29f), new Vector2(.09f, .42f), 6);
            leaves = new SpriteRenderer[2];
            for (var i = 0; i < leaves.Length; i++)
            {
                leaves[i] = PrototypeArt.Part(body, "Leaf", "Circle", green, new Vector2(i == 0 ? -.14f : .14f, -.31f),
                    new Vector2(.31f, .13f), 6);
            }

            var headCenter = new Vector2(0, .16f);
            PrototypeArt.Part(body, "HeadOutline", "Flower", UiSkin.Ink, headCenter, new Vector2(.90f, .72f), 6);
            head = PrototypeArt.Part(body, "Head", "Flower", normalColor, headCenter, new Vector2(.84f, .66f), 7);
            var badge = PrototypeArt.Badge(plant.color);
            var badgeCenter = new Vector2(0, .48f);
            colorBadgeOutline = PrototypeArt.Part(body, "ColorBadgeOutline", badge, UiSkin.Ink, badgeCenter,
                Vector2.one * .22f, 8).gameObject;
            colorBadge = PrototypeArt.Part(body, "ColorBadge", badge, Color.Lerp(normalColor, Color.white, .37f),
                badgeCenter, Vector2.one * .16f, 9).gameObject;
            for (var side = -1; side <= 1; side += 2)
            {
                PrototypeArt.Part(body, "Cheek", "Circle", PrototypeArt.Hex("EE8F9B"),
                    new Vector2(side * .23f, .095f), new Vector2(.11f, .06f), 8);
            }

            faces = new Transform[4];
            foreach (PlantMood mood in System.Enum.GetValues(typeof(PlantMood)))
            {
                faces[(int)mood] = CreateFace(mood);
            }

        }

        internal void SetTrayVisible(bool visible)
        {
            body.gameObject.SetActive(visible);
            var box = GetComponent<BoxCollider2D>();
            if (box)
            {
                box.enabled = visible;
            }
        }

        private Transform CreateFace(PlantMood mood)
        {
            var face = new GameObject(mood + "Face").transform;
            face.SetParent(body, false);
            var ink = PrototypeArt.Hex("50352C");
            for (var side = -1; side <= 1; side += 2)
            {
                var x = side * .15f;
                if (mood == PlantMood.Happy || mood == PlantMood.Cry)
                {
                    var middle = mood == PlantMood.Happy ? .23f : .14f;
                    PrototypeArt.Stroke(face, ink, new Vector2(x - .045f, .18f), new Vector2(x, middle), .025f, 8);
                    PrototypeArt.Stroke(face, ink, new Vector2(x, middle), new Vector2(x + .045f, .18f), .025f, 8);
                }
                else
                {
                    var eye = PrototypeArt.Part(face, "Eye", "Circle", ink, new Vector2(x, .17f), new Vector2(.075f, .105f), 8);
                    if (mood == PlantMood.Waiting)
                    {
                        waitingEyes[(side + 1) / 2] = eye;
                    }
                }

                if (mood == PlantMood.Sad)
                {
                    PrototypeArt.Stroke(face, ink, new Vector2(x - side * .04f, .27f),
                        new Vector2(x + side * .05f, .23f), .025f, 8);
                }

                if (mood == PlantMood.Cry)
                {
                    PrototypeArt.Part(face, "Tear", "Drop", PrototypeArt.Hex("9CC8F0"),
                        new Vector2(x, .055f), new Vector2(.07f, .13f), 8);
                }
            }

            var corner = mood == PlantMood.Happy ? .105f : .055f;
            var center = mood == PlantMood.Happy ? .043f : .088f;
            PrototypeArt.Stroke(face, ink, new Vector2(-.07f, corner), new Vector2(0, center), .025f, 8);
            PrototypeArt.Stroke(face, ink, new Vector2(0, center), new Vector2(.07f, corner), .025f, 8);
            return face;
        }

        /// <summary>Applies the mood reported by the gameplay model.</summary>
        public void SetMood(PlantMood mood)
        {
            if (Mood == mood)
            {
                return;
            }

            if (mood != PlantMood.Happy)
            {
                happyTime = -10f;
            }

            ApplyMood(mood);
        }

        internal void PlayCheer()
        {
            if (GameTuning.Current.reduceUiMotion)
            {
                return;
            }
            happyTime = Time.time;
            GameFx.Sparkles(transform.position, ArtHeight * .55f * Mathf.Abs(transform.lossyScale.y));
        }

        /// <summary>World position where the artwork is drawn right now (ignoring lift and hops).</summary>
        internal Vector3 ArtPosition => transform.position + glideOffset;

        /// <summary>
        /// GDD 9: the plant has just been given a new resting place. Its touch area is already there; the
        /// artwork glides over from where it was drawn and bounces when it lands in a pot.
        /// </summary>
        internal void MoveFrom(Vector3 drawnAt, bool inPot, bool changedPlace)
        {
            if (!settled)
            {
                // The first placement after the level is built appears in place.
                settled = true;
                return;
            }

            var tuning = GameTuning.Current;
            if (tuning.reduceUiMotion)
            {
                Snap();
                return;
            }
            var distance = Vector3.Distance(drawnAt, transform.position);
            var released = State == PlantVisualState.Dragging;
            if (distance > .01f && (changedPlace || released || distance >= tuning.plantGlideMinDistance))
            {
                glideFrom = drawnAt;
                glideOffset = drawnAt - transform.position;
                glideStart = Time.time;
                glideArc = Mathf.Min(tuning.plantGlideArc, distance * .25f);
                landAfterGlide = inPot;
            }
            else if (inPot && changedPlace)
            {
                PlayLanding();
            }
        }

        /// <summary>Puts the artwork on its place at once (the screen size changed).</summary>
        internal void Snap()
        {
            settled = true;
            glideStart = -10f;
            glideOffset = Vector3.zero;
            landAfterGlide = false;
        }

        /// <summary>GDD 9 "Nảy khi vào chậu": squash and stretch on the spot, with a little soil kicked up.</summary>
        internal void PlayLanding()
        {
            if (GameTuning.Current.reduceUiMotion)
            {
                return;
            }
            landTime = Time.time;
            var height = ArtHeight * Mathf.Abs(transform.lossyScale.y);
            GameFx.Dust(transform.position + Vector3.down * (height * .5f), height * .75f);
        }

        private void ApplyMood(PlantMood mood)
        {
            Mood = mood;
            PreviewFace(mood);
        }

        // Show the predicted expression only. Keep the committed mood and its effects intact.
        internal void PreviewFace(PlantMood mood)
        {
            switch (mood)
            {
                case PlantMood.Happy:
                    head.color = Color.Lerp(normalColor, Color.white, .15f);
                    break;
                case PlantMood.Sad:
                    head.color = Color.Lerp(normalColor, PrototypeArt.Hex("574936"), .25f);
                    break;
                case PlantMood.Cry:
                    head.color = Color.Lerp(normalColor, PrototypeArt.Hex("543623"), .45f);
                    break;
                default:
                    head.color = normalColor;
                    break;
            }

            for (var i = 0; i < faces.Length; i++)
            {
                faces[i].gameObject.SetActive(i == (int)mood);
            }
        }

        /// <summary>Changes the scale used by the board and tray.</summary>
        public void SetBaseScale(Vector3 scale)
        {
            normalScale = scale;
            SetState(State);
        }

        /// <summary>Sizes the plant in world units.</summary>
        public void SetPresentation(bool placed, float height)
        {
            SetBaseScale(Vector3.one * height);
            var box = GetComponent<BoxCollider2D>();
            if (box && height > 0f)
            {
                // GDD 11: tray plants are drawn small, but their touch area stays at least trayTouchSize.
                box.size = placed ? PlantTouch : Vector2.Max(PlantTouch, GameTuning.Current.trayTouchSize / height);
            }
        }

        /// <summary>Applies interaction feedback without changing the plant's mood.</summary>
        public void SetState(PlantVisualState state)
        {
            State = state;
            if (state == PlantVisualState.Dragging)
            {
                // The artwork follows the finger exactly while dragged.
                glideStart = -10f;
                glideOffset = Vector3.zero;
                landAfterGlide = false;
            }
            transform.localScale = normalScale * (state == PlantVisualState.Dragging ? 1.12f : 1f);
            UpdateOutline();
        }

        /// <summary>Highlights the plant that is moving as a hint.</summary>
        public void SetHintHighlighted(bool highlighted)
        {
            HintHighlighted = highlighted;
            UpdateOutline();
        }

        internal void SetSelected(bool value)
        {
            selected = value;
            UpdateOutline();
        }

        internal void ShowNeeds(PlantRuntime plant)
        {
            bubble.Show(plant);
            UpdateOutline();
        }

        internal void HideNeeds()
        {
            bubble.Hide();
            UpdateOutline();
        }

        internal void SetRowOrder(int order)
        {
            if (!sorting)
            {
                sorting = gameObject.AddComponent<SortingGroup>();
            }
            rowOrder = order;
            UpdateOutline();
        }

        private void UpdateOutline()
        {
            if (sorting)
            {
                sorting.sortingOrder = bubble && bubble.IsVisible
                    ? 110
                    : selected || HintHighlighted || State == PlantVisualState.Dragging ? 100 : rowOrder;
            }

            if (glow)
            {
                glow.enabled = selected || HintHighlighted || State == PlantVisualState.Dragging;
            }
        }

        private void RefreshColorShape()
        {
            if (colorBadge)
            {
                colorBadge.SetActive(showColorShapes);
                colorBadgeOutline.SetActive(showColorShapes);
            }
            else
            {
                head.sprite = showColorShapes ? plantWithShape : plantWithoutShape;
            }
        }

        private void LateUpdate()
        {
            if (!body)
            {
                return;
            }

            var shapes = shapeRequired || PlayerProgress.Shared.settings.colorShapes;
            if (shapes != showColorShapes)
            {
                showColorShapes = shapes;
                RefreshColorShape();
            }

            var tuning = GameTuning.Current;
            var time = Time.time;
            if (tuning.reduceUiMotion)
            {
                Snap();
                selectionLift = 0f;
                selectionScale = 1f;
                body.localPosition = Vector3.zero;
                body.localScale = Vector3.one;
                body.localRotation = Quaternion.Euler(0, 0, Mood == PlantMood.Cry ? 13f : Mood == PlantMood.Sad ? 6f : 0f);
                return;
            }
            var celebration = Mathf.Clamp01((time - happyTime) / .6f);
            var selectedStep = Time.deltaTime / Mathf.Max(.01f, tuning.plantSelectSeconds);
            selectionLift = Mathf.MoveTowards(selectionLift, selected ? .15f : 0f, .15f * selectedStep);
            selectionScale = Mathf.MoveTowards(selectionScale, selected ? 1.1f : 1f, .1f * selectedStep);

            var glide = Mathf.Clamp01((time - glideStart) / Mathf.Max(.01f, tuning.plantGlideSeconds));
            if (glide < 1f)
            {
                var eased = 1f - Mathf.Pow(1f - glide, 3f);
                glideOffset = (glideFrom - transform.position) * (1f - eased) +
                    Vector3.up * (glideArc * Mathf.Sin(glide * Mathf.PI));
            }
            else
            {
                glideOffset = Vector3.zero;
                if (landAfterGlide)
                {
                    landAfterGlide = false;
                    PlayLanding();
                }
            }

            // Squash 1.15/0.85 -> stretch -> rest, keeping the feet on the soil.
            var land = (time - landTime) / Mathf.Max(.01f, tuning.plantLandSeconds);
            var squash = land >= 0f && land < 1f ? (1f - land) * (1f - land) * Mathf.Cos(land * Mathf.PI * 2.5f) : 0f;
            var stretch = Vector2.one + (tuning.plantLandSquash - Vector2.one) * squash;
            var rootScale = Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.x));
            body.localPosition = Vector3.up * (selectionLift + .14f * Mathf.Sin(celebration * Mathf.PI) -
                ArtHeight * .5f * selectionScale * (1f - stretch.y)) + glideOffset / rootScale;
            body.localScale = new Vector3(selectionScale * stretch.x, selectionScale * stretch.y, 1f);
            var targetDroop = Mood == PlantMood.Cry ? 13f : Mood == PlantMood.Sad ? 6f : 0f;
            droop = Mathf.MoveTowards(droop, targetDroop, Time.deltaTime * 13f / Mathf.Max(.01f, tuning.plantDroopSeconds));
            body.localRotation = Quaternion.Euler(0, 0, droop + 3f * Mathf.Sin(time * Mathf.PI * 2f / 2.4f + transform.position.x));
            var blinking = Mathf.Repeat(time + Mathf.Abs(transform.position.x), 4.7f) < .12f;
            if (approvedWaitingFace && blinkFace)
            {
                var face = blinking ? blinkFace : waitingFace;
                approvedWaitingFace.sprite = face;
                approvedWaitingFace.transform.localScale = Vector3.one * (.55f / face.bounds.size.x);
            }
            else if (leaves != null)
            {
                for (var i = 0; i < leaves.Length; i++)
                {
                    waitingEyes[i].size = new Vector2(.075f, blinking ? .018f : .105f);
                    leaves[i].transform.localRotation = Quaternion.Euler(0, 0, (i == 0 ? 1f : -1f) * (20f + droop * 2f));
                }
            }

            for (var i = 0; i < joyParticles.Length; i++)
            {
                joyParticles[i].enabled = celebration < 1f;
                joyParticles[i].transform.localPosition = new Vector3((i - 2) * .24f * celebration, .4f + celebration * (.55f + i * .07f));
                var color = joyParticles[i].color;
                color.a = 1f - celebration;
                joyParticles[i].color = color;
            }
        }
    }
}

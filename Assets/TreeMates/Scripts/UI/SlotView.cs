using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TreeMates
{
    public enum SlotVisualState { Normal, HighlightValid, HighlightInvalid, Occupied }

    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SlotView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private TMP_Text label;
        private SpriteRenderer outline;
        private SpriteRenderer soil;
        private SpriteRenderer wetSoil;
        private bool isLit;
        private SpriteRenderer potArt;
        private SpriteRenderer wishGlow;
        private bool fullGlow;
        private SpriteRenderer placementFeedback;
        private Color placementTint;
        private float placementEnds;
        private Sprite wetArt;
        private Vector3 wetSoilScale;
        private Vector2 wetSoilSize;
        private SpriteRenderer darkOverlay;
        private readonly List<Transform> umbrellas = new List<Transform>();
        private int visibleUmbrellas;

        public SlotVisualState State { get; private set; }
        public bool HasDarkOverlay { get; private set; }
        /// <summary>Whether the pot currently matches the focused plant's position wishes.</summary>
        public bool IsWishGlowing => wishGlow && wishGlow.enabled;

        internal bool HasWetSoil => wetSoil != null;

        /// <summary>Builds a pot and its interaction bounds.</summary>
        public void Configure(SlotDefinition slot)
        {
            if (!spriteRenderer)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            spriteRenderer.enabled = false;
            if (label)
            {
                label.text = Strings.Get("locked");
                label.enabled = slot.isLocked;
            }

            var box = GetComponent<BoxCollider2D>();
            if (box)
            {
                box.offset = Vector2.zero;
                box.size = new Vector2(1.22f, 1.06f);
            }

            var edge = PrototypeArt.Hex("8A5236");
            outline = PrototypeArt.Part(transform, "PotOutline", "Rounded", edge, new Vector2(0, -.12f),
                new Vector2(.94f, .72f), 0);
            var pot = ArtLibrary.Find("Pots/empty");
            var dryArt = ArtLibrary.Find("Pots/soil_dry");
            wetArt = ArtLibrary.Find("Pots/soil_wet");
            if (pot && dryArt && wetArt)
            {
                potArt = PrototypeArt.Part(transform, "PotBody", pot, Color.white, Vector2.down * .065f,
                    new Vector2(1.08f, .99f), 1);
                outline.sprite = pot;
                outline.drawMode = SpriteDrawMode.Simple;
                outline.transform.localPosition = potArt.transform.localPosition;
                outline.transform.localScale = potArt.transform.localScale * 1.12f;
                soil = PrototypeArt.Part(transform, "Soil", dryArt, Color.white, Vector2.up * .185f,
                    new Vector2(.76f, .285f), 3);
            }
            else
            {
                PrototypeArt.Part(transform, "PotBody", "Rounded", PrototypeArt.Hex("B7744F"), new Vector2(0, -.12f),
                    new Vector2(.84f, .63f), 1);
                PrototypeArt.Part(transform, "PotRim", "Circle", PrototypeArt.Hex("C98B66"), Vector2.up * .23f,
                    new Vector2(1.07f, .43f), 2);
                soil = PrototypeArt.Part(transform, "Soil", "Circle", PrototypeArt.Hex("D2B48C"), Vector2.up * .25f,
                    new Vector2(.88f, .26f), 3);
            }

            SetState(SlotVisualState.Normal);
        }

        internal void SetWishGlow(bool visible, bool unrestricted)
        {
            fullGlow = visible && unrestricted;
            if (visible && !wishGlow)
            {
                var sprite = ArtLibrary.Load("Pots/empty");
                wishGlow = PrototypeArt.Part(transform, "PositionWishGlow", sprite, PotWishArt.GlowColor,
                    Vector2.down * .065f, new Vector2(1.08f, .99f) * PotWishArt.GlowScale, -1);
                wishGlow.sharedMaterial = PotWishArt.GlowMaterial;
            }

            if (wishGlow)
            {
                wishGlow.enabled = visible;
                if (potArt)
                {
                    // Leave the cream rim visible outside the drag-target outline.
                    outline.transform.localScale = potArt.transform.localScale * (visible ? 1.07f : 1.12f);
                }
                UpdateWishGlow();
            }
        }

        internal void ShowPlacementFeedback(Color tint)
        {
            var surface = potArt ? potArt : outline;
            if (!surface)
            {
                return;
            }
            if (!placementFeedback)
            {
                placementFeedback = new GameObject("PlacementTint", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                placementFeedback.transform.SetParent(transform, false);
            }
            // Fit the existing pot art and render under the soil so wet/dry remains readable.
            placementFeedback.sprite = surface.sprite;
            placementFeedback.drawMode = surface.drawMode;
            placementFeedback.size = surface.size;
            placementFeedback.transform.localPosition = surface.transform.localPosition;
            placementFeedback.transform.localScale = surface.transform.localScale;
            placementFeedback.sortingOrder = surface.sortingOrder + 1;
            tint.a *= .65f;
            placementTint = tint;
            placementFeedback.color = tint;
            placementFeedback.enabled = true;
            placementEnds = Time.unscaledTime + GameTuning.Current.placementFeedbackSeconds;
        }

        private void LateUpdate()
        {
            UpdateWishGlow();
            if (placementFeedback && placementFeedback.enabled)
            {
                var remaining = placementEnds - Time.unscaledTime;
                placementFeedback.enabled = remaining > 0f;
                if (placementFeedback.enabled && !GameTuning.Current.reduceUiMotion)
                {
                    var tint = placementTint;
                    tint.a *= Mathf.SmoothStep(0f, 1f,
                        remaining / Mathf.Max(.01f, GameTuning.Current.placementFeedbackSeconds));
                    placementFeedback.color = tint;
                }
            }
        }

        private void OnDisable()
        {
            if (placementFeedback)
            {
                placementFeedback.enabled = false;
            }
        }

        private void UpdateWishGlow()
        {
            if (IsWishGlowing)
            {
                var tint = PotWishArt.GlowColor;
                var tuning = GameTuning.Current;
                tint.a = fullGlow ? 1f : tuning.reduceUiMotion ? .8f :
                    .8f + .2f * Mathf.Cos(Time.unscaledTime * (2f * Mathf.PI / Mathf.Max(.01f, tuning.wishBreathSeconds)));
                wishGlow.color = tint;
            }
        }

        internal void BuildEnvironment(LevelRuntime level, int slot)
        {
            var conditions = new BoardConditions(level.Definition, slot);
            soil.color = potArt && level.Definition.IsNight ? PrototypeArt.Hex("AAA0B1") :
                potArt ? Color.white : PrototypeArt.Hex("B89A78");
            isLit = conditions.IsLit;
            if (conditions.IsWet)
            {
                wetSoil = potArt
                    ? PrototypeArt.Part(soil.transform, "WetSoilSpread", wetArt, Color.white, Vector2.zero,
                        soil.sprite.bounds.size, 4)
                    : PrototypeArt.Part(soil.transform, "WetSoilSpread", "Circle",
                        PrototypeArt.Hex("6B4A2E"), Vector2.zero, soil.size, 4);
                wetSoilScale = wetSoil.transform.localScale;
                wetSoilSize = wetSoil.size;
                wetSoil.enabled = false;
            }

            if (level.Definition.environment == EnvironmentType.Night && !conditions.IsLit)
            {
                var shadow = new Color(.08f, .11f, .24f, .47f);
                darkOverlay = potArt
                    ? PrototypeArt.Part(transform, "NightOverlay", potArt.sprite, shadow, potArt.transform.localPosition,
                        new Vector2(1.08f, .99f), 4)
                    : PrototypeArt.Part(transform, "NightOverlay", "Rounded", shadow,
                        Vector2.down * .01f, new Vector2(1.02f, .96f), 4);
                darkOverlay.enabled = false;
            }

            if (level.Definition.environment == EnvironmentType.Rain && !conditions.IsWet)
            {
                var cell = level.Definition.slots[slot].gridPosition;
                foreach (var cover in level.Definition.rainCovered)
                {
                    if (cover.gridPosition != cell)
                    {
                        continue;
                    }

                    // GDD 3: a big umbrella over the whole pot, shown only while it rains.
                    var umbrella = new GameObject("RainUmbrella").transform;
                    umbrella.SetParent(transform, false);
                    var tuning = GameTuning.Current;
                    umbrella.localPosition = tuning.umbrellaOffset + tuning.umbrellaStackStep * umbrellas.Count;
                    umbrella.localScale = Vector3.one * tuning.umbrellaScale;
                    // Above pots and plants, under the rain tint, clouds and drops.
                    NpcView.DrawUmbrella(umbrella, tuning.umbrellaSortingOrder);
                    umbrella.gameObject.SetActive(false);
                    umbrellas.Add(umbrella);
                }
            }
        }

        internal void ShowUmbrella()
        {
            if (visibleUmbrellas < umbrellas.Count)
            {
                umbrellas[visibleUmbrellas].gameObject.SetActive(true);
                visibleUmbrellas++;
            }
        }

        public bool HasVisibleUmbrella => umbrellas.Exists(umbrella => umbrella.gameObject.activeSelf);

        /// <summary>Fades the rain umbrellas out once the rain stops; dry soil alone marks the pot afterwards.</summary>
        internal void FadeUmbrellas(float progress)
        {
            foreach (var umbrella in umbrellas)
            {
                if (!umbrella.gameObject.activeSelf)
                {
                    continue;
                }

                foreach (var part in umbrella.GetComponentsInChildren<SpriteRenderer>())
                {
                    var color = part.color;
                    color.a = 1f - progress;
                    part.color = color;
                }

                if (progress >= 1f)
                {
                    umbrella.gameObject.SetActive(false);
                }
            }
        }

        internal void SpreadWetSoil(float progress)
        {
            if (wetSoil)
            {
                wetSoil.enabled = progress > 0f;
                if (wetSoil.drawMode == SpriteDrawMode.Sliced)
                {
                    wetSoil.size = wetSoilSize * progress;
                }
                else
                {
                    wetSoil.transform.localScale = wetSoilScale * progress;
                }
            }
        }

        internal void BrightenSoil(float progress)
        {
            if (isLit)
            {
                soil.color = potArt
                    ? Color.Lerp(PrototypeArt.Hex("AAA0B1"), PrototypeArt.Hex("FFF1C4"), progress)
                    : Color.Lerp(PrototypeArt.Hex("B89A78"), PrototypeArt.Hex("EAD1A3"), progress);
            }
        }

        internal void RevealEnvironment()
        {
            if (potArt)
            {
                SpreadWetSoil(wetSoil ? 1f : 0f);
                if (!isLit)
                {
                    soil.color = Color.white;
                }
            }
            else
            {
                soil.color = PrototypeArt.Hex(wetSoil ? "6B4A2E" : "D2B48C");
                SpreadWetSoil(0f);
            }
            // The rain is over once the board is revealed, so no umbrella stays (GDD 3).
            FadeUmbrellas(1f);

            HasDarkOverlay = darkOverlay != null;
            if (darkOverlay)
            {
                darkOverlay.enabled = true;
            }

            BrightenSoil(1f);
        }

        /// <summary>Updates the outline for placement feedback.</summary>
        public void SetState(SlotVisualState state)
        {
            State = state;
            if (outline)
            {
                outline.enabled = !potArt || state == SlotVisualState.HighlightValid ||
                    state == SlotVisualState.HighlightInvalid;
                outline.color = PrototypeArt.Hex(state == SlotVisualState.HighlightValid ? "77D78A" :
                    state == SlotVisualState.HighlightInvalid ? "DF6864" : "8A5236");
            }
        }

        /// <summary>Routes a pot tap through the same placement path as a drop.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                var slot = GetComponent<SlotRuntime>();
                slot.Board.TapPot(slot);
            }
        }
    }
}

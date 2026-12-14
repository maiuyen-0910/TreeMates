using System.Collections.Generic;
using UnityEngine;


namespace TreeMates
{
    public sealed class PlantNeedBubble : MonoBehaviour
    {
        private readonly List<SpriteRenderer[]> icons = new List<SpriteRenderer[]>();
        private Transform panel;
        private GameplayController board;
        private const int Order = 60;
        private const float IconPitch = 2.78f;
        private const float IconScale = 1.42f / .42f;
        internal static float PanelHeight => Mathf.Clamp(GameTuning.Current.wishStripHeight, 1.85f, 2.4f);
        public const float UnsatisfiedAlpha = .8f;
        private float width;
        private static readonly Color Ink = PrototypeArt.Hex("5A3E2B");

        public int IconCount => panel && panel.gameObject.activeSelf ? icons.Count : 0;
        public bool IsVisible => panel && panel.gameObject.activeSelf;
        internal Vector2 Size => new Vector2(width, PanelHeight);
        public Transform Panel => panel;

        internal void Show(PlantRuntime plant)
        {
            board = plant.Board;
            var visibleNeeds = plant.Definition.needs.FindAll(n => n.type != PlantNeedType.Position);
            if (panel && icons.Count != visibleNeeds.Count)
            {
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
                panel = null;
                icons.Clear();
            }

            if (visibleNeeds.Count == 0)
            {
                return;
            }

            if (!panel)
            {
                Build(visibleNeeds);
            }

            var level = plant.Board.State;
            RefreshWishes(plant, level.PositionOf(plant.Index), level.OccupancySnapshot());
            panel.gameObject.SetActive(true);
            Fit();
        }

        internal void Preview(PlantRuntime plant, int slot)
        {
            // Position-only plants still preview their mood without a strip.
            var level = plant.Board.State;
            var trial = level.OccupancySnapshot();
            var from = level.PositionOf(plant.Index);
            // A displaced plant swaps back to the source pot, or leaves the board.
            if (from >= 0) trial[from] = slot >= 0 ? trial[slot] : -1;
            if (slot >= 0) trial[slot] = plant.Index;
            var matched = RefreshWishes(plant, slot, trial);
            plant.GetComponent<PlantView>().PreviewFace(slot < 0 ? PlantMood.Waiting :
                PlantMoodEvaluator.Get(matched, plant.Definition.needs.Count, true));
        }

        private int RefreshWishes(PlantRuntime plant, int slot, int[] occupancy)
        {
            var matched = 0;
            int visible = 0;
            foreach (var need in plant.Definition.needs)
            {
                var satisfied = slot >= 0 && NeedEvaluator.EvaluateNeed(need, slot,
                    plant.Board.State.Definition, occupancy);
                if (satisfied) matched++;
                if (need.type == PlantNeedType.Position) continue;
                foreach (var renderer in icons[visible++])
                {
                    var tint = renderer.color;
                    tint.a = satisfied ? 1f : UnsatisfiedAlpha;
                    renderer.color = tint;
                }
            }
            return matched;
        }

        internal void Hide()
        {
            if (panel) panel.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (panel) Destroy(panel.gameObject);
        }

        private void LateUpdate()
        {
            if (IsVisible) Fit();
        }

        private void Fit()
        {
            if (!board || !board.WorldCamera) return;
            var camera = board.WorldCamera;
            var center = board.UsesCampaignUI ? board.BoardArea.center.x : camera.transform.position.x;
            var space = board.UsesCampaignUI ? board.BoardArea.width : 2f * camera.aspect * camera.orthographicSize - .3f;
            var scale = Mathf.Clamp(space / width, .01f, board.UsesCampaignUI ? board.WishStripScale : 1f);
            panel.localScale = Vector3.one * scale;
            panel.position = new Vector3(center, board.WishStripY, 0);
        }

        private void Build(IReadOnlyList<PlantNeed> needs)
        {
            panel = new GameObject("WishStrip").transform;
            // Independent world root: dragging, tray scrolling and plant animation never move this strip.
            width = Mathf.Max(4.1f, needs.Count * IconPitch + .6f);
            var paper = PrototypeArt.Hex("FFF6E5");
            PrototypeArt.Part(panel, "BubbleOutline", "Rounded", Ink, Vector2.zero, new Vector2(width, PanelHeight), Order);
            PrototypeArt.Part(panel, "BubbleBackground", "Rounded", paper, Vector2.zero,
                new Vector2(width - .11f, PanelHeight - .11f), Order + 1);
            for (var i = 0; i < needs.Count; i++)
            {
                var icon = new GameObject("Need_" + needs[i].type).transform;
                icon.SetParent(panel, false);
                icon.localPosition = new Vector3((i - (needs.Count - 1) * .5f) * IconPitch, 0f);
                icon.localScale = Vector3.one * IconScale;
                BuildIcon(icon, needs[i]);
                icons.Add(icon.GetComponentsInChildren<SpriteRenderer>());
            }
        }

        private static void BuildIcon(Transform icon, PlantNeed need)
        {
            const float size = .42f;
            if (need.type == PlantNeedType.Near || need.type == PlantNeedType.Avoid)
            {
                var avoid = need.type == PlantNeedType.Avoid;
                PrototypeArt.Part(icon, "NeedIcon", "Circle", PrototypeArt.PlantTint(need.color),
                    Vector2.zero, Vector2.one * .34f, Order + 3);
                RelationBadge(icon, avoid, new Vector2(-.13f,.13f), .155f, Order + 5);
                return;
            }

            if (need.type == PlantNeedType.Light)
            {
                var lit = need.light == LightState.Lit;
                PrototypeArt.Part(icon, "NeedIcon", lit ? "WishSun" : "WishMoon",
                    PrototypeArt.Hex(lit ? "F69B14" : "535497"), Vector2.zero, Vector2.one * size, Order + 3);
                return;
            }

            if (need.type == PlantNeedType.Soil)
            {
                PrototypeArt.Part(icon, "NeedIcon", ArtLibrary.Load(ArtLibrary.SoilPath(need.soil)),
                    Color.white, Vector2.zero, Vector2.one * size, Order + 3);
                return;
            }
            PrototypeArt.Part(icon, "NeedIcon", ArtLibrary.Load("Needs/alone"), Color.white,
                Vector2.zero, Vector2.one * size, Order + 2);
        }

        internal static SpriteRenderer RelationBadge(Transform parent, bool avoid, Vector2 at, float size, int order)
        {
            var sprite = avoid ? PrototypeArt.Shape("Forbidden") : ArtLibrary.Load("Needs/near");
            return PrototypeArt.Part(parent, "Relationship", sprite, avoid ? PrototypeArt.Hex("DB332D") : Color.white,
                at, Vector2.one * size, order);
        }

        internal static void DrawLamp(Transform parent, bool lit, int order)
        {
            PrototypeArt.Part(parent, "Bulb", "Circle", lit ? PrototypeArt.Hex("F6C255") : PrototypeArt.Hex("76788A"),
                Vector2.up * .04f, new Vector2(.3f, .31f), order);
            PrototypeArt.Part(parent, "BulbBase", "Rounded", Ink, Vector2.down * .125f, new Vector2(.14f, .10f), order + 1);
            if (lit)
            {
                PrototypeArt.Stroke(parent, PrototypeArt.Hex("F6C255"), new Vector2(0f, .21f), new Vector2(0f, .26f), .034f, order);
                PrototypeArt.Stroke(parent, PrototypeArt.Hex("F6C255"), new Vector2(-.17f, .14f), new Vector2(-.215f, .18f), .034f, order);
                PrototypeArt.Stroke(parent, PrototypeArt.Hex("F6C255"), new Vector2(.17f, .14f), new Vector2(.215f, .18f), .034f, order);
            }
        }

    }
}

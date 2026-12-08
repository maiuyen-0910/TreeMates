using System.Collections.Generic;
using UnityEngine;

namespace TreeMates
{
    public sealed class PlantNeedBubble : MonoBehaviour
    {
        private readonly List<SpriteRenderer[]> icons = new List<SpriteRenderer[]>();
        private Transform panel;
        private Camera worldCamera;
        private SpriteRenderer[][] checks;
        private const int Order = 60;
        private const float IconPitch = 1.2f;
        private const float IconScale = 1.1f / .42f;
        private const float PanelHeight = 1.45f;
        private const float TailCenter = .86f;
        private const float TailRadius = .12f;
        // GDD 2.8: unmet wishes are only slightly faded so the larger icons stay readable.
        public const float UnsatisfiedAlpha = .8f;
        private Transform tail;
        private float width;
        private bool campaign;
        private List<PlantNeed> visibleNeeds;
        private static readonly Color Ink = PrototypeArt.Hex("5A3E2B");

        public int IconCount => panel && panel.gameObject.activeSelf ? icons.Count : 0;
        public bool IsVisible => panel && panel.gameObject.activeSelf;
        internal Vector2 Size => new Vector2(width, (TailCenter + TailRadius) * 2f);
        internal Transform Panel => panel;

        internal void Show(PlantRuntime plant)
        {
            if (visibleNeeds == null)
            {
                visibleNeeds = plant.Definition.needs.FindAll(need => need.type != PlantNeedType.Position);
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
            var slot = level.PositionOf(plant.Index);
            var occupancy = level.OccupancySnapshot();
            for (var i = 0; i < icons.Count; i++)
            {
                var satisfied = slot >= 0 && NeedEvaluator.EvaluateNeed(visibleNeeds[i], slot, level.Definition, occupancy);
                foreach (var check in checks[i])
                {
                    check.enabled = satisfied;
                }
                foreach (var renderer in icons[i])
                {
                    var tint = renderer.color;
                    tint.a = satisfied ? 1f : UnsatisfiedAlpha;
                    renderer.color = tint;
                }
            }

            panel.gameObject.SetActive(true);
            worldCamera = plant.Board.WorldCamera;
            campaign = plant.Board.UsesCampaignUI;
            Fit(worldCamera);
        }

        internal void Hide()
        {
            if (panel)
            {
                panel.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (IsVisible)
            {
                Fit(worldCamera);
            }
        }

        private void Fit(Camera camera)
        {
            if (!camera)
            {
                return;
            }

            var scale = Mathf.Max(.01f, transform.lossyScale.x);
            panel.localScale = Vector3.one / scale;
            var halfScreen = new Vector2(camera.aspect, 1f) * camera.orthographicSize;
            var min = (Vector2)camera.transform.position - halfScreen;
            var max = (Vector2)camera.transform.position + halfScreen;
            if (campaign)
            {
                min = Vector2.Max(min, new Vector2(-5.4f, -9.6f));
                max = Vector2.Min(max, new Vector2(5.4f, CampaignGameplayUI.HeaderBottomWorld));
            }

            var plant = (Vector2)transform.position;
            var halfHeight = PanelHeight * .5f;
            var tailEdge = TailCenter + TailRadius;
            var above = plant.y + .65f * scale + tailEdge;
            var below = above + halfHeight + .06f > max.y;
            var y = below ? plant.y - .65f * scale - tailEdge : above;
            var halfWidth = width * .5f;
            var x = Mathf.Clamp(plant.x, min.x + halfWidth + .06f, max.x - halfWidth - .06f);
            y = Mathf.Clamp(y, min.y + (below ? halfHeight : tailEdge) + .06f,
                max.y - (below ? tailEdge : halfHeight) - .06f);

            // Keep the dot pointed towards the plant when the bubble shifts at an edge.
            var tailX = Mathf.Clamp(plant.x - x, -halfWidth + .3f, halfWidth - .3f);
            tail.localPosition = new Vector3(tailX, below ? TailCenter : -TailCenter);
            panel.localPosition = (new Vector2(x, y) - plant) / scale;
        }

        private void Build(IReadOnlyList<PlantNeed> needs)
        {
            panel = new GameObject("NeedBubble").transform;
            panel.SetParent(transform, false);
            width = needs.Count * IconPitch + .48f;
            var paper = PrototypeArt.Hex("FFF6E5");
            PrototypeArt.Part(panel, "BubbleOutline", "Rounded", Ink, Vector2.zero, new Vector2(width, PanelHeight), Order);
            PrototypeArt.Part(panel, "BubbleBackground", "Rounded", paper, Vector2.zero,
                new Vector2(width - .11f, PanelHeight - .11f), Order + 1);
            tail = new GameObject("ThoughtTail").transform;
            tail.SetParent(panel, false);
            PrototypeArt.Part(tail, "ThoughtDot", "Circle", Ink, Vector2.zero,
                Vector2.one * (TailRadius * 2f), Order);
            PrototypeArt.Part(tail, "ThoughtDotFill", "Circle", paper, Vector2.zero,
                Vector2.one * (TailRadius * 1.25f), Order + 1);
            checks = new SpriteRenderer[needs.Count][];
            for (var i = 0; i < needs.Count; i++)
            {
                var icon = new GameObject("Need_" + needs[i].type).transform;
                icon.SetParent(panel, false);
                icon.localPosition = new Vector3((i - (needs.Count - 1) * .5f) * IconPitch, 0f);
                icon.localScale = Vector3.one * IconScale;
                BuildIcon(icon, needs[i]);
                icons.Add(icon.GetComponentsInChildren<SpriteRenderer>());
                checks[i] = BuildCheck(icon);
            }
        }

        private static SpriteRenderer[] BuildCheck(Transform icon)
        {
            var check = ArtLibrary.Find("Icons/check");
            if (check)
            {
                return new[] { PrototypeArt.Part(icon, "SatisfiedCheckStart", check, Color.white,
                    new Vector2(.165f, -.155f), Vector2.one * (.45f / IconScale), Order + 4) };
            }

            var green = PrototypeArt.Hex("318243");
            var start = PrototypeArt.Stroke(icon, green, new Vector2(.105f, -.14f),
                new Vector2(.16f, -.195f), .035f, Order + 4);
            var end = PrototypeArt.Stroke(icon, green, new Vector2(.16f, -.195f),
                new Vector2(.24f, -.09f), .035f, Order + 4);
            start.name = "SatisfiedCheckStart";
            end.name = "SatisfiedCheckEnd";
            return new[] { start, end };
        }

        private static void BuildIcon(Transform icon, PlantNeed need)
        {
            if (need.type == PlantNeedType.Near || need.type == PlantNeedType.Avoid)
            {
                // GDD 4: colour disc in a green ring (near) or under a red cross (avoid); the cross covers the disc.
                RelationshipIcon.World(icon, need.type, need.color, .42f, Order + 2);
                return;
            }

            string art;
            switch (need.type)
            {
                case PlantNeedType.Soil: art = ArtLibrary.SoilPath(need.soil); break;
                case PlantNeedType.Alone: art = "Needs/alone"; break;
                case PlantNeedType.Light: art = need.light == LightState.Lit ? "Needs/lit" : "Needs/dark"; break;
                default: return;
            }

            var approved = ArtLibrary.Find(art);
            if (approved)
            {
                var bounds = (Vector2)approved.bounds.size;
                PrototypeArt.Part(icon, "NeedIcon", approved, Color.white, Vector2.zero,
                    bounds * (.42f / Mathf.Max(bounds.x, bounds.y)), Order + 2);
                return;
            }

            switch (need.type)
            {
                case PlantNeedType.Soil:
                    Draw(icon, "Drop", PrototypeArt.Hex("4D9BD5"), Vector2.zero, .4f);
                    if (need.soil == SoilState.Dry)
                    {
                        Slash(icon, Ink);
                    }
                    break;
                case PlantNeedType.Alone:
                    Draw(icon, "Ring", Ink, Vector2.zero, .42f);
                    break;
                case PlantNeedType.Light:
                    DrawLamp(icon, need.light == LightState.Lit, Order + 2);
                    break;
            }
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

        private static void Slash(Transform icon, Color color)
        {
            PrototypeArt.Stroke(icon, color, new Vector2(-.155f, -.155f), new Vector2(.155f, .155f), .046f, Order + 3);
        }

        private static void Draw(Transform icon, string shape, Color color, Vector2 position, float size, int layer = 2)
        {
            PrototypeArt.Part(icon, shape, shape, color, position, Vector2.one * size, Order + layer);
        }
    }
}

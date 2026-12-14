using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>
    /// GDD 11 S02 + GDD 9 "Menu chính": the logo drops in and then floats, Cô Lúa sways and breathes, the three
    /// little plants take turns hopping, the buttons pop in one after another, the Play button gently pulses and
    /// petals drift over the garden. Each element moves through its own wrapper, so the press bounce of a button
    /// keeps working on the button itself. Every number comes from GameTuning ("Menu chính").
    /// </summary>
    internal sealed class MenuAnimator : MonoBehaviour
    {
        private sealed class Leaf
        {
            internal RectTransform View;
            internal float Offset;
            internal float Speed;
            internal float Lane;
            internal float Sway;
            internal float Spin;
        }

        private RectTransform space;
        private RectTransform logo;
        private Vector2 logoRest;
        private RectTransform npc;
        private RectTransform[] flowers = new RectTransform[0];
        private Vector2[] flowerRest = new Vector2[0];
        private RectTransform play;
        private RectTransform[] buttons = new RectTransform[0];
        private Leaf[] leaves = new Leaf[0];
        private float start;

        internal static MenuAnimator Attach(RectTransform root, Transform logo, Transform npc, Transform[] flowers,
            Transform play, Transform[] buttons)
        {
            if (GameTuning.Current.reduceUiMotion)
            {
                return null;
            }

            var animator = root.gameObject.AddComponent<MenuAnimator>();
            animator.space = root;
            animator.logo = Wrap(logo, new Vector2(.5f, .5f));
            animator.logoRest = animator.logo ? animator.logo.anchoredPosition : Vector2.zero;
            // Cô Lúa and the plants stand on the ground: they sway and hop around their feet.
            animator.npc = Wrap(npc, new Vector2(.5f, 0f));
            animator.flowers = new RectTransform[flowers.Length];
            animator.flowerRest = new Vector2[flowers.Length];
            for (var i = 0; i < flowers.Length; i++)
            {
                animator.flowers[i] = Wrap(flowers[i], new Vector2(.5f, 0f));
                animator.flowerRest[i] = animator.flowers[i] ? animator.flowers[i].anchoredPosition : Vector2.zero;
            }
            animator.play = Wrap(play, new Vector2(.5f, .5f));
            animator.buttons = new RectTransform[buttons.Length];
            for (var i = 0; i < buttons.Length; i++)
            {
                animator.buttons[i] = Wrap(buttons[i], new Vector2(.5f, .5f));
            }
            animator.CreateLeaves();
            animator.start = Time.unscaledTime;
            // Show the first frame of the intro straight away (logo up high, buttons small).
            animator.Update();
            return animator;
        }

        // Puts the element inside an empty parent of the same size; the animation moves the parent.
        private static RectTransform Wrap(Transform element, Vector2 pivot)
        {
            var target = element as RectTransform;
            if (!target)
            {
                return null;
            }

            var wrapper = new GameObject(target.name + "Motion", typeof(RectTransform)).GetComponent<RectTransform>();
            wrapper.SetParent(target.parent, false);
            wrapper.SetSiblingIndex(target.GetSiblingIndex());
            wrapper.anchorMin = target.anchorMin;
            wrapper.anchorMax = target.anchorMax;
            wrapper.sizeDelta = target.sizeDelta;
            wrapper.pivot = pivot;
            wrapper.anchoredPosition = target.anchoredPosition + Vector2.Scale(pivot - target.pivot, target.rect.size);
            target.SetParent(wrapper, true);
            return wrapper;
        }

        private void CreateLeaves()
        {
            var tuning = GameTuning.Current;
            var sprite = ArtLibrary.Find("Effects/petal", false);
            if (!sprite || tuning.menuLeafCount <= 0)
            {
                return;
            }

            var layer = new GameObject("MenuLeaves", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(space, false);
            // Behind every menu element, in front of the garden picture.
            layer.SetAsFirstSibling();
            UiSkin.Stretch(layer);
            var random = new System.Random(7);
            leaves = new Leaf[tuning.menuLeafCount];
            for (var i = 0; i < leaves.Length; i++)
            {
                var image = new GameObject("MenuLeaf" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.rectTransform.SetParent(layer, false);
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var colors = tuning.menuLeafColors;
                var color = colors != null && colors.Length > 0 ? colors[i % colors.Length] : Color.white;
                color.a *= tuning.menuLeafAlpha;
                image.color = color;
                image.rectTransform.sizeDelta = Vector2.one * (tuning.menuLeafSize * Mathf.Lerp(.7f, 1.2f, (float)random.NextDouble()));
                leaves[i] = new Leaf
                {
                    View = image.rectTransform,
                    Offset = (i + (float)random.NextDouble() * .5f) / leaves.Length,
                    Speed = Mathf.Lerp(.8f, 1.25f, (float)random.NextDouble()),
                    Lane = Mathf.Lerp(-.46f, .46f, (float)random.NextDouble()),
                    Sway = Mathf.Lerp(.6f, 1.4f, (float)random.NextDouble()),
                    Spin = Mathf.Lerp(-50f, 50f, (float)random.NextDouble())
                };
            }
        }

        private void Update()
        {
            var tuning = GameTuning.Current;
            var t = Time.unscaledTime - start;
            var intro = Mathf.Max(.05f, tuning.menuIntroSeconds);

            if (logo)
            {
                var drop = (1f - OutBack(Mathf.Clamp01(t / intro))) * tuning.logoDropHeight;
                var settled = Mathf.Max(0f, t - intro);
                var bob = Mathf.Sin(settled / Mathf.Max(.2f, tuning.logoFloatSeconds) * Mathf.PI * 2f) *
                    tuning.logoFloatAmplitude;
                logo.anchoredPosition = logoRest + Vector2.up * (drop + bob);
            }

            if (npc)
            {
                var phase = t / Mathf.Max(.2f, tuning.npcSwaySeconds) * Mathf.PI * 2f;
                npc.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * tuning.npcSwayDegrees);
                npc.localScale = new Vector3(1f, 1f + tuning.npcBreath * (.5f - .5f * Mathf.Cos(phase * 2f)), 1f);
            }

            var hop = Mathf.Max(.05f, tuning.flowerHopSeconds);
            var step = hop * .6f;
            var cycle = step * Mathf.Max(0, flowers.Length - 1) + hop + Mathf.Max(0f, tuning.flowerHopRest);
            var hopTime = Mathf.Repeat(Mathf.Max(0f, t - intro), cycle);
            for (var i = 0; i < flowers.Length; i++)
            {
                if (!flowers[i])
                {
                    continue;
                }
                var u = (hopTime - i * step) / hop;
                var lift = u > 0f && u < 1f ? Mathf.Sin(u * Mathf.PI) : 0f;
                flowers[i].anchoredPosition = flowerRest[i] + Vector2.up * (lift * tuning.flowerHopHeight);
            }

            if (play)
            {
                var pulse = t > intro ? .5f - .5f * Mathf.Cos((t - intro) / Mathf.Max(.2f, tuning.playPulseSeconds) * Mathf.PI * 2f) : 0f;
                play.localScale = Vector3.one * (Pop(t, 0, intro, tuning) * (1f + (tuning.playPulseScale - 1f) * pulse));
            }
            for (var i = 0; i < buttons.Length; i++)
            {
                if (buttons[i])
                {
                    buttons[i].localScale = Vector3.one * Pop(t, i + 1, intro, tuning);
                }
            }

            if (leaves.Length > 0)
            {
                var area = space.rect;
                var size = tuning.menuLeafSize;
                foreach (var leaf in leaves)
                {
                    var seconds = Mathf.Max(1f, tuning.menuLeafSeconds) / leaf.Speed;
                    var u = Mathf.Repeat(t / seconds + leaf.Offset, 1f);
                    var x = leaf.Lane * area.width + Mathf.Sin(t * leaf.Sway + leaf.Offset * 10f) * size;
                    leaf.View.anchoredPosition = new Vector2(x, Mathf.Lerp(area.yMax + size, area.yMin - size, u));
                    leaf.View.localRotation = Quaternion.Euler(0f, 0f, t * leaf.Spin + leaf.Offset * 360f);
                }
            }
        }

        // The index-th button pops from small to full size, one after another.
        private static float Pop(float t, int index, float intro, GameTuning tuning)
        {
            var u = Mathf.Clamp01((t - index * tuning.menuButtonStagger) / intro);
            return Mathf.LerpUnclamped(tuning.menuPopStartScale, 1f, OutBack(u));
        }

        private static float OutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}

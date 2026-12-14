using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    /// <summary>
    /// GDD 2.7 / 9: whatever the player receives (seeds, hints, +3 moves) visibly flies from where it was
    /// given into the counter that keeps it. Each arrival adds its share and bumps that counter.
    /// Every look-and-feel number comes from GameTuning ("Nhận quà").
    /// </summary>
    internal static class UiFlight
    {
        internal sealed class Item
        {
            internal string Icon;
            internal string Caption;
            internal Vector3 From;
            // When set, the item leaves from this element's position at the moment its delay ends.
            internal Transform Source;
            internal bool Launched;
            internal Vector2 Burst;
            internal Transform Target;
            internal RectTransform Counter;
            internal float Delay;
            internal float Side;
            internal Action Arrived;
            internal RectTransform View;
            internal Vector2 Start;
        }

        /// <summary>Seeds burst out of <paramref name="from"/> and fly one by one into the seed counter.</summary>
        internal static List<Item> Seeds(Vector3 from, int total, Transform target, RectTransform counter,
            float startDelay, Action<int> arrived, Transform source = null)
        {
            var items = new List<Item>();
            if (total <= 0)
            {
                return items;
            }

            var tuning = GameTuning.Current;
            var random = new System.Random(total * 31 + 7);
            var count = tuning.reduceUiMotion ? 1 : Mathf.Clamp(
                Mathf.CeilToInt(total / (float)Mathf.Max(1, tuning.rewardSeedsPerIcon)), 1,
                Mathf.Max(1, tuning.rewardMaxSeedIcons));
            for (var i = 0; i < count; i++)
            {
                var share = total / count + (i < total % count ? 1 : 0);
                var angle = (i / (float)count + (float)random.NextDouble() * .12f) * Mathf.PI * 2f;
                var spread = Mathf.Lerp(.55f, 1f, (float)random.NextDouble());
                items.Add(new Item
                {
                    Icon = "Seed",
                    From = from,
                    Source = source,
                    Burst = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (tuning.rewardBurstRadius * spread),
                    Target = target,
                    Counter = counter,
                    Delay = startDelay + i * tuning.rewardStagger,
                    Side = i % 2 == 0 ? 1f : -1f,
                    Arrived = () => arrived(share)
                });
            }
            return items;
        }

        /// <summary>One item (a hint, +3 moves) hops up out of <paramref name="from"/> and flies to its counter.</summary>
        internal static Item Single(string icon, Vector3 from, Transform target, RectTransform counter, float delay,
            float side, Action arrived, string caption = null) => new Item
        {
            Icon = icon,
            Caption = caption,
            From = from,
            Burst = Vector2.up * (GameTuning.Current.rewardBurstRadius * .5f),
            Target = target,
            Counter = counter,
            Delay = delay,
            Side = side,
            Arrived = arrived
        };

        /// <summary>
        /// Plays the flights on their own layer above every open popup. With <paramref name="block"/> nothing
        /// can be pressed until the last item has landed. <paramref name="layer"/> receives the layer so the
        /// owner can cancel the flight; <paramref name="done"/> runs after the end delay.
        /// </summary>
        internal static IEnumerator Play(RectTransform root, List<Item> items, bool block, Action<GameObject> layer,
            Action done = null, string startSound = null)
        {
            var tuning = GameTuning.Current;
            var reduced = tuning.reduceUiMotion;
            var burstSeconds = reduced ? 0f : Mathf.Max(0f, tuning.rewardBurstSeconds);
            var duration = Mathf.Max(.01f, reduced ? Mathf.Min(tuning.rewardFlySeconds, .18f) : tuning.rewardFlySeconds);
            if (startSound != null)
            {
                GameAudio.Instance?.Play(startSound);
            }

            var space = CreateLayer(root, block);
            layer?.Invoke(space.gameObject);
            foreach (var item in items)
            {
                item.Start = space.InverseTransformPoint(item.From);
                item.View = CreateView(space, item);
            }

            var flights = new List<Item>(items);
            var pops = new Dictionary<RectTransform, float>();
            var start = Time.unscaledTime;
            var lastCoin = float.NegativeInfinity;
            while (flights.Count > 0 || pops.Count > 0)
            {
                if (!space)
                {
                    yield break;
                }
                var now = Time.unscaledTime;
                for (var i = flights.Count - 1; i >= 0; i--)
                {
                    var flight = flights[i];
                    var elapsed = now - start - (reduced ? 0f : flight.Delay);
                    if (elapsed < 0f)
                    {
                        flight.View.localScale = Vector3.zero;
                        continue;
                    }

                    if (!flight.Launched)
                    {
                        flight.Launched = true;
                        if (flight.Source)
                        {
                            flight.Start = space.InverseTransformPoint(flight.Source.position);
                        }
                    }

                    if (elapsed < burstSeconds)
                    {
                        var k = 1f - Mathf.Pow(1f - elapsed / burstSeconds, 3f);
                        flight.View.localPosition = flight.Start + flight.Burst * k;
                        flight.View.localScale = Vector3.one * Mathf.Lerp(.4f, 1f, k);
                        continue;
                    }

                    var target = flight.Target ? (Vector2)space.InverseTransformPoint(flight.Target.position) :
                        flight.Start + flight.Burst;
                    var u = Mathf.Clamp01((elapsed - burstSeconds) / duration);
                    var e = u * u;
                    var begin = flight.Start + (reduced ? Vector2.zero : flight.Burst);
                    var path = target - begin;
                    var bend = reduced ? Vector2.zero :
                        new Vector2(-path.y, path.x).normalized * (tuning.rewardArc * flight.Side);
                    var control = (begin + target) * .5f + bend;
                    flight.View.localPosition = (1f - e) * (1f - e) * begin + 2f * (1f - e) * e * control + e * e * target;
                    flight.View.localScale = Vector3.one * (reduced ? 1f : Mathf.Lerp(1f, tuning.rewardEndScale, e));
                    if (u < 1f)
                    {
                        continue;
                    }

                    flight.Arrived?.Invoke();
                    if (flight.Counter && !reduced)
                    {
                        pops[flight.Counter] = now;
                    }
                    if (now - lastCoin >= tuning.rewardCoinSoundGap)
                    {
                        lastCoin = now;
                        GameAudio.Instance?.Play(AudioEvents.S_coin);
                    }
                    UnityEngine.Object.Destroy(flight.View.gameObject);
                    flights.RemoveAt(i);
                }

                foreach (var counter in new List<RectTransform>(pops.Keys))
                {
                    if (!counter)
                    {
                        pops.Remove(counter);
                        continue;
                    }
                    var t = (now - pops[counter]) / Mathf.Max(.01f, tuning.rewardPopSeconds);
                    counter.localScale = Vector3.one * (1f + (tuning.rewardPopScale - 1f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)));
                    if (t >= 1f)
                    {
                        counter.localScale = Vector3.one;
                        pops.Remove(counter);
                    }
                }
                yield return null;
            }

            if (!reduced)
            {
                yield return new WaitForSecondsRealtime(Mathf.Max(0f, tuning.rewardEndDelay));
            }
            if (!space)
            {
                yield break;
            }
            Remove(space.gameObject);
            done?.Invoke();
        }

        /// <summary>Hides a cancelled flight at once (it may still be found this frame) and destroys it.</summary>
        internal static void Remove(GameObject layer)
        {
            if (!layer)
            {
                return;
            }
            layer.SetActive(false);
            UnityEngine.Object.Destroy(layer);
        }

        /// <summary>
        /// Raises a counter above the popup dimmer while something flies into it (the bar under a popup is
        /// dark otherwise). Lowering it puts it back in its normal drawing order.
        /// </summary>
        internal static void Lift(RectTransform counter, bool raise)
        {
            if (!counter)
            {
                return;
            }
            var canvas = counter.GetComponent<Canvas>();
            if (!raise)
            {
                if (canvas)
                {
                    canvas.overrideSorting = false;
                }
                return;
            }

            var order = TopOrder(counter) + 1;
            if (!canvas)
            {
                canvas = counter.gameObject.AddComponent<Canvas>();
                counter.gameObject.AddComponent<GraphicRaycaster>();
            }
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
        }

        // The highest sorting order used by the canvas hierarchy that contains this element.
        private static int TopOrder(Transform element)
        {
            var root = element.GetComponentInParent<Canvas>();
            if (!root)
            {
                return 0;
            }
            root = root.rootCanvas;
            var order = root.sortingOrder;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>())
            {
                if (canvas.overrideSorting && canvas.transform != element)
                {
                    order = Mathf.Max(order, canvas.sortingOrder);
                }
            }
            return order;
        }

        private static RectTransform CreateLayer(RectTransform root, bool block)
        {
            // A cancelled layer with the same name may still exist until the end of the frame, and pictures reuse a
            // child with the same name, so build it under its own name first.
            var layer = UiSkin.Image(root, "RewardFlight" + root.childCount, "", Vector2.zero, Vector2.zero, Color.clear);
            layer.name = "RewardFlight";
            UiSkin.Stretch(layer.rectTransform);
            layer.preserveAspect = false;
            layer.raycastTarget = block;
            // Draw above every popup that is open now (each popup has its own sorting canvas).
            var canvas = layer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = TopOrder(root) + 3;
            if (block)
            {
                layer.gameObject.AddComponent<GraphicRaycaster>();
            }
            return layer.rectTransform;
        }

        private static RectTransform CreateView(RectTransform layer, Item item)
        {
            var tuning = GameTuning.Current;
            // Pictures reuse a child with the same name, so build each under its own name first.
            var image = UiSkin.Icon(layer, "Flying" + item.Icon + layer.childCount, item.Icon, item.Start,
                tuning.rewardIconSize);
            image.name = "Flying" + item.Icon;
            image.raycastTarget = false;
            if (!string.IsNullOrEmpty(item.Caption))
            {
                var caption = UiSkin.SingleLine(image.transform, "Caption", item.Caption,
                    Vector2.right * (tuning.rewardIconSize * .55f), new Vector2(tuning.rewardIconSize, tuning.rewardIconSize * .7f),
                    Mathf.RoundToInt(tuning.rewardIconSize * .55f));
                caption.color = Color.white;
                caption.outlineColor = UiSkin.Ink;
                caption.outlineWidth = .3f;
                caption.raycastTarget = false;
            }
            image.rectTransform.localScale = Vector3.zero;
            return image.rectTransform;
        }
    }
}

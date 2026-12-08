using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignTransition : MonoBehaviour
    {
        private static bool busy;

        internal static void Load(string scene)
        {
            if (busy)
            {
                return;
            }

            busy = true;
            GameAudio.Instance?.Play(AudioEvents.U_transition);
            var canvas = CampaignCanvas.Create("LeafTransition", 30000);
            DontDestroyOnLoad(canvas.gameObject);
            canvas.gameObject.AddComponent<CampaignTransition>().StartCoroutine(
                Run(canvas, scene));
        }

        private static IEnumerator Run(CampaignCanvas canvas, string scene)
        {
            var blocker = UiSkin.Image(canvas.transform, "InputBlocker", "Transition/Blocker",
                Vector2.zero, Vector2.zero, Color.clear);
            UiSkin.Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            var leaves = new RectTransform[8];
            for (var i = 0; i < leaves.Length; i++)
            {
                var leaf = UiSkin.Icon(canvas.Root, "Leaf" + i, "Leaf", Vector2.zero, 2500);
                leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 45);
                leaves[i] = leaf.rectTransform;
            }

            yield return MoveLeaves(leaves, true);
            yield return SceneManager.LoadSceneAsync(scene);
            yield return MoveLeaves(leaves, false);
            busy = false;
            Destroy(canvas.gameObject);
        }

        private static IEnumerator MoveLeaves(RectTransform[] leaves, bool closing)
        {
            for (var elapsed = 0f; elapsed < .25f; elapsed += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0, 1, elapsed / .25f);
                PlaceLeaves(leaves, closing ? t : 1f - t);
                yield return null;
            }
            PlaceLeaves(leaves, closing ? 1f : 0f);
        }

        private static void PlaceLeaves(RectTransform[] leaves, float closed)
        {
            for (var i = 0; i < leaves.Length; i++)
            {
                var angle = i * Mathf.PI / 4;
                var distance = Mathf.Lerp(2700, 420, closed);
                leaves[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            }
        }
    }
}

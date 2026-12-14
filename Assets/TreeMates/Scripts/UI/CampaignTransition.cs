using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TreeMates
{
    internal sealed class CampaignTransition : MonoBehaviour
    {
        private static CampaignTransition active;

        internal static void Load(string scene)
        {
            if (active)
            {
                return;
            }

            if (EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            GameAudio.Instance?.Play(AudioEvents.U_transition);
            var canvas = CampaignCanvas.Create("LeafTransition", 30000);
            DontDestroyOnLoad(canvas.gameObject);
            active = canvas.gameObject.AddComponent<CampaignTransition>();
            active.StartCoroutine(Run(canvas, scene));
        }

        private void OnDestroy()
        {
            if (active == this)
            {
                active = null;
            }
        }

        private static IEnumerator Run(CampaignCanvas canvas, string scene)
        {
            var blocker = UiSkin.Image(canvas.transform, "InputBlocker", "Transition/Blocker",
                Vector2.zero, Vector2.zero, Color.clear);
            UiSkin.Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;

            var reduced = GameTuning.Current.reduceUiMotion;
            var leaves = new RectTransform[reduced ? 0 : 8];
            if (reduced)
            {
                blocker.color = UiSkin.Cream;
            }
            for (var i = 0; i < leaves.Length; i++)
            {
                var leaf = UiSkin.Icon(canvas.Root, "Leaf" + i, "Leaf", Vector2.zero, 2500);
                leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 45);
                leaves[i] = leaf.rectTransform;
            }

            yield return MoveLeaves(leaves, true);
            var loading = UiSkin.Frame(canvas.Root, "SceneLoading", "Card/Meta", Vector2.zero,
                new Vector2(480, 184), UiSkin.Cream);
            UiSkin.Paragraph(loading.transform, "Label", Strings.Get("uiLoading"), Vector2.zero,
                new Vector2(416, 112));
            yield return SceneManager.LoadSceneAsync(scene);
            loading.gameObject.SetActive(false);
            yield return MoveLeaves(leaves, false);
            Destroy(canvas.gameObject);
        }

        private static IEnumerator MoveLeaves(RectTransform[] leaves, bool closing)
        {
            if (leaves.Length == 0)
            {
                yield break;
            }
            var duration = Mathf.Max(.01f, GameTuning.Current.transitionHalfSeconds);
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0, 1, elapsed / duration);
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

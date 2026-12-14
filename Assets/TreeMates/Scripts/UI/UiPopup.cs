using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TreeMates
{
    internal sealed class UiPopup : MonoBehaviour
    {
        private bool duck;
        private bool shop;
        private bool audioOpen;
        private bool closing;
        private GameAudio gameAudio;

        internal Transform Body { get; private set; }

        internal static UiPopup Open(RectTransform root, string name, string title, Color titleColor,
            float height, Action onClose = null, bool closable = false, float width = 888, int titleFont = 64)
        {
            if (EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            var shade = UiSkin.Image(root.parent, name, "Popup/Shade", Vector2.zero, Vector2.zero,
                UiSkin.ModalShade);
            shade.sprite = null;
            shade.color = UiSkin.ModalShade;
            UiSkin.Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var popup = shade.gameObject.AddComponent<UiPopup>();
            var body = UiSkin.Frame(root, name + "Body", "Popup/Frame", Vector2.zero, new Vector2(width, height),
                UiSkin.Cream);
            // Keep the dimmer directly below this popup, including when two dialogs are stacked.
            var popupCanvas = body.gameObject.AddComponent<Canvas>();
            popupCanvas.overrideSorting = true;
            var parentCanvas = root.GetComponentInParent<Canvas>();
            popupCanvas.sortingOrder = parentCanvas.sortingOrder + 2 * root.parent.childCount;
            var shadeCanvas = shade.gameObject.AddComponent<Canvas>();
            shadeCanvas.overrideSorting = true;
            shadeCanvas.sortingOrder = popupCanvas.sortingOrder - 1;
            shade.gameObject.AddComponent<GraphicRaycaster>();
            body.gameObject.AddComponent<GraphicRaycaster>();
            body.raycastTarget = true;
            shade.gameObject.AddComponent<TapAudio>();
            body.gameObject.AddComponent<TapAudio>();
            popup.Body = body.transform;
            var heading = UiSkin.Frame(popup.Body, "TitleStrip", "Popup/Title/" + name,
                new Vector2(0, height * .5f - 10), new Vector2(700, 126), titleColor, 63);
            UiSkin.FramedLabel(heading.transform, "Title", title, Vector2.zero, new Vector2(700, 108), titleFont);
            if (closable)
            {
                var close = UiSkin.Frame(popup.Body, "Close", "Button/Close",
                    new Vector2(width * .5f - CampaignLayout.TouchSize * .5f, height * .5f - 50),
                    Vector2.one * CampaignLayout.TouchSize, UiSkin.Orange, CampaignLayout.TouchSize / 2);
                if (!ArtLibrary.Find("Frames/close"))
                {
                    UiSkin.FramedLabel(close.transform, "Label", Strings.Get("closeIcon"), Vector2.zero,
                        new Vector2(120, 76), 42, UiSkin.LabelFrame.Circle);
                }
                UiSkin.AttachButton(close, () =>
                {
                    popup.Back();
                    onClose?.Invoke();
                });
            }

            popup.gameAudio = GameAudio.Instance;
            popup.audioOpen = true;
            popup.duck = name != "PausePopup" && name != "VictoryPopup" && name != "DefeatPopup";
            popup.gameAudio?.PopupChanged(true, popup.duck);
            popup.shop = name == "ShopPage";
            if (popup.shop)
            {
                popup.gameAudio?.ShopChanged(true);
            }
            var unlocked = name == "ChapterUnlockedPopup" || name == "NewAppearancePopup";
            popup.gameAudio?.Play(unlocked ? AudioEvents.U_unlock : AudioEvents.U_popup_open);
            popup.StartCoroutine(popup.Appear());
            return popup;
        }

        internal static UiPopup Error(RectTransform root, string messageKey, string actionKey, Action action)
        {
            var popup = Open(root, "ErrorPopup", Strings.Get("uiLoadErrorTitle"), UiSkin.Pink, 560);
            UiSkin.Paragraph(popup.Body, "ErrorMessage", Strings.Get(messageKey), Vector2.up * 42,
                new Vector2(740, 200)).color = UiSkin.DangerInk;
            UiSkin.Button(popup.Body, "ErrorAction", Strings.Get(actionKey), Vector2.down * 144,
                new Vector2(620, CampaignLayout.PrimaryHeight), UiSkin.Green, () =>
                {
                    popup.Close(false);
                    action();
                });
            return popup;
        }

        internal void Back()
        {
            if (closing)
            {
                return;
            }
            if (gameAudio) gameAudio.Play(AudioEvents.U_back);
            Close(false);
        }

        internal void Close() => Close(true);

        private void Close(bool closeSound)
        {
            if (closing || !gameObject.activeSelf)
            {
                return;
            }
            closing = true;
            if (closeSound && gameAudio) gameAudio.Play(AudioEvents.U_popup_close);
            ReleaseAudio();
            Body.gameObject.SetActive(false);
            Destroy(Body.gameObject);
            name += "ClosingShade";
            var dimmer = GetComponent<Image>();
            dimmer.raycastTarget = false;
            var tuning = GameTuning.Current;
            if (tuning.reduceUiMotion || tuning.popupCloseSeconds <= 0f)
            {
                Destroy(gameObject);
            }
            else
            {
                StartCoroutine(FadeShade(dimmer, tuning.popupCloseSeconds));
            }
        }

        private IEnumerator FadeShade(Image dimmer, float duration)
        {
            var tint = dimmer.color;
            var alpha = tint.a;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                tint.a = Mathf.SmoothStep(alpha, 0f, elapsed / duration);
                dimmer.color = tint;
                yield return null;
            }
            Destroy(gameObject);
        }

        private void OnDisable() => ReleaseAudio();

        private void ReleaseAudio()
        {
            if (!audioOpen)
            {
                return;
            }
            audioOpen = false;
            if (gameAudio) gameAudio.PopupChanged(false, duck);
            if (shop && gameAudio)
            {
                gameAudio.ShopChanged(false);
            }
            duck = false;
            shop = false;
        }

        private IEnumerator Appear()
        {
            var tuning = GameTuning.Current;
            var duration = Mathf.Max(.01f, tuning.popupOpenSeconds);
            for (var elapsed = 0f; !closing && !tuning.reduceUiMotion && elapsed < duration;
                elapsed += Time.unscaledDeltaTime)
            {
                var phase = elapsed / duration;
                var scale = phase < .65f ? Mathf.SmoothStep(.9f, 1.025f, phase / .65f) :
                    Mathf.SmoothStep(1.025f, 1f, (phase - .65f) / .35f);
                var rect = (RectTransform)Body;
                var area = ((RectTransform)rect.parent).rect;
                var maxScale = Mathf.Min(area.width / rect.rect.width, area.height / (rect.rect.height + 106f));
                Body.localScale = Vector3.one * Mathf.Min(scale, maxScale);
                yield return null;
            }
            if (!closing)
            {
                Body.localScale = Vector3.one;
            }
        }
    }
}

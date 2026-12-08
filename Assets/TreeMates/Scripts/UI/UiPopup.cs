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
                new Color(0f, 0f, 0f, .55f));
            shade.sprite = null;
            shade.color = new Color(0f, 0f, 0f, .55f);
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
                var close = UiSkin.Frame(popup.Body, "Close", "Button/Close", new Vector2(width * .5f - 44, height * .5f - 50),
                    Vector2.one * 120, UiSkin.Orange, 60);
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

        internal void Back()
        {
            if (gameAudio) gameAudio.Play(AudioEvents.U_back);
            Close(false);
        }

        internal void Close() => Close(true);

        private void Close(bool closeSound)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }
            if (closeSound && gameAudio) gameAudio.Play(AudioEvents.U_popup_close);
            Body.gameObject.SetActive(false);
            gameObject.SetActive(false);
            Destroy(Body.gameObject);
            Destroy(gameObject);
        }

        private void OnDisable()
        {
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
            for (var elapsed = 0f; elapsed < .3f; elapsed += Time.unscaledDeltaTime)
            {
                var scale = elapsed < .2f ? Mathf.Lerp(.8f, 1.05f, elapsed / .2f) :
                    Mathf.Lerp(1.05f, 1f, (elapsed - .2f) / .1f);
                Body.localScale = Vector3.one * scale;
                yield return null;
            }
            Body.localScale = Vector3.one;
        }
    }
}

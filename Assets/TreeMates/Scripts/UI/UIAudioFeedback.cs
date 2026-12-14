using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TreeMates
{
    [RequireComponent(typeof(Button))]
    public sealed class UIAudioFeedback : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        private bool locked;
        private Button button;

        private void Awake() => button = GetComponent<Button>();

        internal void SetLocked(bool value = true) => locked = value;

        private void Play()
        {
            if (!button.isActiveAndEnabled)
            {
                return;
            }

            if (locked || !button.IsInteractable())
            {
                GameAudio.Instance?.Tick(AudioEvents.U_locked, .2f);
                return;
            }
            var sound = SoundFor(gameObject.name);
            if (sound != null)
            {
                GameAudio.Instance?.Play(sound);
            }
        }

        private static string SoundFor(string name)
        {
            if (name.EndsWith("Toggle", StringComparison.Ordinal) || name == "Close" ||
                name == "CloseSettingsButton" || name == "PageBack" || name == "MyShopBackToBook") return null;
            if (name.StartsWith("Close", StringComparison.Ordinal) || name.Contains("Back") ||
                name == "ResultHomeButton" || name == "PauseMapButton" || name == "SkipDialogueButton")
            {
                return AudioEvents.U_back;
            }
            switch (name)
            {
                case "SelectLevelButton":
                case "LaterButton":
                case "ResultAddMovesButton":
                case "RestartButton":
                case "HintButton":
                case "AddMovesButton":
                case "DialogueNextButton":
                case "SettingsButton":
                case "PauseSettingsButton":
                case "SettingsHelpButton":
                case "AboutButton":
                case "MyShopButton":
                case "ErrorAction":
                case "HelpButton":
                case "HomeButton":
                case "SeedCounter":
                case "shopButton":
                case "plantBookButton":
                case "achievementsButton":
                case "journalButton":
                case "ClaimButton": // the claim plays S_reward itself (CampaignGameplayUI.FlyGifts)
                case "ContinueButton":
                case "PreviousJournalPage":
                case "NextJournalPage":
                    return null;
                default:
                    return name.StartsWith("JournalTab", StringComparison.Ordinal) ? null : AudioEvents.U_tap;
            }
        }

        /// <summary>Plays feedback for a primary mouse or touch press.</summary>
        public void OnPointerDown(PointerEventData value)
        {
            if (value.button == PointerEventData.InputButton.Left)
            {
                Play();
            }
        }

        /// <summary>Plays feedback for keyboard or controller activation.</summary>
        public void OnSubmit(BaseEventData value) => Play();
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class GardenHUD : MonoBehaviour
    {
        private GameplayController controller;
        private TMP_Text moves;
        private Button bonus;
        private TMP_Text seeds;
        private TMP_Text hintBadge;
        private TMP_Text movesBadge;

        /// <summary>Binds the counter and bonus button to the current board.</summary>
        public void Bind(GameplayController owner)
        {
            Unbind();
            controller = owner;
            if (!controller)
            {
                return;
            }

            moves = GameplayLayout.Element(transform, "MovesSummary").GetComponent<TMP_Text>();
            bonus = GameplayLayout.Element(transform, "AddMovesButton").GetComponent<Button>();
            seeds = TreeMatesArt.Text(transform, "SeedsSummary", "", new Vector2(368, 550), new Vector2(245, 70), 38);
            var hint = GameplayLayout.Element(transform, "HintButton");
            hintBadge = CreateBadge(hint.transform);
            movesBadge = CreateBadge(bonus.transform);
            bonus.onClick.AddListener(AddMoves);
            controller.Game.Events.SeedsChanged += ShowSeeds;
            controller.Game.Events.InventoryChanged += ShowInventory;
            var progress = controller.Game.Progress ?? PlayerProgress.Shared;
            ShowSeeds(progress.seeds);
            ShowInventory(progress.hints, progress.extraMoves);
            controller.Game.Events.MoveCountChanged += OnMoves;
            controller.Game.Events.GameStateChanged += OnState;
            Refresh();
        }

        private void AddMoves() => controller.Game.UseExtraMoves();

        internal static TMP_Text CreateBadge(Transform button)
        {
            var background = UiSkin.Frame(button, "InventoryBadge", "Control/Badge", new Vector2(51, 42),
                new Vector2(54, 54), PrototypeArt.Hex("CC4848"), 27);
            var count = UiSkin.FramedLabel(background.transform, "Count", "", Vector2.zero,
                new Vector2(54, 40), 36, UiSkin.LabelFrame.Circle);
            count.color = Color.white;
            return count;
        }

        internal static void ShowBadge(TMP_Text badge, int count)
        {
            var text = count.ToString();
            var changed = badge.text != text;
            badge.text = text;
            badge.transform.parent.gameObject.SetActive(count > 0);
            if (changed && count > 0)
            {
                UiFeedbackPulse.Play(badge.transform);
            }
        }

        private void ShowSeeds(int count) => seeds.text = Strings.Format("seedsBalance", count);

        private void ShowInventory(int hints, int extraMoves)
        {
            ShowBadge(hintBadge, hints);
            ShowBadge(movesBadge, extraMoves);
        }

        private void OnMoves(MoveCountEvent value) => Refresh();
        private void OnState(GameStateEvent value) => Refresh();

        private void Refresh()
        {
            var level = controller.State;
            if (level == null)
            {
                bonus.interactable = false;
                return;
            }

            var remaining = level.Moves.Remaining;
            moves.text = Strings.Format("movesRemaining", remaining);
            moves.color = PrototypeArt.Hex(remaining <= GameTuning.Current.lowMovesThreshold ? "F6A65A" : "5A3E2B");
            bonus.interactable = level.Status == GameState.Playing && !level.Moves.BonusUsed;
        }

        private void OnDisable() => Unbind();

        private void Unbind()
        {
            if (!controller)
            {
                return;
            }

            bonus.onClick.RemoveListener(AddMoves);
            controller.Game.Events.SeedsChanged -= ShowSeeds;
            controller.Game.Events.InventoryChanged -= ShowInventory;
            controller.Game.Events.MoveCountChanged -= OnMoves;
            controller.Game.Events.GameStateChanged -= OnState;
            controller = null;
        }
    }
}

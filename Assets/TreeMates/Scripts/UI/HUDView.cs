using TMPro;
using UnityEngine;
namespace TreeMates
{
    public sealed class HUDView : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private TMP_Text levelName;
        [SerializeField] private TMP_Text hintMessage;
        private void OnEnable()
        {
            if(controller==null) controller=GetComponentInParent<GameplayController>();
            if(controller==null) return;
            controller.Game.Events.LevelLoaded+=OnLevelLoaded;
            controller.Game.Events.LevelRestarted+=OnLevelRestarted;
            controller.Game.Events.HintProvided+=OnHintProvided;
        }
        private void OnDisable()
        {
            if(controller==null) return;
            controller.Game.Events.LevelLoaded-=OnLevelLoaded;
            controller.Game.Events.LevelRestarted-=OnLevelRestarted;
            controller.Game.Events.HintProvided-=OnHintProvided;
        }
        private void OnLevelLoaded(LevelRuntime value)
        {
            if (levelName)
            {
                var chapter = controller.Catalog != null ? controller.Catalog.FindChapter(value.Definition) : null;
                levelName.text = chapter == null ? value.Definition.displayName :
                    chapter.levels.Length == 1 ? Strings.ChapterTitle(chapter) :
                    Strings.Format("chapterLevelTitle", Strings.ChapterTitle(chapter), value.Definition.levelIndex);
                levelName.color = PrototypeArt.Hex(value.Definition.IsNight ? "FFF6E5" : "5A3E2B");
            }
            ClearHint();
        }
        private void OnLevelRestarted(LevelRuntime value) { ClearHint(); }
        private void OnHintProvided(HintEvent value)
        {
            if (hintMessage != null)
            {
                var plantName = string.IsNullOrEmpty(value.PlantName)
                    ? Strings.Format("plantNumber", value.Placement.PlantIndex + 1)
                    : value.PlantName;
                hintMessage.text = Strings.Format("hintPlacement", plantName, value.SlotId);
            }
        }

        private void ClearHint() { if(hintMessage!=null) hintMessage.text=string.Empty; }
    }
}

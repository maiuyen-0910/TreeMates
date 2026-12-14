using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class LevelNavigationUI : MonoBehaviour
    {
        [SerializeField] private GameplayController controller;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button hintButton;
        [SerializeField] private Button previousLevelButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button selectLevelButton;
        [SerializeField] private Button closeLevelSelectButton;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private Transform navigationButtonsRoot;
        [SerializeField] private Transform levelSelectRoot;
        [SerializeField] private LevelSelectItemView levelSelectItemPrefab;
        private bool panelAudible;
        private string currentLevelId;
        private string completedLevelId;
        private LevelDefinition[] displayedLevels;
        private LevelSelectItemView[] levelItems = System.Array.Empty<LevelSelectItemView>();
        private void OnEnable()
        {
            if(controller==null) controller=GetComponentInParent<GameplayController>();
            if(controller==null) return;
            var canvas=restartButton==null ? null : restartButton.GetComponentInParent<Canvas>();
            if(canvas!=null)
            {
                GameplayLayout.Apply(canvas);
                previousLevelButton=GameplayLayout.Element(canvas.transform,"PreviousLevelButton").GetComponent<Button>();
                restartButton=GameplayLayout.Element(canvas.transform,"RestartButton").GetComponent<Button>();
                hintButton=GameplayLayout.Element(canvas.transform,"HintButton").GetComponent<Button>();
                nextLevelButton=GameplayLayout.Element(canvas.transform,"NextLevelButton").GetComponent<Button>();
                selectLevelButton=GameplayLayout.Element(canvas.transform,"SelectLevelButton").GetComponent<Button>();
                closeLevelSelectButton=GameplayLayout.Element(canvas.transform,"CloseLevelSelectButton").GetComponent<Button>();
                levelSelectPanel=GameplayLayout.Element(canvas.transform,"LevelSelectPanel");
                navigationButtonsRoot=GameplayLayout.Element(canvas.transform,"NavigationButtons").transform;
                levelSelectRoot=GameplayLayout.Element(canvas.transform,"LevelSelect").transform;
            }
            if(restartButton!=null) restartButton.onClick.AddListener(Restart);
            if(hintButton!=null) hintButton.onClick.AddListener(RequestHint);
            if(previousLevelButton!=null) previousLevelButton.onClick.AddListener(PreviousLevel);
            if(nextLevelButton!=null) nextLevelButton.onClick.AddListener(NextLevel);
            if(selectLevelButton!=null) selectLevelButton.onClick.AddListener(OpenLevelSelect);
            if(closeLevelSelectButton!=null) closeLevelSelectButton.onClick.AddListener(CloseLevelSelect);
            controller.Game.Events.LevelLoaded+=OnLevelLoaded;
            controller.Game.Events.LevelCompleted+=OnLevelCompleted;
            controller.Game.Events.LevelFailed+=OnLevelFailed;
            controller.Game.Events.LevelRestarted+=OnLevelRestarted;
            controller.Game.Events.GameStateChanged+=OnGameStateChanged;
            if(controller.Progress!=null) controller.Progress.ProgressChanged+=RefreshLevelSelect;
            HideNextLevel();
            CloseLevelSelect();
            SetControls(GameState.Playing);
            RefreshLevelSelect();
        }
        private void OnDisable()
        {
            if(controller!=null)
            {
                controller.Game.Events.LevelLoaded-=OnLevelLoaded;
                controller.Game.Events.LevelCompleted-=OnLevelCompleted;
                controller.Game.Events.LevelFailed-=OnLevelFailed;
                controller.Game.Events.LevelRestarted-=OnLevelRestarted;
                controller.Game.Events.GameStateChanged-=OnGameStateChanged;
                if(controller.Progress!=null) controller.Progress.ProgressChanged-=RefreshLevelSelect;
            }
            if(restartButton!=null) restartButton.onClick.RemoveListener(Restart);
            if(hintButton!=null) hintButton.onClick.RemoveListener(RequestHint);
            if(previousLevelButton!=null) previousLevelButton.onClick.RemoveListener(PreviousLevel);
            if(nextLevelButton!=null) nextLevelButton.onClick.RemoveListener(NextLevel);
            if(selectLevelButton!=null) selectLevelButton.onClick.RemoveListener(OpenLevelSelect);
            if(closeLevelSelectButton!=null) closeLevelSelectButton.onClick.RemoveListener(CloseLevelSelect);
            CloseLevelSelect();
        }
        private void OnLevelLoaded(LevelRuntime value)
        {
            currentLevelId=value.LevelId; completedLevelId=null;
            CloseLevelSelect(); HideNextLevel(); SetControls(value.Status); RefreshLevelSelect();
        }
        private void OnLevelCompleted(LevelRuntime value)
        {
            completedLevelId=value.LevelId;
            SetControls(GameState.Won);
        }
        private void OnLevelFailed(LevelRuntime value) { completedLevelId=null; SetControls(GameState.Lost); }
        private void OnLevelRestarted(LevelRuntime value) { completedLevelId=null; CloseLevelSelect(); SetControls(value.Status); }
        private void OnGameStateChanged(GameStateEvent value) { if(value.Current!=GameState.Won) SetControls(value.Current); }
        private void SetControls(GameState state)
        {
            bool playing=state==GameState.Playing;
            bool terminal=state==GameState.Won || state==GameState.Lost;
            var demo = controller.Chapter != null;
            if(navigationButtonsRoot!=null) navigationButtonsRoot.gameObject.SetActive(true);
            if(previousLevelButton!=null) previousLevelButton.gameObject.SetActive(!demo && playing && CatalogIndex(currentLevelId)>0);
            if(restartButton!=null) restartButton.gameObject.SetActive(playing || terminal);
            if(hintButton!=null) hintButton.gameObject.SetActive(playing);
            if(selectLevelButton!=null) selectLevelButton.gameObject.SetActive(!demo && playing);
            if(nextLevelButton!=null) nextLevelButton.gameObject.SetActive(!demo && state==GameState.Won && controller.CanLoadNextLevel(controller.State.LevelId));
        }
        private void HideNextLevel() { if(nextLevelButton!=null) nextLevelButton.gameObject.SetActive(false); }
        private int CatalogIndex(string id)
        {
            var levels=controller.Catalog==null ? null : controller.Catalog.levels;
            if(levels==null) return -1;
            for(int i=0;i<levels.Length;i++) if(levels[i]!=null && levels[i].levelId==id) return i;
            return -1;
        }
        private void RebuildLevelSelect(LevelDefinition[] levels)
        {
            foreach (var item in levelItems)
            {
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    Destroy(item.gameObject);
                }
            }

            displayedLevels = levels;
            levelItems = new LevelSelectItemView[levels.Length];
            for (var index = 0; index < levels.Length; index++)
            {
                if (levels[index] == null)
                {
                    continue;
                }

                var item = Instantiate(levelSelectItemPrefab, levelSelectRoot);
                GameplayLayout.StyleLevelItem(item);
                levelItems[index] = item;
            }
        }

        private void RefreshLevelSelect()
        {
            if (levelSelectRoot == null || levelSelectItemPrefab == null)
            {
                return;
            }

            var catalog = controller.Catalog;
            if (catalog == null || catalog.chapters.Length > 0)
            {
                return;
            }

            var levels = catalog.levels ?? System.Array.Empty<LevelDefinition>();
            if (displayedLevels != levels)
            {
                RebuildLevelSelect(levels);
            }

            for (var index = 0; index < levels.Length; index++)
            {
                if (levelItems[index] != null && levels[index] != null)
                {
                    ConfigureItem(levelItems[index], levels[index], index);
                }
            }
        }

        private void ConfigureItem(LevelSelectItemView item, LevelDefinition definition, int index)
        {
            bool completed = controller.Progress != null && controller.Progress.IsCompleted(index);
            bool unlocked = controller.Progress == null ? index == 0 : controller.Progress.IsUnlocked(index);
            string status = completed ? Strings.Get("completed") : unlocked ? Strings.Get("incomplete") : Strings.Get("locked");
            var title = Strings.DemoTitle(definition.levelId, definition.displayName);
            item.Configure(title, status, unlocked, () => controller.LoadLevel(definition.levelId));
        }

        private void Restart() { controller.Restart(); }
        private void RequestHint() => controller.Game.UseHint();
        private void PreviousLevel()
        { if(!string.IsNullOrEmpty(currentLevelId)) controller.LoadPreviousLevel(currentLevelId); }
        private void NextLevel()
        { if(!string.IsNullOrEmpty(completedLevelId)) controller.LoadNextLevel(completedLevelId); }
        private void OpenLevelSelect()
        {
            if(controller.State==null || controller.State.Status!=GameState.Playing || levelSelectPanel==null) return;
            controller.CancelPointer();
            if (!levelSelectPanel.activeSelf)
            {
                levelSelectPanel.SetActive(true);
                GameAudio.Instance?.Play(AudioEvents.U_popup_open);
                panelAudible = GameAudio.Instance;
                if (panelAudible) GameAudio.Instance.PopupChanged(true, true);
            }
            if(navigationButtonsRoot!=null) navigationButtonsRoot.gameObject.SetActive(false);
        }
        private void CloseLevelSelect()
        {
            if (levelSelectPanel && levelSelectPanel.activeSelf)
            {
                levelSelectPanel.SetActive(false);
                if (panelAudible) GameAudio.Instance?.PopupChanged(false, true);
                panelAudible = false;
            }
            if(navigationButtonsRoot!=null) navigationButtonsRoot.gameObject.SetActive(true);
        }
    }
}

using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace TreeMates
{
    [InitializeOnLoad]
    internal static class ResultsArtPreview
    {
        private const string Key="TreeMates.ResultsArtPreview.Running";
        private static int stage=-1;
        private static double next;
        private static Action pending;
        private static string Output => Path.GetFullPath("Temp/ResultArtPreviews");
        static ResultsArtPreview()
        {
            if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredEditMode)
                { SessionState.SetBool(Key,false); EditorApplication.update-=Tick; }
            };
        }
        [MenuItem("TreeMates/Art/Capture and check win-lose screens")]
        private static void Begin()
        {
            if(EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode before checking result screens."); return; }
            Directory.CreateDirectory(Output); stage=-1; next=0; pending=null;
            SessionState.SetBool(Key,true); EditorApplication.update-=Tick; EditorApplication.update+=Tick;
            EditorApplication.isPlaying=true;
        }
        private static void Tick()
        {
            if(!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup<next) return;
            try
            {
                if(pending!=null) { var action=pending; pending=null; action(); Wait(); return; }
                switch(stage)
                {
                    case -1:
                        if(Resources.LoadAll<Sprite>("TreeMatesGameArt/Results").Length!=32) throw new InvalidOperationException("Not all 32 result sprites were imported.");
                        Show(0,true); stage=0; break;
                    case 0:
                        Verify(true,true); Capture("01_WIN"); pending=()=>Click("ResultNextButton"); stage=1; break;
                    case 1:
                        VerifyGameplay("level-02"); Show(1,false); stage=2; break;
                    case 2:
                        Verify(false,false); Capture("02_LOSE"); pending=()=>Click("ReplayButton"); stage=3; break;
                    case 3:
                        VerifyGameplay("level-02"); Show(9,true); stage=4; break;
                    case 4:
                        Verify(true,false); Capture("03_WIN_FinalLevel"); pending=()=>Click("ResultHomeButton"); stage=5; break;
                    default:
                        if(SceneManager.GetActiveScene().name!=GameSession.StartScene) throw new InvalidOperationException("Home did not open StartMenu.");
                        Debug.Log("[TreeMates][ResultsPreview] PASS: Win, Lose, live result values, Next, Replay, Home and no Next on final level. "+Output);
                        Finish(); return;
                }
                Wait();
            }
            catch(Exception exception) { Debug.LogException(exception); Finish(); }
        }
        private static void Show(int index,bool win)
        {
            var catalog=AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/TreeMates/ScriptableObjects/Levels/LevelCatalog.asset");
            var game=new GameManager(); game.LoadLevel(catalog.levels[index]);
            if(win)
            {
                foreach(var placement in game.Current.Definition.referenceSolution)
                {
                    int plant=-1,slot=-1;
                    for(int p=0;p<game.Current.PlantCount;p++) if(game.Current.PlantIdAt(p)==placement.plantId) plant=p;
                    for(int s=0;s<game.Current.SlotCount;s++) if(game.Current.SlotIdAt(s)==placement.slotId) slot=s;
                    if(!game.TryPlace(plant,slot)) throw new InvalidOperationException("Reference placement rejected.");
                }
            }
            else
            {
                // Every placement costs a move (GDD 2.4); alternate pots to spend the full move budget.
                for(int move=0;move<game.Current.MoveLimit;move++)
                    if(!game.TryPlace(2,move%2==0 ? 0 : 2)) throw new InvalidOperationException("Loss placement rejected.");
            }
            if(game.Current.Status!=(win ? GameState.Won : GameState.Lost)) throw new InvalidOperationException("Unexpected model outcome.");
            GameSession.CaptureResult(game.Current); SceneManager.LoadScene(GameSession.ResultsScene);
        }
        private static GameObject Element(string name)
        { return GameplayLayout.Element(UnityEngine.Object.FindObjectOfType<Canvas>().transform,name); }
        private static void Click(string name) { Element(name).GetComponent<Button>().onClick.Invoke(); }
        private static void Verify(bool win,bool hasNext)
        {
            if(SceneManager.GetActiveScene().name!=GameSession.ResultsScene) throw new InvalidOperationException("Results scene did not load.");
            var result=GameSession.Result;
            if((result.State==GameState.Won)!=win || Element("ResultNextButton").activeSelf!=hasNext) throw new InvalidOperationException("Incorrect result navigation.");
            if(Element("ResultMovesValue").GetComponent<TMP_Text>().text!=result.MovesUsed+" / "+result.MoveLimit
                || Element("ResultGoalsValue").GetComponent<TMP_Text>().text!=result.ConditionsCompleted+" / "+result.TotalConditions
                || Element("ResultLevelName").GetComponent<TMP_Text>().text!=result.DisplayName)
                throw new InvalidOperationException("Visible results do not match the snapshot.");
            string expected=win ? "BG_WIN" : "BG_LOSE";
            if(Element("ResultsArtBackground").GetComponent<Image>().sprite.name!=expected) throw new InvalidOperationException("Wrong result background.");
            Debug.Log("[TreeMates][ResultsPreview] "+(win ? "WIN" : "LOSE")+" "+result.LevelId+" moves="+result.MovesUsed+"/"+result.MoveLimit+" goals="+result.ConditionsCompleted+"/"+result.TotalConditions+" next="+hasNext);
        }
        private static void VerifyGameplay(string id)
        {
            var controller=UnityEngine.Object.FindObjectOfType<GameplayController>();
            if(!controller || controller.State.LevelId!=id || controller.State.MovesUsed!=0 || controller.State.Status!=GameState.Playing)
                throw new InvalidOperationException("Result button did not load the expected fresh level.");
        }
        private static void Capture(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output,name+".png")); }
        private static void Wait() { next=EditorApplication.timeSinceStartup+2; }
        private static void Finish() { SessionState.SetBool(Key,false); EditorApplication.update-=Tick; EditorApplication.isPlaying=false; }
    }
}

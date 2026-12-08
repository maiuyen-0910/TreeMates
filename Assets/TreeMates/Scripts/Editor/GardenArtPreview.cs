using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
namespace TreeMates
{
    [InitializeOnLoad]
    internal static class GardenArtPreview
    {
        private const string Key="TreeMates.ArtPreview.Running";
        private static int stage=-1;
        private static double next;
        private static Action pending;
        private static string Output => Path.GetFullPath("Temp/ArtPreviews");
        static GardenArtPreview()
        {
            if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
        }
        [MenuItem("TreeMates/Art/Capture reference layouts")]
        private static void Begin()
        {
            if(EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode before capturing reference layouts."); return; }
            Directory.CreateDirectory(Output); stage=-1; next=0; pending=null;
            SessionState.SetBool(Key,true); EditorApplication.update-=Tick; EditorApplication.update+=Tick;
            EditorApplication.isPlaying=true;
        }
        private static void Tick()
        {
            if(!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup<next) return;
            try
            {
                if(pending!=null) { var action=pending; pending=null; action(); next=EditorApplication.timeSinceStartup+2; return; }
                if(stage==-1) { SceneManager.LoadScene(GameSession.StartScene); stage=0; next=EditorApplication.timeSinceStartup+2; return; }
                if(stage==0)
                {
                    Capture("00_StartMenu");
                    pending=()=>
                    {
                        Click("SettingsButton");
                        var canvas=UnityEngine.Object.FindObjectOfType<Canvas>();
                        if(!GameplayLayout.Element(canvas.transform,"AudioSettingsPanel").activeSelf) throw new InvalidOperationException("Settings did not open.");
                        Click("CloseSettingsButton");
                        SceneManager.LoadScene(GameSession.GameplayScene);
                    };
                    stage=1;
                }
                else if(stage<=5)
                {
                    var controller=UnityEngine.Object.FindObjectOfType<GameplayController>();
                    if(!controller || controller.State==null) throw new InvalidOperationException("Gameplay did not initialize.");
                    int expected=controller.State.PlantCount;
                    if(controller.State.SlotCount!=expected || UnityEngine.Object.FindObjectsOfType<SlotRuntime>().Length!=expected)
                        throw new InvalidOperationException("Surplus or missing pots in "+controller.State.LevelId);
                    var hud=GameplayLayout.Element(UnityEngine.Object.FindObjectOfType<Canvas>().transform,"GoalsSummary").GetComponent<TMPro.TMP_Text>();
                    if(hud.text!="Goals 0/"+expected) throw new InvalidOperationException("Incorrect goals counter.");
                    Debug.Log("[TreeMates][ArtPreview] "+controller.State.LevelId+" plants=pots=goals="+expected);
                    Capture("0"+stage+"_Level"+stage);
                    if(stage<5) { int levelIndex=stage; pending=()=>controller.LoadLevel(levelIndex); }
                    else
                    {
                        pending=()=>
                        {
                            string slotId=controller.State.Definition.referenceSolution[0].slotId;
                            var plant=Array.Find(UnityEngine.Object.FindObjectsOfType<PlantRuntime>(),p=>p.Index==0);
                            var slot=Array.Find(UnityEngine.Object.FindObjectsOfType<SlotRuntime>(),s=>s.Definition.slotId==slotId);
                            var pointer=new PointerEventData(EventSystem.current) { position=controller.WorldCamera.WorldToScreenPoint(plant.transform.position) };
                            var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer,hits);
                            if(hits.Count==0 || hits[0].gameObject.GetComponentInParent<PlantRuntime>()!=plant)
                                throw new InvalidOperationException("Flower is blocked from pointer input.");
                            var drag=plant.GetComponent<PlantDragController>(); drag.OnPointerDown(pointer);
                            pointer.position=controller.WorldCamera.WorldToScreenPoint(slot.transform.position);
                            drag.OnDrag(pointer); drag.OnPointerUp(pointer);
                            if(plant.CurrentSlot!=slot) throw new InvalidOperationException("Pointer drop did not seat the flower.");
                        };
                    }
                    stage++;
                }
                else if(stage==6)
                {
                    var canvas=UnityEngine.Object.FindObjectOfType<Canvas>();
                    var runtime = UnityEngine.Object.FindObjectOfType<GameplayController>().State;
                    var completed = 0;
                    for (var plant = 0; plant < runtime.PlantCount; plant++)
                    {
                        if (runtime.ConditionOf(plant))
                        {
                            completed++;
                        }
                    }

                    var goals = GameplayLayout.Element(canvas.transform, "GoalsSummary").GetComponent<TMPro.TMP_Text>();
                    if (runtime.PositionOf(0) < 0 || goals.text != $"Goals {completed}/{runtime.PlantCount}")
                        throw new InvalidOperationException("Placement did not update visible goals.");
                    Capture("06_PlantedFlower"); pending=VerifyActions; stage++;
                }
                else { Finish(); Debug.Log("[TreeMates][ArtPreview] Completed: "+Output); return; }
                next=EditorApplication.timeSinceStartup+2;
            }
            catch(Exception error) { Debug.LogException(error); Finish(); }
        }
        private static void Capture(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Output,name+".png")); }
        private static void Click(string name)
        {
            var canvas=UnityEngine.Object.FindObjectOfType<Canvas>();
            GameplayLayout.Element(canvas.transform,name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        }
        private static void VerifyActions()
        {
            var controller = UnityEngine.Object.FindObjectOfType<GameplayController>();
            var previousMoves = controller.State.MovesUsed;
            Click("RestartButton");
            if (controller.State.PositionOf(0) >= 0 || controller.State.MovesUsed != previousMoves)
            {
                throw new InvalidOperationException("Reset did not clear the board while retaining spent moves.");
            }
            Click("HintButton");
            var canvas=UnityEngine.Object.FindObjectOfType<Canvas>();
            if(string.IsNullOrEmpty(GameplayLayout.Element(canvas.transform,"HintMessage").GetComponent<TMPro.TMP_Text>().text))
                throw new InvalidOperationException("Hint button did not show a hint.");
            Click("SelectLevelButton");
            if(!GameplayLayout.Element(canvas.transform,"LevelSelectPanel").activeSelf) throw new InvalidOperationException("Level chooser did not open.");
            Click("CloseLevelSelectButton");
            if(GameplayLayout.Element(canvas.transform,"LevelSelectPanel").activeSelf) throw new InvalidOperationException("Level chooser did not close.");
            Debug.Log("[TreeMates][ArtPreview] Settings, placement, visible goals, restart, hint and level chooser passed.");
        }
        private static void Finish()
        { SessionState.SetBool(Key,false); EditorApplication.update-=Tick; EditorApplication.isPlaying=false; }
    }
}

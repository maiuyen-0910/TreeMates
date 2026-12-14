using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace TreeMates
{
    public static class ProjectSetup
    {
        private const string Root = "Assets/TreeMates/";
        private static TMP_FontAsset font;
        [MenuItem("TreeMates/Generate starter content (replaces starter scenes)")]
        public static void Generate()
        {
            if (Application.unityVersion != "2022.3.62f3") throw new InvalidOperationException("Use Unity 2022.3.62f3.");
            if (!Directory.Exists("Assets/TextMesh Pro/Resources"))
            {
                string package = Path.Combine(UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.textmeshpro").resolvedPath, "Package Resources/TMP Essential Resources.unitypackage");
                AssetDatabase.ImportPackage(package, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) throw new InvalidOperationException("TMP Essential Resources font is missing.");
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            playerSettings.FindProperty("activeInputHandler").intValue = 1;
            playerSettings.ApplyModifiedPropertiesWithoutUndo();
            InputSetup.Generate();
            CreateArt();
            PlantView plantPrefab = CreatePlantPrefab();
            SlotView slotPrefab = CreateSlotPrefab();
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(Root+"ScriptableObjects/Levels/LevelCatalog.asset");
            if (catalog == null) catalog = CatalogSetup.Generate();
            foreach (var entry in catalog.levels) foreach (var plant in entry.plants)
            {
                if (plant.sprite == null || AssetDatabase.GetAssetPath(plant.sprite) == Root+"Art/Placeholder.png")
                { plant.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"Art/PlantPlaceholder.png"); EditorUtility.SetDirty(plant); }
            }
            LevelDefinition level = catalog.levels[0];
            CreateGameplay(level, plantPrefab, slotPrefab);
            CreateStartScreen();
            CreateResultsScreen(catalog);
            var bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Bootstrap", typeof(Bootstrap));
            EditorSceneManager.SaveScene(bootstrap, Root + "Scenes/Bootstrap.unity");
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(Root+"Scenes/Bootstrap.unity",true),
                new EditorBuildSettingsScene(Root+"Scenes/StartMenu.unity",true),
                new EditorBuildSettingsScene(Root+"Scenes/ChapterSelect.unity",true),
                new EditorBuildSettingsScene(Root+"Scenes/Gameplay.unity",true),
                new EditorBuildSettingsScene(Root+"Scenes/Results.unity",true) };
            AssetDatabase.SaveAssets();
            Debug.Log("TREEMATES_SETUP_OK: scenes, prefabs, TMP essentials and Input System ready.");
        }
        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        private static void CreateArt()
        {
            string path = Root + "Art/Placeholder.png";
            if (File.Exists(path)) return;
            var texture = new Texture2D(64,64);
            var pixels = new Color[64*64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 64; importer.SaveAndReimport();
        }
        private static GameObject Panel(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.sizeDelta = size; rect.anchoredPosition = position;
            go.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/Placeholder.png");
            go.GetComponent<Image>().color = color;
            return go;
        }
        private static TextMeshProUGUI Text(string name, Transform parent, string value, Vector2 size, Vector2 position, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.sizeDelta = size; rect.anchoredPosition = position;
            var text = go.GetComponent<TextMeshProUGUI>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = new Color(.12f,.2f,.18f); text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            return text;
        }
        private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target); serialized.FindProperty(name).objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Sprite Placeholder(string name, bool plant)
        {
            string path=Root+"Art/"+name+".png";
            if(!File.Exists(path))
            {
                var texture=new Texture2D(128,128);
                for(int y=0;y<128;y++) for(int x=0;x<128;x++)
                {
                    float px=(x-64)/64f, py=(y-64)/64f;
                    bool filled=plant ? (px*px/.55f + (py-.22f)*(py-.22f)/.42f < 1 || (Mathf.Abs(px)<.10f && py>-.8f && py<.2f))
                        : (py>-.7f && py<.6f && Mathf.Abs(px)<.65f+.18f*(py+.7f)) || (py>=.6f && py<.8f && Mathf.Abs(px)<.94f);
                    texture.SetPixel(x,y,filled ? Color.white : Color.clear);
                }
                texture.Apply(); File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite; importer.spritePixelsPerUnit=64; importer.alphaIsTransparency=true; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static Material SpriteMaterial()
        {
            string path=Root+"Materials/PlaceholderSprite.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material!=null) return material;
            material=new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(material,path); return material;
        }
        private static TextMeshPro WorldLabel(Transform parent, Vector2 position)
        {
            var go=new GameObject("Label",typeof(TextMeshPro)); go.transform.SetParent(parent,false);
            go.transform.localPosition=new Vector3(position.x,position.y,-.1f);
            var label=go.GetComponent<TextMeshPro>(); label.font=font; label.fontSize=3; label.alignment=TextAlignmentOptions.Center;
            label.color=new Color(.1f,.18f,.12f); label.rectTransform.sizeDelta=new Vector2(2,.7f);
            label.GetComponent<MeshRenderer>().sortingOrder=30; return label;
        }
        private static PlantView CreatePlantPrefab()
        {
            var go=new GameObject("Plant",typeof(SpriteRenderer),typeof(Rigidbody2D),typeof(BoxCollider2D),typeof(PlantView),typeof(PlantRuntime),typeof(PlantDragController));
            go.layer=LayerMask.NameToLayer("Plant");
            var renderer=go.GetComponent<SpriteRenderer>(); renderer.sprite=Placeholder("PlantPlaceholder",true); renderer.sharedMaterial=SpriteMaterial(); renderer.sortingOrder=5; renderer.color=Color.green;
            var body=go.GetComponent<Rigidbody2D>(); body.bodyType=RigidbodyType2D.Kinematic; body.gravityScale=0; body.freezeRotation=true; body.useFullKinematicContacts=true;
            var collider=go.GetComponent<BoxCollider2D>(); collider.size=new Vector2(1.4f,1.5f);
            var label=WorldLabel(go.transform,new Vector2(0,.15f)); label.text="Plant";
            var view=go.GetComponent<PlantView>(); Set(view,"spriteRenderer",renderer); Set(view,"label",label);
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,Root+"Prefabs/Plants/Plant.prefab");
            UnityEngine.Object.DestroyImmediate(go); return prefab.GetComponent<PlantView>();
        }
        private static SlotView CreateSlotPrefab()
        {
            var go=new GameObject("GardenSlot",typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(SlotView),typeof(SlotRuntime),typeof(SlotTrigger));
            go.layer=LayerMask.NameToLayer("Slot");
            var renderer=go.GetComponent<SpriteRenderer>(); renderer.sprite=Placeholder("GardenSlotPlaceholder",false); renderer.sharedMaterial=SpriteMaterial(); renderer.sortingOrder=0; renderer.color=new Color(.78f,.52f,.26f);
            var collider=go.GetComponent<BoxCollider2D>(); collider.isTrigger=true; collider.size=new Vector2(2,1.7f);
            var label=WorldLabel(go.transform,new Vector2(0,-.8f)); label.text="GardenSlot";
            var view=go.GetComponent<SlotView>(); Set(view,"spriteRenderer",renderer); Set(view,"label",label);
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,Root+"Prefabs/Slots/GardenSlot.prefab");
            UnityEngine.Object.DestroyImmediate(go); AssetDatabase.DeleteAsset(Root+"Prefabs/Slots/Pot.prefab"); return prefab.GetComponent<SlotView>();
        }
        private static void CreateGameplay(LevelDefinition level, PlantView plant, SlotView slot)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0,0,-10);
            camera.AddComponent<Physics2DRaycaster>().eventMask=LayerMask.GetMask("Plant");
            camera.GetComponent<Camera>().orthographic=true; camera.GetComponent<Camera>().orthographicSize=6; camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(.91f,.95f,.88f);
            var canvas = new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.layer=LayerMask.NameToLayer("UI");
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(900,1200); scaler.matchWidthOrHeight=.5f;
            var board = new GameObject("BoardRoot"); board.layer=LayerMask.NameToLayer("Board");
            board.transform.position=new Vector3(0,-.9f,0);
            var waiting = new GameObject("WaitingArea"); waiting.layer=LayerMask.NameToLayer("Board");
            Text("Title",canvas.transform,"TreeMates",new Vector2(850,60),new Vector2(0,525),42);
            var levelName=Text("LevelName",canvas.transform,"Level",new Vector2(850,48),new Vector2(0,475),30);
            var movesUsed=Text("MovesUsed",canvas.transform,"Moves Used: 0",new Vector2(400,42),new Vector2(-210,420),24);
            var moveLimit=Text("MoveLimit",canvas.transform,"Move Limit: 0",new Vector2(400,42),new Vector2(210,420),24);
            var conditionsCompleted=Text("ConditionsCompleted",canvas.transform,"Conditions Completed: 0",new Vector2(420,42),new Vector2(-210,370),23);
            var totalConditions=Text("TotalConditions",canvas.transform,"Total Conditions: 0",new Vector2(420,42),new Vector2(210,370),23);
            var gameState=Text("GameState",canvas.transform,"GameState: Playing",new Vector2(850,42),new Vector2(0,320),24);
            var hintMessage=Text("HintMessage",canvas.transform,"",new Vector2(850,45),new Vector2(0,275),20);
            Text("WaitingLabel",canvas.transform,"WAITING AREA",new Vector2(800,36),new Vector2(0,-95),21);
            var footer=new GameObject("NavigationButtons",typeof(RectTransform)); footer.transform.SetParent(canvas.transform,false);
            ((RectTransform)footer.transform).sizeDelta=new Vector2(860,80);
            ((RectTransform)footer.transform).anchoredPosition=new Vector2(0,-520);
            GameObject MakeFooterButton(string name,string title,int x,Color color,int fontSize=20)
            {
                var item=Panel(name,footer.transform,new Vector2(150,70),new Vector2(x,0),color);
                Text("Label",item.transform,title,new Vector2(142,62),Vector2.zero,fontSize);
                var button=item.AddComponent<Button>(); button.targetGraphic=item.GetComponent<Image>();
                return item;
            }
            var previous=MakeFooterButton("PreviousLevelButton","Previous",-340,new Color(.72f,.80f,.88f));
            var restart = MakeFooterButton("RestartButton","Restart",-170,new Color(.71f,.84f,.65f),21);
            var restartButton = restart.GetComponent<Button>(); restartButton.targetGraphic=restart.GetComponent<Image>();
            var hint = MakeFooterButton("HintButton","Hint",0,new Color(.88f,.83f,.59f),21);
            var hintButton=hint.GetComponent<Button>(); hintButton.targetGraphic=hint.GetComponent<Image>();
            var select=MakeFooterButton("SelectLevelButton","Levels",170,new Color(.80f,.83f,.72f),21);
            var selectButton=select.GetComponent<Button>();
            var next=MakeFooterButton("NextLevelButton","Next Level",340,new Color(.61f,.82f,.68f),19);
            var nextButton=next.GetComponent<Button>(); next.SetActive(false);
            var previousButton=previous.GetComponent<Button>(); previous.SetActive(false);
            var levelSelectPanel=Panel("LevelSelectPanel",canvas.transform,new Vector2(780,420),Vector2.zero,new Color(.91f,.96f,.86f,.99f));
            Text("LevelSelectTitle",levelSelectPanel.transform,"CHOOSE A LEVEL",new Vector2(660,55),new Vector2(-15,155),30);
            var closePanel=Panel("CloseLevelSelectButton",levelSelectPanel.transform,new Vector2(54,54),new Vector2(340,158),new Color(.88f,.74f,.68f));
            Text("Label",closePanel.transform,"×",new Vector2(50,50),Vector2.zero,28);
            var closeLevelSelectButton=closePanel.AddComponent<Button>(); closeLevelSelectButton.targetGraphic=closePanel.GetComponent<Image>();
            var levelSelectRoot=new GameObject("LevelSelect",typeof(RectTransform),typeof(HorizontalLayoutGroup)); levelSelectRoot.transform.SetParent(levelSelectPanel.transform,false);
            var selectRect=(RectTransform)levelSelectRoot.transform; selectRect.sizeDelta=new Vector2(760,90); selectRect.anchoredPosition=new Vector2(0,5);
            var layout=levelSelectRoot.GetComponent<HorizontalLayoutGroup>(); layout.spacing=6; layout.childAlignment=TextAnchor.MiddleCenter; layout.childForceExpandWidth=false; layout.childForceExpandHeight=true; layout.childControlWidth=true; layout.childControlHeight=true;
            var levelSelectItem=CreateLevelSelectItemPrefab();
            levelSelectPanel.SetActive(false);
            var victory=Panel("VictoryPanel",canvas.transform,new Vector2(650,260),Vector2.zero,new Color(.88f,.95f,.76f,.97f));
            var victoryMessage=Text("VictoryMessage",victory.transform,"Garden complete!",new Vector2(620,230),Vector2.zero,40);
            var defeat=Panel("DefeatPanel",canvas.transform,new Vector2(650,260),Vector2.zero,new Color(.96f,.79f,.72f,.97f));
            var defeatMessage=Text("DefeatMessage",defeat.transform,"No moves left. Try again!",new Vector2(620,230),Vector2.zero,38);
            victory.SetActive(false); defeat.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(restart,Root+"Prefabs/UI/RestartButton.prefab");
            var controller = new GameObject("GameManager",typeof(GameplayController),typeof(GameplayEventLogger),typeof(GameplaySceneFlow)).GetComponent<GameplayController>();
            var catalog=AssetDatabase.LoadAssetAtPath<LevelCatalog>(Root+"ScriptableObjects/Levels/LevelCatalog.asset");
            Set(controller,"worldCamera",camera.GetComponent<Camera>()); Set(controller,"level",level); Set(controller,"catalog",catalog); Set(controller,"boardRoot",board.transform); Set(controller,"waitingArea",waiting.transform); Set(controller,"plantPrefab",plant); Set(controller,"slotPrefab",slot);
            var controllerSettings = new SerializedObject(controller);
            controllerSettings.FindProperty("initialLevelId").stringValue = level.levelId;
            controllerSettings.ApplyModifiedPropertiesWithoutUndo();
            var logger=controller.GetComponent<GameplayEventLogger>(); Set(logger,"controller",controller);
            var counter=canvas.AddComponent<MoveCounterView>(); Set(counter,"controller",controller); Set(counter,"movesUsed",movesUsed); Set(counter,"moveLimit",moveLimit);
            var progress=canvas.AddComponent<ConditionProgressView>(); Set(progress,"controller",controller); Set(progress,"completed",conditionsCompleted); Set(progress,"total",totalConditions);
            var panels=canvas.AddComponent<WinLossPanel>(); Set(panels,"victoryPanel",victory); Set(panels,"defeatPanel",defeat); Set(panels,"victoryMessage",victoryMessage); Set(panels,"defeatMessage",defeatMessage);
            var stateView=canvas.AddComponent<GameStateView>(); Set(stateView,"controller",controller); Set(stateView,"gameState",gameState); Set(stateView,"winLossPanel",panels);
            var hud=canvas.AddComponent<HUDView>(); Set(hud,"controller",controller); Set(hud,"levelName",levelName); Set(hud,"hintMessage",hintMessage);
            var levelManager=new GameObject("LevelManager"); var navigation=levelManager.AddComponent<LevelNavigationUI>();
            Set(navigation,"controller",controller); Set(navigation,"restartButton",restartButton); Set(navigation,"hintButton",hintButton); Set(navigation,"previousLevelButton",previousButton); Set(navigation,"nextLevelButton",nextButton); Set(navigation,"selectLevelButton",selectButton); Set(navigation,"closeLevelSelectButton",closeLevelSelectButton); Set(navigation,"levelSelectPanel",levelSelectPanel); Set(navigation,"navigationButtonsRoot",footer.transform); Set(navigation,"levelSelectRoot",levelSelectRoot.transform); Set(navigation,"levelSelectItemPrefab",levelSelectItem);
            var events = new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var cancel=InputSetup.Configure(events.GetComponent<InputSystemUIInputModule>());
            var cancellation=events.AddComponent<InputCancellation>();
            Set(cancellation,"cancel",cancel); Set(cancellation,"resolver",controller.GetComponent<PlacementResolver>());
            foreach(var rect in canvas.GetComponentsInChildren<RectTransform>(true)) rect.gameObject.layer=LayerMask.NameToLayer("UI");
            GameplayLayout.Apply(canvas.GetComponent<Canvas>());
            var rounded=CreateRoundedUIAsset(GameplayLayout.Element(canvas.transform,"StatsCard").GetComponent<Image>().sprite);
            foreach(var image in canvas.GetComponentsInChildren<Image>(true))
                if(image.sprite!=null && (image.sprite.hideFlags & HideFlags.DontSave)!=0) image.sprite=rounded;
            EditorSceneManager.SaveScene(scene,Root+"Scenes/Gameplay.unity");
        }
        private static Sprite CreateRoundedUIAsset(Sprite source)
        {
            string path=Root+"Art/UIRounded.asset";
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path)) if(asset is Sprite existing) return existing;
            var texture=UnityEngine.Object.Instantiate(source.texture); texture.name="UI Rounded Corners"; texture.hideFlags=HideFlags.None;
            AssetDatabase.CreateAsset(texture,path);
            var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,source.border);
            sprite.name="UI Rounded"; AssetDatabase.AddObjectToAsset(sprite,texture); AssetDatabase.SaveAssets(); return sprite;
        }
        private static LevelSelectItemView CreateLevelSelectItemPrefab()
        {
            var item=Panel("LevelSelectItem",null,new Vector2(150,64),Vector2.zero,new Color(.82f,.88f,.76f));
            var text=Text("Label",item.transform,"Level\nIncomplete",new Vector2(144,58),Vector2.zero,18);
            var button=item.AddComponent<Button>(); button.targetGraphic=item.GetComponent<Image>();
            var view=item.AddComponent<LevelSelectItemView>(); Set(view,"button",button); Set(view,"label",text);
            var prefab=PrefabUtility.SaveAsPrefabAsset(item,Root+"Prefabs/UI/LevelSelectItem.prefab"); UnityEngine.Object.DestroyImmediate(item);
            return prefab.GetComponent<LevelSelectItemView>();
        }
        private static Canvas ScreenCanvas()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera));
            camera.tag = "MainCamera";
            camera.transform.position=new Vector3(0,0,-10); camera.GetComponent<Camera>().orthographic=true;
            camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor; camera.GetComponent<Camera>().backgroundColor=new Color(.91f,.95f,.88f);
            var root=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(900,1200); scaler.matchWidthOrHeight=.5f;
            var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)); InputSetup.Configure(events.GetComponent<InputSystemUIInputModule>());
            return canvas;
        }
        private static Button ScreenButton(string name,string caption,Transform parent,Vector2 position,Color color)
        {
            var go=Panel(name,parent,new Vector2(220,74),position,color);
            Text("Label",go.transform,caption,new Vector2(210,66),Vector2.zero,25);
            var button=go.AddComponent<Button>(); button.targetGraphic=go.GetComponent<Image>();
            var sizing=go.AddComponent<LayoutElement>(); sizing.preferredWidth=220; sizing.preferredHeight=74; return button;
        }
        private static void SaveScreen(Canvas canvas,string sceneName)
        {
            Sprite rounded=null; foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(Root+"Art/UIRounded.asset")) if(asset is Sprite sprite) { rounded=sprite; break; }
            foreach(var image in canvas.GetComponentsInChildren<Image>(true)) { image.sprite=rounded; image.type=Image.Type.Sliced; }
            foreach(var rect in canvas.GetComponentsInChildren<RectTransform>(true)) rect.gameObject.layer=LayerMask.NameToLayer("UI");
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Root+"Scenes/"+sceneName+".unity");
        }
        private static void CreateStartScreen()
        {
            var canvas=ScreenCanvas();
            Text("Title",canvas.transform,"TreeMates",new Vector2(800,100),new Vector2(0,350),64);
            Text("Subtitle",canvas.transform,"A little care. A greener garden.",new Vector2(800,60),new Vector2(0,265),28);
            var card=Panel("HowToPlay",canvas.transform,new Vector2(760,330),new Vector2(0,20),new Color(.97f,.98f,.94f));
            Text("Rules",card.transform,"Đặt cây vào chậu phù hợp với nhu cầu.\nĐặt từ khay vào chậu trống không tốn lượt.",new Vector2(690,280),Vector2.zero,27);
            var play=ScreenButton("PlayButton","Play",canvas.transform,new Vector2(-125,-270),new Color(.65f,.81f,.60f));
            var view=new GameObject("StartScreen",typeof(StartScreenUI)).GetComponent<StartScreenUI>(); Set(view,"playButton",play);
            Text("Footer",canvas.transform,"Five gardens to grow",new Vector2(780,50),new Vector2(0,-425),21);
            SaveScreen(canvas,GameSession.StartScene);
        }
        private static void CreateResultsScreen(LevelCatalog catalog)
        {
            var canvas=ScreenCanvas();
            Text("Brand",canvas.transform,"TREEMATES",new Vector2(800,45),new Vector2(0,475),23);
            var title=Text("ResultTitle",canvas.transform,"Garden complete!",new Vector2(820,80),new Vector2(0,365),48);
            var card=Panel("ResultCard",canvas.transform,new Vector2(760,440),new Vector2(0,60),new Color(.97f,.98f,.94f));
            var summary=Text("ResultSummary",card.transform,"",new Vector2(680,240),new Vector2(0,70),29);
            var message=Text("ResultMessage",card.transform,"",new Vector2(660,110),new Vector2(0,-130),24);
            var row=new GameObject("ResultActions",typeof(RectTransform),typeof(HorizontalLayoutGroup)); row.transform.SetParent(canvas.transform,false);
            ((RectTransform)row.transform).anchoredPosition=new Vector2(0,-290); ((RectTransform)row.transform).sizeDelta=new Vector2(780,80);
            var layout=row.GetComponent<HorizontalLayoutGroup>(); layout.spacing=18; layout.childAlignment=TextAnchor.MiddleCenter; layout.childControlHeight=true; layout.childControlWidth=true; layout.childForceExpandWidth=false; layout.childForceExpandHeight=false;
            var replay=ScreenButton("ReplayButton","Play again",row.transform,Vector2.zero,new Color(.78f,.85f,.72f));
            var next=ScreenButton("ResultNextButton","Next level",row.transform,Vector2.zero,new Color(.65f,.81f,.60f));
            var home=ScreenButton("ResultHomeButton","Home",row.transform,Vector2.zero,new Color(.86f,.86f,.75f));
            var view=new GameObject("ResultsScreen",typeof(ResultsScreenUI)).GetComponent<ResultsScreenUI>();
            Set(view,"catalog",catalog); Set(view,"title",title); Set(view,"summary",summary); Set(view,"message",message); Set(view,"replayButton",replay); Set(view,"nextButton",next); Set(view,"homeButton",home);
            SaveScreen(canvas,GameSession.ResultsScene);
        }
    }
}

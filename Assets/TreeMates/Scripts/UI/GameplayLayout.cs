using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public static class GameplayLayout
    {
        private static readonly Color Ink = PrototypeArt.Hex("5A3E2B");
        public static GameObject Element(Transform root,string name)
        {
            foreach(var child in root.GetComponentsInChildren<RectTransform>(true)) if(child.name==name) return child.gameObject;
            return null;
        }
        private static RectTransform Rect(Transform parent,string name)
        {
            var existing=Element(parent,name);
            if(existing!=null) return existing.GetComponent<RectTransform>();
            var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false); return go.GetComponent<RectTransform>();
        }
        private static void Place(RectTransform rect,Vector2 position,Vector2 size)
        { rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.pivot=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size; rect.localScale=Vector3.one; }
        private static Image Surface(RectTransform rect,Color color,bool blocks=false)
        {
            var image=rect.GetComponent<Image>(); if(!image) image=rect.gameObject.AddComponent<Image>();
            image.sprite = UiSkin.FrameSprite(color, 32);
            image.color = Color.white;
            image.type = Image.Type.Sliced;
            image.raycastTarget = blocks;
            return image;
        }
        private static void Label(Transform root,string name,Vector2 position,Vector2 size,int font)
        {
            var go=Element(root,name); if(go==null) return;
            Place(go.GetComponent<RectTransform>(),position,size);
            var text=go.GetComponent<TMP_Text>(); if(text!=null) { text.fontSize=font; text.fontStyle=FontStyles.Bold; text.color=Ink; text.alignment=TextAlignmentOptions.Center; text.raycastTarget=false; }
        }
        private static GameObject Button(Transform parent,string name,string title)
        {
            var rect=Rect(parent,name); Place(rect,Vector2.zero,new Vector2(155,66));
            var image=Surface(rect,new Color(.78f,.85f,.72f),true);
            var button=rect.GetComponent<Button>(); if(!button) button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            var label=Element(rect,"Label");
            if(label==null)
            {
                label=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI)); label.transform.SetParent(rect,false);
                var sample=parent.GetComponentInParent<Canvas>().GetComponentInChildren<TMP_Text>(true);
                label.GetComponent<TMP_Text>().font=sample.font;
            }
            label.GetComponent<TMP_Text>().text=title; Label(rect,"Label",Vector2.zero,new Vector2(142,68),36);
            var sizing=rect.GetComponent<LayoutElement>(); if(!sizing) sizing=rect.gameObject.AddComponent<LayoutElement>(); sizing.preferredWidth=146; sizing.preferredHeight=120; sizing.flexibleWidth=0;
            return rect.gameObject;
        }
        public static void Apply(Canvas canvas)
        {
            var root=canvas.transform;
            var obsolete=Element(root,"Instructions"); if(obsolete!=null) obsolete.SetActive(false);
            var stats=Element(root,"StatsCard"); if(stats) stats.SetActive(false);
            foreach(string hidden in new[]{"Title","MovesUsed","MoveLimit","ConditionsCompleted","TotalConditions","GameState"})
            { var go=Element(root,hidden); if(go) go.GetComponent<TMP_Text>().enabled=false; }
            var title = Element(root, "LevelName");
            Label(root, "LevelName", new Vector2(60, 625), new Vector2(770, 60), 48);
            if (title)
            {
                title.GetComponent<TMP_Text>().color = PrototypeArt.Hex("5A3E2B");
            }

            UiSkin.Frame(root, "ArtMovesCard", "Control/Moves", new Vector2(0, 550), new Vector2(490, 80), UiSkin.Cream, 40);
            TreeMatesArt.Text(root, "MovesSummary", Strings.Get("movesRemainingLabel"), new Vector2(0, 550), new Vector2(450, 70), 44);
            var home = Button(root, "HomeButton", Strings.Get("menu"));
            Place(home.GetComponent<RectTransform>(), new Vector2(-425, 608), new Vector2(124, 124));
            Label(home.transform, "Label", Vector2.zero, new Vector2(110, 70), 32);
            var waiting = Element(root, "WaitingLabel");
            if (waiting)
            {
                waiting.SetActive(false);
            }

            var hint = Element(root, "HintMessage");
            if (hint)
            {
                hint.GetComponent<TMP_Text>().enabled = false;
            }

            var footer = Rect(root, "NavigationButtons");
            Place(footer, new Vector2(0, -600), new Vector2(985, 132));
            var names = new[] { "PreviousLevelButton", "RestartButton", "HintButton", "AddMovesButton", "SelectLevelButton", "NextLevelButton" };
            var titles = new[]
            {
                Strings.Get("previousLevel"), Strings.Get("reset"), Strings.Get("hint"),
                Strings.Get("addMoves"), Strings.Get("chooseLevel"), Strings.Get("next")
            };
            for (var i = 0; i < names.Length; i++)
            {
                var item = Element(root, names[i]);
                if (item)
                {
                    item.transform.SetParent(footer, false);
                }

                var control = Button(footer, names[i], titles[i]);
                UiSkin.StyleFrame(control.GetComponent<Image>(), i == 2 ? "Button/Secondary" : "Button/Primary",
                    i == 2 ? UiSkin.Cream : UiSkin.Green, 40);
            }

            var actions = footer.GetComponent<HorizontalLayoutGroup>();
            if (!actions)
            {
                actions = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            actions.spacing = 13f;
            actions.childAlignment = TextAnchor.MiddleCenter;
            actions.childControlWidth = true;
            actions.childControlHeight = true;
            actions.childForceExpandWidth = false;
            actions.childForceExpandHeight = false;
            var modal=Rect(root,"LevelSelectPanel"); modal.anchorMin=Vector2.zero; modal.anchorMax=Vector2.one; modal.offsetMin=modal.offsetMax=Vector2.zero;
            var backdrop=modal.GetComponent<Image>(); if(!backdrop) backdrop=modal.gameObject.AddComponent<Image>(); backdrop.sprite=null; backdrop.color=new Color(.06f,.14f,.10f,.62f); backdrop.raycastTarget=true;
            var card = Rect(modal, "LevelSelectCard");
            Place(card, Vector2.zero, new Vector2(760, 1150));
            UiSkin.StyleFrame(Surface(card, UiSkin.Cream, true), "Popup/Frame", UiSkin.Cream, 48);
            foreach(string name in new[]{"LevelSelectTitle","CloseLevelSelectButton","LevelSelect"}) { var child=Element(root,name); if(child!=null) child.transform.SetParent(card,false); }
            Label(card,"LevelSelectTitle",new Vector2(-25,520),new Vector2(610,50),30);
            var close = Button(card, "CloseLevelSelectButton", Strings.Get("closeIcon"));
            Place(close.GetComponent<RectTransform>(), new Vector2(310, 515), new Vector2(100, 100));
            Label(close.transform,"Label",Vector2.zero,new Vector2(50,50),28);
            var selectTitle = Element(card, "LevelSelectTitle");
            if (selectTitle)
            {
                selectTitle.GetComponent<TMP_Text>().text = Strings.Get("chooseLevel");
            }

            var list=Rect(card,"LevelSelect"); Place(list,new Vector2(0,-30),new Vector2(650,950));
            var old=list.GetComponent<HorizontalLayoutGroup>(); if(old!=null) Object.DestroyImmediate(old);
            var vertical=list.GetComponent<VerticalLayoutGroup>(); if(!vertical) vertical=list.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.spacing=12; vertical.childControlWidth=true; vertical.childControlHeight=true; vertical.childForceExpandWidth=true; vertical.childForceExpandHeight=false;
            modal.SetAsLastSibling(); modal.gameObject.SetActive(false);
            foreach(var rect in root.GetComponentsInChildren<RectTransform>(true)) rect.gameObject.layer=LayerMask.NameToLayer("UI");
            TreeMatesArt.ConfigurePortrait(canvas);
            var hud=canvas.GetComponent<GardenHUD>(); if(!hud) hud=canvas.gameObject.AddComponent<GardenHUD>();
            hud.Bind(Object.FindObjectOfType<GameplayController>());
            if(!canvas.GetComponent<GardenScreenFit>()) canvas.gameObject.AddComponent<GardenScreenFit>();
        }
        public static void StyleLevelItem(LevelSelectItemView item)
        {
            var rect = item.GetComponent<RectTransform>();
            var image = Surface(rect, UiSkin.Green, true);
            UiSkin.StyleFrame(image, "Button/Primary", UiSkin.Green, 40);
            var sizing=item.GetComponent<LayoutElement>(); if(!sizing) sizing=item.gameObject.AddComponent<LayoutElement>(); sizing.preferredHeight=80;
            var text=item.GetComponentInChildren<TMP_Text>(true); text.fontSize=34; text.color=Ink;
            var label=text.rectTransform; label.anchorMin=Vector2.zero; label.anchorMax=Vector2.one; label.offsetMin=new Vector2(16,6); label.offsetMax=new Vector2(-16,-6);
        }
    }
}




using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace TreeMates
{
    public static class TreeMatesArt
    {
        private static readonly Dictionary<string,Sprite> Cache=new Dictionary<string,Sprite>();
        public static readonly Color Ink=new Color(.015f,.14f,.065f);
        public static Sprite Load(string path)
        {
            if(string.IsNullOrEmpty(path)) return null;
            path=path.Replace("Hoa/Hoa_","Flowers/Flower_").Replace("BieuCam/BieuCam_Vui","Faces/Face_Happy").Replace("BieuCam/BieuCam_Buon","Faces/Face_Sad");
            if(path=="Backround") path="Backgrounds/BG_Garden";
            if(path=="Chau/Chau_Nang") path="Pots/Pot_Sun";
            if(path=="Chau/Chau_BongRam") path="Pots/Pot_Shade";
            if(!Cache.TryGetValue(path,out var sprite) || !sprite)
            { sprite=Resources.Load<Sprite>("TreeMatesGameArt/"+path); if(sprite) Cache[path]=sprite; }
            return sprite;
        }
        /// <summary>Locates a replacement sprite for the campaign UI.</summary>
        public static Sprite LoadCampaignSprite(string key) => Load("Campaign/" + key);

        public static void ConfigurePortrait(Canvas canvas)
        {
            var scaler=canvas.GetComponent<CanvasScaler>(); if(!scaler) scaler=canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1080,1440);
            scaler.matchWidthOrHeight=(float)Screen.width/Mathf.Max(1,Screen.height)>=.75f ? 1f : 0f;
        }
        public static void Place(RectTransform rect,Vector2 position,Vector2 size)
        { rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size; rect.localScale=Vector3.one; }
        public static Image Picture(Transform root,string name,string path,Vector2 position,Vector2 size,bool sliced=false)
        {
            var child=root.Find(name);
            if(!child) { child=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).transform; child.SetParent(root,false); }
            var image=child.GetComponent<Image>(); if(!image) image=child.gameObject.AddComponent<Image>();
            Place((RectTransform)child,position,size); image.sprite=Load(path); image.color=Color.white;
            image.type = sliced && image.sprite && image.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = image.type == Image.Type.Simple;
            image.raycastTarget = false;
            child.gameObject.layer=LayerMask.NameToLayer("UI"); return image;
        }
        public static TMP_Text Text(Transform root,string name,string value,Vector2 position,Vector2 size,float font)
        {
            var child=root.Find(name);
            if(!child) { child=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).transform; child.SetParent(root,false); }
            var label=child.GetComponent<TMP_Text>(); Place(label.rectTransform,position,size); label.text=value;
            label.fontSize=font; label.fontStyle=FontStyles.Bold; label.color=Ink; label.alignment=TextAlignmentOptions.Center; label.raycastTarget=false;
            child.gameObject.layer=LayerMask.NameToLayer("UI"); return label;
        }
        /// <summary>Applies a sliced frame or aspect-preserving illustration.</summary>
        public static void Skin(Image image, string path)
        {
            if (!image)
            {
                return;
            }

            image.sprite = Load(path);
            image.type = image.sprite && image.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = image.type == Image.Type.Simple;
            image.color = Color.white;
        }

        /// <summary>Updates the world background for the current environment.</summary>
        public static void ApplyGameplayBackground(Camera camera, bool night = false, Color? chapterColor = null,
            int campaignChapter = 0, int levelChapter = 0)
        {
            if (!camera)
            {
                return;
            }

            var approved = ArtLibrary.Background(campaignChapter > 0 ? campaignChapter : levelChapter);
            if (campaignChapter > 0 || approved)
            {
                var scenery = approved ?? LoadCampaignSprite("Background/Chapter" + campaignChapter + (night ? "Night" : "")) ??
                    CampaignArt.Scene(campaignChapter, chapterColor ?? UiSkin.Cream, night);
                var art = WorldSprite("TreeMatesGardenBackground", scenery, -100);
                var viewHeight = camera.orthographicSize * 2f;
                art.transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, 5f);
                var sceneryScale = Mathf.Max(viewHeight * camera.aspect / scenery.bounds.size.x, viewHeight / scenery.bounds.size.y);
                art.transform.localScale = Vector3.one * sceneryScale;
                if (approved && night)
                {
                    art.color = PrototypeArt.Hex("68739D");
                }

                var tray = CampaignArt.Tray;
                var panel = WorldSprite("GardenFlowerTray", tray, -90);
                var isCampaign = campaignChapter > 0;
                panel.transform.position = new Vector3(0f, isCampaign ? GameplayController.CampaignTrayY : -3.55f, 2f);
                var traySize = isCampaign
                    ? new Vector2(GameplayController.CampaignTrayWidth, GameplayController.CampaignTrayHeight)
                    : new Vector2(9.2f, 3f);
                if (tray.border.sqrMagnitude > 0f)
                {
                    panel.transform.localScale = Vector3.one;
                    panel.drawMode = SpriteDrawMode.Sliced;
                    panel.size = traySize;
                }
                else
                {
                    panel.drawMode = SpriteDrawMode.Simple;
                    panel.transform.localScale = Vector3.one * Mathf.Min(traySize.x / tray.bounds.size.x,
                        traySize.y / tray.bounds.size.y);
                }
                panel.color = night ? PrototypeArt.Hex("BB9A84") : Color.white;
                return;
            }

            var sprite = night || chapterColor.HasValue ? PrototypeArt.Shape("Square") : Load("Backgrounds/BG_Garden");
            if (!sprite)
            {
                sprite = PrototypeArt.Shape("Square");
            }

            var background = WorldSprite("TreeMatesGardenBackground", sprite, -100);
            background.color = chapterColor ?? (night ? PrototypeArt.Hex("2B3352") : Color.white);
            background.transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, 5f);
            var height = camera.orthographicSize * 2f;
            var scale = Mathf.Max(height / sprite.bounds.size.y, height * camera.aspect / sprite.bounds.size.x);
            background.transform.localScale = new Vector3(scale, scale, 1);
            WorldPanel("GardenFlowerTray", "UI/Panel_FlowerTray", new Vector2(0, -3.55f), new Vector2(9.1f, 3f));
        }

        private static SpriteRenderer WorldSprite(string name,Sprite sprite,int order)
        {
            var go=GameObject.Find(name); if(!go) go=new GameObject(name,typeof(SpriteRenderer));
            var renderer=go.GetComponent<SpriteRenderer>(); if(!renderer) renderer=go.AddComponent<SpriteRenderer>();
            renderer.sprite=sprite; renderer.sortingOrder=order; renderer.color=Color.white; return renderer;
        }
        private static void WorldPanel(string name,string path,Vector2 position,Vector2 size)
        {
            var sprite=Load(path); if(!sprite) return;
            var panel=WorldSprite(name,sprite,-90); panel.transform.position=new Vector3(position.x,position.y,2f);
            if (sprite.border.sqrMagnitude > 0f)
            {
                panel.transform.localScale = Vector3.one;
                panel.drawMode = SpriteDrawMode.Sliced;
                panel.size = size;
            }
            else
            {
                panel.drawMode = SpriteDrawMode.Simple;
                panel.transform.localScale = Vector3.one * Mathf.Min(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y);
            }
        }
        private static void CanvasBackground(Canvas canvas)
        {
            var image=Picture(canvas.transform,"TreeMatesArtBackground","Backgrounds/BG_Garden",Vector2.zero,new Vector2(1080,1440));
            var approved = ArtLibrary.Background(ArtLibrary.CurrentChapter());
            if (approved)
            {
                image.sprite = approved;
            }

            var fit = image.GetComponent<AspectRatioFitter>();
            if (!fit)
            {
                fit = image.gameObject.AddComponent<AspectRatioFitter>();
            }
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = approved ? approved.rect.width / approved.rect.height : .75f;
            image.transform.SetAsFirstSibling();
        }
        private static void ExistingText(Transform root,string name,string text,Vector2 position,Vector2 size,float font)
        {
            var go=GameplayLayout.Element(root,name); if(!go) return; var label=go.GetComponent<TMP_Text>();
            Place(label.rectTransform,position,size); label.text=text; label.fontSize=font; label.fontStyle=FontStyles.Bold;
            label.color=Ink; label.alignment=TextAlignmentOptions.Center; label.raycastTarget=false;
        }
        private static void MenuButton(Transform root, string name, string title, string path,
            Vector2 position, Vector2 size, int font)
        {
            var control = GameplayLayout.Element(root, name);
            if (!control)
            {
                return;
            }

            Place(control.GetComponent<RectTransform>(), position, size);
            Skin(control.GetComponent<Image>(), path);
            var label = control.GetComponentInChildren<TMP_Text>(true);
            if (label)
            {
                Place(label.rectTransform, Vector2.zero, size - new Vector2(48, 16));
                label.enabled = true;
                label.text = title;
                label.fontSize = font;
                label.fontStyle = FontStyles.Bold;
                label.color = Ink;
            }
        }
        public static void ApplyStartScreen(Canvas canvas)
        {
            if(!canvas) return; ConfigurePortrait(canvas); CanvasBackground(canvas); var root=canvas.transform;
            var title=GameplayLayout.Element(root,"Title"); if(title) title.GetComponent<TMP_Text>().enabled=false;
            Picture(root,"GardenLogo","Brand/Logo_TreeMates",new Vector2(0,565),new Vector2(710,205));
            ExistingText(root,"Subtitle",Strings.Get("menuSubtitle"),new Vector2(0,458),new Vector2(920,65),40);
            Picture(root,"GardenHero","Illustrations/Hero_Home",new Vector2(0,205),new Vector2(670,450));
            var instructions=GameplayLayout.Element(root,"HowToPlay");
            if(instructions)
            {
                Place(instructions.GetComponent<RectTransform>(),new Vector2(0,-165),new Vector2(780,340)); Skin(instructions.GetComponent<Image>(),"UI/Panel_Instructions");
                Picture(instructions.transform,"SunIcon","Icons/Icon_Sun",new Vector2(-68,94),new Vector2(100,100));
                Picture(instructions.transform,"ShadeIcon","Icons/Icon_Shade",new Vector2(68,94),new Vector2(100,100));
                ExistingText(instructions.transform,"Rules",Strings.Get("menuRules"),new Vector2(0,-46),new Vector2(715,180),34);
            }
            MenuButton(root,"PlayButton",Strings.Get("play"),"UI/Button_Play",new Vector2(0,-415),new Vector2(530,138),54);
            MenuButton(root,"SettingsButton",Strings.Get("settings"),"UI/Button_Settings",new Vector2(0,-535),new Vector2(340,105),38);
            ExistingText(root,"Footer",Strings.Get("menuFooter"),new Vector2(0,-640),new Vector2(800,50),28);
            var settings=GameplayLayout.Element(root,"AudioSettingsPanel");
            if(settings) { Skin(settings.GetComponent<Image>(),"UI/Panel_Instructions"); settings.transform.SetAsLastSibling(); }
        }
        public static void ApplyGameplayUI(Canvas canvas)
        {
            ConfigurePortrait(canvas);
            Picture(canvas.transform,"GardenLogo","Brand/Logo_TreeMates",new Vector2(0,620),new Vector2(470,128));
            foreach(var button in canvas.GetComponentsInChildren<Button>(true))
            {
                string path=IconFor(button.name); if(path==null) continue;
                Skin(button.GetComponent<Image>(),"UI/Button_Square"); float size=button.name=="HomeButton" ? 58f : 94f;
                Picture(button.transform,"TreeMatesIcon",path,Vector2.zero,new Vector2(size,size));
                foreach(var label in button.GetComponentsInChildren<TMP_Text>(true)) label.enabled=false;
            }
        }
        public static void ApplyScreen(Canvas canvas)
        {
            if(!canvas) return; CanvasBackground(canvas);
            foreach(var image in canvas.GetComponentsInChildren<Image>(true)) if(image.name.Contains("Card")) Skin(image,"UI/Panel_Instructions");
            foreach(var button in canvas.GetComponentsInChildren<Button>(true)) Skin(button.GetComponent<Image>(),"UI/Button_Play");
        }
        private static string IconFor(string name)
        {
            if(name.Contains("Hint")) return "Icons/Icon_Hint";
            if(name.Contains("Restart") || name.Contains("Replay")) return "Icons/Icon_Restart";
            if(name.Contains("Next")) return "Icons/Icon_Next";
            if(name.Contains("Home")) return "Icons/Icon_Home";
            if(name.Contains("Previous") || name.Contains("Back")) return "Icons/Icon_Back";
            if(name=="SelectLevelButton") return "Icons/Icon_LevelSelect";
            return null;
        }
    }
}

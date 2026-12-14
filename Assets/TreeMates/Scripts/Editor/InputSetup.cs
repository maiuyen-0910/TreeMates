using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
namespace TreeMates
{
    public static class InputSetup
    {
        public const string ActionsPath = "Assets/TreeMates/Input/TreeMates.inputactions";
        public static void Generate()
        {
            Directory.CreateDirectory("Assets/TreeMates/Input"); AssetDatabase.Refresh();
            if (!File.Exists(ActionsPath))
            {
                var asset = ScriptableObject.CreateInstance<InputActionAsset>();
                var map = asset.AddActionMap("Gameplay");
                var point = map.AddAction("Point", InputActionType.PassThrough, expectedControlLayout:"Vector2");
                point.AddBinding("<Mouse>/position"); point.AddBinding("<Touchscreen>/touch*/position");
                var press = map.AddAction("Press", InputActionType.PassThrough, expectedControlLayout:"Button");
                press.AddBinding("<Mouse>/leftButton"); press.AddBinding("<Touchscreen>/touch*/press");
                var scroll = map.AddAction("Scroll", InputActionType.PassThrough, expectedControlLayout: "Vector2");
                scroll.AddBinding("<Mouse>/scroll");
                var cancel = map.AddAction("Cancel", InputActionType.Button, expectedControlLayout:"Button");
                cancel.AddBinding("<Keyboard>/escape"); cancel.AddBinding("<Mouse>/rightButton");
                File.WriteAllText(ActionsPath, asset.ToJson()); UnityEngine.Object.DestroyImmediate(asset);
                AssetDatabase.ImportAsset(ActionsPath, ImportAssetOptions.ForceSynchronousImport);
            }
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            foreach (var name in new[] { "Plant", "Slot", "Board" })
            {
                if (LayerMask.NameToLayer(name) >= 0) continue;
                bool added=false;
                for(int i=8;i<32;i++) if(string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                { layers.GetArrayElementAtIndex(i).stringValue=name; added=true; break; }
                if(!added) throw new InvalidOperationException("No available layer for "+name);
            }
            tags.ApplyModifiedPropertiesWithoutUndo();
            int plant=LayerMask.NameToLayer("Plant"), slot=LayerMask.NameToLayer("Slot");
            foreach(var name in new[]{"Plant","Slot","Board","UI"})
            {
                int layer=LayerMask.NameToLayer(name);
                for(int other=0;other<32;other++) Physics2D.IgnoreLayerCollision(layer,other,!((layer==plant && other==slot)||(layer==slot && other==plant)));
            }
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0]);
            AssetDatabase.SaveAssets();
        }
        private static InputActionReference Reference(InputActionAsset asset, string name)
        {
            string path="Assets/TreeMates/Input/"+name+".asset";
            var reference=AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
            if(reference==null) { reference=InputActionReference.Create(asset.FindAction("Gameplay/"+name,true)); AssetDatabase.CreateAsset(reference,path); }
            else { reference.Set(asset.FindAction("Gameplay/"+name,true)); EditorUtility.SetDirty(reference); }
            return reference;
        }
        public static InputActionReference Configure(InputSystemUIInputModule module)
        {
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            module.UnassignActions(); module.actionsAsset=asset;
            module.point=Reference(asset,"Point"); module.leftClick=Reference(asset,"Press"); module.cancel=Reference(asset,"Cancel");
            module.scrollWheel = Reference(asset, "Scroll");
            module.pointerBehavior=UIPointerBehavior.AllPointersAsIs;
            return module.cancel;
        }
    }
}

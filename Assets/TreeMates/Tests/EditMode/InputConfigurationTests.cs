using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace TreeMates
{
    public sealed class InputConfigurationTests
    {
        [Test] public void AuthoredActionsSupportMouseAndAllTouchContacts()
        {
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/TreeMates/Input/TreeMates.inputactions");
            Assert.IsNotNull(asset);
            var point=asset.FindAction("Gameplay/Point",true); var press=asset.FindAction("Gameplay/Press",true);
            Assert.AreEqual(InputActionType.PassThrough,point.type); Assert.AreEqual(InputActionType.PassThrough,press.type);
            Assert.IsTrue(Has(point,"<Mouse>/position")); Assert.IsTrue(Has(point,"<Touchscreen>/touch*/position"));
            Assert.IsTrue(Has(press,"<Mouse>/leftButton")); Assert.IsTrue(Has(press,"<Touchscreen>/touch*/press"));
            Assert.IsTrue(Has(asset.FindAction("Gameplay/Cancel",true),"<Keyboard>/escape"));
        }
        private static bool Has(InputAction action,string path) { foreach(var b in action.bindings) if(b.path==path) return true; return false; }
        [Test] public void PhysicsLayersOnlyAllowPlantSlotContacts()
        {
            int plant=LayerMask.NameToLayer("Plant"),slot=LayerMask.NameToLayer("Slot"); Assert.GreaterOrEqual(plant,0); Assert.GreaterOrEqual(slot,0);
            foreach(var name in new[]{"Plant","Slot","Board","UI"})
            {
                int layer=LayerMask.NameToLayer(name); Assert.GreaterOrEqual(layer,0);
                for(int other=0;other<32;other++) Assert.AreEqual(!((layer==plant && other==slot)||(layer==slot && other==plant)),Physics2D.GetIgnoreLayerCollision(layer,other),name+" / "+other);
            }
            Assert.AreEqual(plant,AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TreeMates/Prefabs/Plants/Plant.prefab").layer);
            Assert.AreEqual(slot,AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TreeMates/Prefabs/Slots/GardenSlot.prefab").layer);
        }
    }
}

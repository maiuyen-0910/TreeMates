using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace TreeMates
{
    public sealed class PrefabAssetTests
    {
        [Test] public void PlantPrefabIsIndependentAndKinematic()
        {
            var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TreeMates/Prefabs/Plants/Plant.prefab");
            Assert.IsNotNull(go); Assert.AreEqual(PrefabAssetType.Regular,PrefabUtility.GetPrefabAssetType(go));
            Assert.IsNotNull(go.GetComponent<SpriteRenderer>().sprite); Assert.IsNotNull(go.GetComponent<SpriteRenderer>().sharedMaterial);
            Assert.AreEqual(RigidbodyType2D.Kinematic,go.GetComponent<Rigidbody2D>().bodyType); Assert.IsNotNull(go.GetComponent<Collider2D>());
            Assert.IsNotNull(go.GetComponent<PlantView>()); Assert.IsNotNull(go.GetComponent<PlantDragController>());
            var plant=go.GetComponent<PlantRuntime>(); Assert.IsNotNull(plant); Assert.IsNull(plant.Board); Assert.IsNull(plant.Definition);
            Assert.IsNull(go.GetComponent<GameplayController>());
        }
        [Test] public void GardenSlotPrefabIsIndependentTrigger()
        {
            var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TreeMates/Prefabs/Slots/GardenSlot.prefab");
            Assert.IsNotNull(go); Assert.AreEqual(PrefabAssetType.Regular,PrefabUtility.GetPrefabAssetType(go));
            Assert.IsNotNull(go.GetComponent<SpriteRenderer>().sprite); Assert.IsNotNull(go.GetComponent<SpriteRenderer>().sharedMaterial);
            Assert.IsTrue(go.GetComponent<Collider2D>().isTrigger); Assert.IsNotNull(go.GetComponent<SlotView>()); Assert.IsNotNull(go.GetComponent<SlotTrigger>());
            var slot=go.GetComponent<SlotRuntime>(); Assert.IsNotNull(slot); Assert.IsNull(slot.Definition); Assert.IsNull(slot.Board); Assert.IsNull(slot.Occupant);
            Assert.IsNull(go.GetComponent<GameplayController>());
        }
    }
}

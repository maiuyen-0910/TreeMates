using System;
using System.Collections.Generic;
using UnityEngine;
namespace TreeMates
{
    [Serializable] public sealed class PlantNeed { public PlantNeedType type; public bool byShape; public SoilState soil; public PositionNeed position; public PlantColor color; public LightState light; }
    [CreateAssetMenu(fileName = "Plant", menuName = "TreeMates/Plant")]
    public sealed class PlantDefinition : ScriptableObject
    {
        public string plantId; public string displayName = "Plant"; public Sprite sprite; public PlantColor color;
        public List<PlantNeed> needs = new List<PlantNeed>();
        public bool hasEmotion; public PlantEmotion emotion; public bool hasHealthState; public PlantHealthState healthState;
        public Color tint = Color.green;
    }
}




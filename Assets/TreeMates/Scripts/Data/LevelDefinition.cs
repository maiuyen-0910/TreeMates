using System; using UnityEngine;
namespace TreeMates {
 [Serializable] public sealed class ReferencePlacement { public string plantId; public string slotId; public ReferencePlacement(string p,string s){plantId=p;slotId=s;} }
 [Serializable] public sealed class GridCellReference { public Vector2Int gridPosition; }
 [CreateAssetMenu(fileName="Level",menuName="TreeMates/Level")] public sealed class LevelDefinition : ScriptableObject {
  [Range(0, 5)] public int chapterIndex;
  [Range(1, LevelCatalog.LevelsPerChapter)] public int levelIndex = 1;
  public int targetDifficulty;
  public LevelKind kind = LevelKind.Main;
  public bool IsNight => environment == EnvironmentType.Night;
  public string levelId; public string displayName; public EnvironmentType environment; [Min(1)] public int boardWidth=3; [Min(1)] public int boardHeight=2;
  public SlotDefinition[] slots=new SlotDefinition[0]; public PlantDefinition[] plants=new PlantDefinition[0]; public GridCellReference[] lampCells=new GridCellReference[0]; public GridCellReference[] sprayCells=new GridCellReference[0]; public GridCellReference[] rainCovered=new GridCellReference[0];
  [Min(1)] public int moveLimit=8; public int threeStarMoves=2; public int twoStarMoves=5; public ReferencePlacement[] referenceSolution=new ReferencePlacement[0];
 }
}




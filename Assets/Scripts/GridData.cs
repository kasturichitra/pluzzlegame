using UnityEngine;

[CreateAssetMenu(fileName = "GridData", menuName = "Scriptable Objects/GridData")]
public class GridData : ScriptableObject
{
    public const int gridWidth = 11;
    public const int gridHeight = 11;
    public const int imageWidth = 7;
    public const int imageHeight = 8;
    public const float heightOffset = 0.45f;
    public const int deckIndex = 9;
    public const int readyIndex = 9;

    [SerializeField] float moveSpeed = 12f;
    [SerializeField] Vector2Int exit;

    private LevelData levelData;
    private Node[,] grid;

    public void SetGrid(Node[,] set) => grid = set;
    public void SetLevelData(LevelData data) => levelData = data;
    public Node[,] Grid => grid;
    public LevelData LevelData => levelData;
    public Node GetMoveCheckNode() => ExitNode;
    public float MoveSpeed => moveSpeed;
    public Node ExitNode => grid[exit.x, exit.y];

}

[System.Serializable]
public struct LevelData
{
    public bool[,] traverse;
    public bool[,] spawn;
}
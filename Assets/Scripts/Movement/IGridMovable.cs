using UnityEngine;

public interface IGridMovable: IMovable
{
    Vector2Int GridTarget { get; set; }
}
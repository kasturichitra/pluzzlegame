using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FillData", menuName = "Scriptable Objects/FillData")]
public class FillData : ScriptableObject
{
    public const float heightOffset = 0.4f;
    [SerializeField] float moveSpeed = 12;
    [SerializeField] float itemGap = -1f;
    [SerializeField][EnumNamedArray(typeof(MatchTier))] int[] fillCapacity;
    [SerializeField][EnumNamedArray(typeof(MatchColor))] GameObject[] fillItems;

    List<GameObject> itemQueue;
    Vector3[] path;
    public Delegate DequeueSet;

    public int GetCapacity(MatchTier tier) => fillCapacity[(int)tier];
    public int GetCapacity(int tier) => fillCapacity[tier];
    public GameObject GetFillItem(MatchColor color) => fillItems[(int)color];
    public float MoveSpeed => moveSpeed;
    public float ItemGap => itemGap;
    public Vector3[] Path => path;
    public void SetPath(Vector3[] _path) => path = _path;

    public List<GameObject> ItemQueue
    {
        get => itemQueue;
        set => itemQueue = value;
    }
}

public interface IFillItem
{
    int Amount { get; }
    MatchColor Color { get; }
}

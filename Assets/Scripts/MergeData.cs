using FrameWork;
using UnityEngine;

[CreateAssetMenu(fileName = "MergeData", menuName = "Scriptable Objects/MergeData")]
public class MergeData : ScriptableObject
{
    [SerializeField][EnumNamedArray(typeof(MatchTier))] int[] toMerge;
    [SerializeField][EnumNamedArray(typeof(MatchColor))] TierMergeData[] colorObjects;

    public int GetToMerge(MatchTier tier) => toMerge[(int)tier];
    public int GetToMerge(int tier) => toMerge[tier];
    public GameObject GetMergeObject(MatchColor color, MatchTier tier) => colorObjects[(int)color].tierObjects[(int)tier];

    [System.Serializable]
    public struct TierMergeData
    {
        [EnumNamedArray(typeof(MatchTier))] public GameObject[] tierObjects;
    }
}
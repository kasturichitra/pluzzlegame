
[System.Serializable]
public struct MergeHolder : IMatch
{
    private MatchColor mergeColor;
    private MatchTier mergeTier;
    private IMatch[] mergeObjects;
    bool mergeable;
    int selectOrder;

    public MergeHolder(int toMerge, IMatch[] objs)
    {
        mergeColor = objs[0].Color;
        mergeTier = (MatchTier)((int)objs[0].Tier + 1);
        mergeObjects = objs;
        mergeable = false;
        selectOrder = objs[0].SelectOrder;
    }

    public MatchColor Color => mergeColor;
    public MatchTier Tier => mergeTier;

    bool IMatch.Mergable
    {
        get => mergeable;
        set => mergeable = value;
    }

    public int SelectOrder
    {
        get => selectOrder;
        set => selectOrder = value;
    }


    public IMatch[] MergeObjects => mergeObjects;

    public bool Match(object obj) => obj is IMatch other && Color == other.Color && Tier == other.Tier;
}
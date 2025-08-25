
public interface IMatch
{
    MatchColor Color { get; }
    MatchTier Tier { get; }
    bool Match(object other);
    bool Mergable { get; set; }
    int SelectOrder { get; set; }
}

public enum MatchColor : byte
{
    Red,
    Yellow,
    Blue,
    Green
}

public enum MatchTier : byte
{
    Base,
    Tier1,
    Tier2,
    Tier3
}
namespace GB3SaveEditor.Core;

/// <summary>
/// Colour label drawn on a part. Maps to the byte stored at Label_Address.
/// </summary>
public enum PartLabel : byte
{
    None = 0,
    Yellow = 1,
    Red = 2,
    Green = 3,
    Blue = 4,
}

/// <summary>
/// Part rarity. Maps to the byte stored at Rarity_Address.
/// </summary>
public enum PartRarity : byte
{
    Common = 0,
    Uncommon = 1,
    Rare = 2,
    Exclusive = 3,
    Legendary = 4,
}

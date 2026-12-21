namespace GB3SaveEditor.Core;

/// <summary>
/// One slot of the player's currently active build (garage loadout).
/// Resolves to the exact <see cref="Part"/> record equipped there when that part
/// lives in the owned-parts array; option equipment and unowned ids resolve to null.
/// </summary>
public sealed class EquippedPart
{
    internal EquippedPart(string category, int partId, short slotKey, Part? part)
    {
        Category = category;
        PartId = partId;
        SlotKey = slotKey;
        Part = part;
    }

    /// <summary>Human-readable slot category, e.g. "Head" or "Weapon melee 2".</summary>
    public string Category { get; }

    public int PartId { get; }

    /// <summary>Instance key (record offset +4) that identifies which copy of a duplicated part is equipped.</summary>
    public short SlotKey { get; }

    /// <summary>The equipped part record, or null for option equipment and unowned parts.</summary>
    public Part? Part { get; }

    public bool IsEmpty => PartId < 0;
}

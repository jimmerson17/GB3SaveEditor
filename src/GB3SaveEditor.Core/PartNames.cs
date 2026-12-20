using System.Collections.Generic;

namespace GB3SaveEditor.Core;

/// <summary>
/// Lookup of part IDs to display names, extracted from the Gundam Breaker 3
/// Break Edition (PCSH10042) game data. IDs that are unknown return null.
/// </summary>
public static class PartNames
{
    public static IReadOnlyDictionary<int, string> All => PartNamesData.Map;

    public static string? GetName(int partId)
    {
        return PartNamesData.Map.TryGetValue(partId, out var name) ? name : null;
    }

    public static string GetDisplayName(int partId)
    {
        return GetName(partId) ?? $"Part {partId}";
    }
}

using System.Collections.Generic;

namespace GB3SaveEditor.Core;

/// <summary>
/// Lookup of part-record ability IDs to display names, extracted from the
/// Gundam Breaker 3 Break Edition (PCSH10042) game data. IDs that are
/// unknown return null.
/// </summary>
public static class AbilityNames
{
    public static IReadOnlyDictionary<int, string> All => AbilityNamesData.Names;

    public static string? GetName(int abilityId)
    {
        return AbilityNamesData.Names.TryGetValue(abilityId, out var name) ? name : null;
    }

    public static string GetDisplayName(int abilityId)
    {
        return GetName(abilityId) ?? $"Ability {abilityId}";
    }

    /// <summary>
    /// Reverse lookup: lowest ability ID whose name matches case-insensitively
    /// (whitespace trimmed). Null when nothing matches or the ID does not fit
    /// the save's int16 ability field.
    /// </summary>
    public static int? FindId(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        var trimmed = name.Trim();
        int? best = null;
        foreach (var entry in AbilityNamesData.Names)
        {
            if (entry.Key <= short.MaxValue &&
                string.Equals(entry.Value, trimmed, System.StringComparison.OrdinalIgnoreCase) &&
                (best is null || entry.Key < best.Value))
                best = entry.Key;
        }

        return best;
    }
}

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
}

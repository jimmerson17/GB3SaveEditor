namespace GB3SaveEditor.Core;

/// <summary>
/// Best-known names for entries in the EX/Burst proficiency table at
/// <see cref="SaveDocument.ProficiencyOffset"/>. The table is positional
/// (acquisition order), so only a handful of entries can be named; the rest
/// return null and the UI falls back to the entry number.
/// </summary>
public static class ProficiencyNames
{
    public static string? GetName(int entry) => entry switch
    {
        56 => "Full Burst",                          // measured ~80% bar matches 1326/1650
        57 => "Builder Rank EXP?",                   // user's belief, unconfirmed
        59 => "Quad Slicer",                         // measured ~40% bar matches 654/1650
        _ => null,                                   // entry 58 (~0%) unidentified; mastered entries unnamed
    };
}

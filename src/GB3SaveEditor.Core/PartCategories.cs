namespace GB3SaveEditor.Core;

/// <summary>
/// Equip-slot category for a part id, derived from the id itself:
/// weapons live in the 10000..13999 range and are bucketed by id/1000
/// (10=long-range, 11=melee, 12=shield, 13=option equipment), while body
/// parts (id >= 90000) encode the slot in the last digit. The last-digit
/// mapping was verified against the user's confirmed active build block:
/// every part in the save uses exactly one of digits 0,1,2,4,5, and each
/// build slot holds a part with a distinct one of those digits.
/// </summary>
public static class PartCategories
{
    public static string? For(int partId)
    {
        if (partId < 90000)
            return (partId / 1000) switch
            {
                10 => "Weapon long range",
                11 => "Weapon melee",
                12 => "Shield",
                13 => "Option equipment",
                _ => null,
            };

        return (partId % 10) switch
        {
            0 => "Head",
            1 => "Body",
            2 => "Arms",
            4 => "Legs",
            5 => "Backpack",
            _ => null,
        };
    }
}

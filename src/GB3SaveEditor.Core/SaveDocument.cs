using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GB3SaveEditor.Core;

/// <summary>
/// A decrypted Gundam Breaker 3 save.bin, loaded fully into memory.
/// Edits are made in place; call <see cref="ToFileBytes"/> to produce the edited file.
/// Offsets and behaviour mirror the original Windows-only GB3SaveEditor.
/// </summary>
public sealed class SaveDocument
{
    public const long PlayerDataOffset = 0x19590; // Credits, Experience, Rank (3 x int32)
    public const long PlasticOffset = 0xC93FC;    // 6 x int16
    public const long PartsOffset = 0x1D25C;      // part records, terminated by Id == 0

    /// <summary>
    /// EX-action / weapon skill proficiency table: 60 x int32.
    /// 0 = unused slot, -1 = mastered, anything above 0 = accumulated proficiency
    /// (bar fills against a shared maximum of roughly 1650).
    /// </summary>
    public const long ProficiencyOffset = 0x1D128;
    public const int ProficiencyCount = 60;

    public const long BuildOffset = 0x196CC; // active garage build: 5 body slots @0x74, then 7 weapon slots @0x80 at +0x244
    private const long WeaponSlotOffset = BuildOffset + 0x244;
    private static readonly string[] BodySlotCategories = { "Head", "Body", "Arms", "Legs", "Backpack" };
    private static readonly string[] WeaponSlotCategories =
    {
        // Slot order proven by user save 5 + in-game confirmation: slot 0 holds
        // Mega Gatling Gun (a long-range weapon), slot 1 Heat Shotel (melee),
        // slot 2 the equipped shield, slots 3-6 the option long-range equipment
        // (MPC/Rail/Beam), which has no part stats and is hidden from the UI.
        "Weapon long range", "Weapon melee", "Shield",
        "Option equipment 1", "Option equipment 2", "Option equipment 3", "Option equipment 4"
    };

    public const int PlasticCount = 6;
    public const int RankCap = 999;

    /// <summary>Minimum file size for every field the editor touches to be readable.</summary>
    public const long MinimumSize = PlasticOffset + PlasticCount * 2;

    private readonly byte[] _data;

    private SaveDocument(byte[] data)
    {
        _data = data;
        Parts = ReadParts();
    }

    /// <summary>
    /// Loads a save file from raw bytes. Throws <see cref="InvalidDataException"/>
    /// with a readable message when the file is too small to be a save.
    /// </summary>
    public static SaveDocument Load(byte[] fileBytes)
    {
        if (fileBytes == null)
            throw new ArgumentNullException(nameof(fileBytes));
        if (fileBytes.Length < MinimumSize)
            throw new InvalidDataException(
                $"File is too small to be a Gundam Breaker 3 save ({fileBytes.Length} bytes; expected at least {MinimumSize}). " +
                "Make sure you selected the decrypted SAVEDATA.DAT / save.bin, not an archive.");

        return new SaveDocument(fileBytes);
    }

    public IReadOnlyList<Part> Parts { get; }

    /// <summary>
    /// The player's currently active garage build: 5 body slots (head, body, arms,
    /// legs, backpack) followed by 7 weapon slots (2 melee, shield, 4 long-range).
    /// </summary>
    public IReadOnlyList<EquippedPart> GetEquippedParts()
    {
        var slots = new List<EquippedPart>(12);
        for (int i = 0; i < BodySlotCategories.Length; i++)
            slots.Add(ReadBuildSlot(BuildOffset + i * 0x74, BodySlotCategories[i]));
        for (int i = 0; i < WeaponSlotCategories.Length; i++)
            slots.Add(ReadBuildSlot(WeaponSlotOffset + i * 0x80, WeaponSlotCategories[i]));
        return slots;
    }

    private EquippedPart ReadBuildSlot(long offset, string category)
    {
        int id = ReadInt32(offset);
        short key = (short)ReadInt16(offset + 4);
        Part? part = id > 0 ? FindPartByIdAndKey(id, key) : null;
        return new EquippedPart(category, id, key, part);
    }

    /// <summary>
    /// Equips <paramref name="part"/> (or clears the slot when null) by writing the
    /// part id and instance slot-key into the active build block. The caller must
    /// pass a part whose <see cref="PartCategories.For"/> matches the slot category.
    /// </summary>
    public bool TrySetEquipped(string category, Part? part)
    {
        int bodyIndex = Array.IndexOf(BodySlotCategories, category);
        int weaponIndex = Array.IndexOf(WeaponSlotCategories, category);
        long? offset = bodyIndex >= 0 ? BuildOffset + bodyIndex * 0x74
            : weaponIndex >= 0 ? WeaponSlotOffset + weaponIndex * 0x80
            : (long?)null;
        if (offset is null)
            return false;

        if (part is null)
        {
            WriteInt32(offset.Value, -1);
            WriteInt16(offset.Value + 4, -1);
            return true;
        }

        WriteInt32(offset.Value, part.Id);
        WriteInt16(offset.Value + 4, (short)part.Slot);
        return true;
    }

    private void WriteInt16(long offset, short value)
    {
        BitConverter.GetBytes(value).CopyTo(_data, (int)offset);
    }

    /// <summary>
    /// One candidate part per owned part id that fits the given equip-slot
    /// category (duplicate copies collapse to the highest-level instance).
    /// Suitable for a category-filtered "equip this" picker.
    /// </summary>
    public IReadOnlyList<Part> GetEquipCandidates(string category)
    {
        // Every owned instance is listed (duplicates are distinct parts with
        // different levels/keys), sorted by name then level descending.
        return Parts
            .Where(p => PartCategories.For(p.Id) == category)
            .OrderBy(p => PartNames.GetDisplayName(p.Id), StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(p => p.Level)
            .ToList();
    }

    private Part? FindPartByIdAndKey(int id, short key)
    {
        foreach (Part p in Parts)
        {
            if (p.Id == id && p.Slot == key)
                return p;
        }
        return null;
    }

    public int Credits
    {
        get => ReadInt32(PlayerDataOffset);
        set => WriteInt32(PlayerDataOffset, value);
    }

    public int Experience
    {
        get => ReadInt32(PlayerDataOffset + 4);
        set => WriteInt32(PlayerDataOffset + 4, value);
    }

    /// <summary>Player rank. Values above <see cref="RankCap"/> are clamped, matching the original tool.</summary>
    public int Rank
    {
        get => ReadInt32(PlayerDataOffset + 8);
        set => WriteInt32(PlayerDataOffset + 8, Math.Min(value, RankCap));
    }

    /// <summary>The six plastic counters: 0-2 = Plastic low/mid/high, 3-5 = HP plastic low/mid/high.</summary>
    public short GetPlastic(int index)
    {
        CheckPlasticIndex(index);
        return BitConverter.ToInt16(_data, (int)PlasticOffset + index * 2);
    }

    public void SetPlastic(int index, short value)
    {
        CheckPlasticIndex(index);
        byte[] c = BitConverter.GetBytes(value);
        for (int i = 0; i < 2; i++)
            _data[PlasticOffset + index * 2 + i] = c[i];
    }

    /// <summary>Raw proficiency entry; -1 means mastered, 0 means unused.</summary>
    public int GetProficiency(int index)
    {
        CheckProficiencyIndex(index);
        return ReadInt32(ProficiencyOffset + index * 4);
    }

    public void SetProficiency(int index, int value)
    {
        CheckProficiencyIndex(index);
        WriteInt32(ProficiencyOffset + index * 4, value);
    }

    /// <summary>Marks the proficiency slot mastered by writing the game's -1 sentinel.</summary>
    public void MarkProficiencyMastered(int index) => SetProficiency(index, -1);

    // Star flags for EX skills. Calibrated against the user's saves: Quad Slicer
    // (ability 169) stars at 0x1CF6E (0 = none, 1 = usage restriction unlocked,
    // 2 = starred) and Slash Rave (170) unlocks at 0x1CF71, i.e. one byte per skill
    // with a 3-byte stride. Only the calibrated window is writable.
    public const long StarFlagAnchorOffset = 0x1CF6E;
    public const int StarFlagAnchorAbility = 169;
    public const int StarFlagStride = 3;

    public static long StarFlagOffset(int abilityId)
    {
        long offset = StarFlagAnchorOffset + (long)(abilityId - StarFlagAnchorAbility) * StarFlagStride;
        if (offset < 0x1CF00 || offset > 0x1CFC0)
            throw new ArgumentOutOfRangeException(
                nameof(abilityId),
                $"Star flags are only calibrated for ability ids {StarFlagAnchorAbility - (StarFlagAnchorOffset - 0x1CF00) / StarFlagStride}..{StarFlagAnchorAbility + (0x1CFC0 - StarFlagAnchorOffset) / StarFlagStride}.");
        return offset;
    }

    /// <summary>Reads the star state byte for an EX skill (0/1/2).</summary>
    public byte GetSkillStarFlag(int abilityId) => _data[StarFlagOffset(abilityId)];

    public void SetSkillStarFlag(int abilityId, byte value) => _data[StarFlagOffset(abilityId)] = value;

    /// <summary>Gives the skill its in-game star (matches what gameplay writes).</summary>
    public void StarSkill(int abilityId) => SetSkillStarFlag(abilityId, 2);

    /// <summary>
    /// Produces the edited save file. All part edits are already reflected in the
    /// buffer, so this is simply a copy of the original bytes.
    /// </summary>
    public byte[] ToFileBytes() => (byte[])_data.Clone();

    private static void CheckPlasticIndex(int index)
    {
        if (index < 0 || index >= PlasticCount)
            throw new ArgumentOutOfRangeException(nameof(index), $"Plastic index must be between 0 and {PlasticCount - 1}.");
    }

    private static void CheckProficiencyIndex(int index)
    {
        if (index < 0 || index >= ProficiencyCount)
            throw new ArgumentOutOfRangeException(nameof(index), $"Proficiency index must be between 0 and {ProficiencyCount - 1}.");
    }

    private int ReadInt32(long offset) => BitConverter.ToInt32(_data, (int)offset);

    private short ReadInt16(long offset) => BitConverter.ToInt16(_data, (int)offset);

    private void WriteInt32(long offset, int value)
    {
        byte[] c = BitConverter.GetBytes(value);
        for (int i = 0; i < 4; i++)
            _data[offset + i] = c[i];
    }

    private List<Part> ReadParts()
    {
        var parts = new List<Part>();
        int offset = (int)PartsOffset;

        while (offset + Part.Size <= _data.Length)
        {
            var part = new Part(_data, offset);
            if (part.Id == 0)
                break;

            parts.Add(part);
            offset += Part.Size;
        }

        return parts;
    }
}

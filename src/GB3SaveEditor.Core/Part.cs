using System;

namespace GB3SaveEditor.Core;

/// <summary>
/// One 84-byte part record inside a Gundam Breaker 3 save file.
/// The record is edited in place inside the owning <see cref="SaveDocument"/>'s buffer.
/// All fields are little-endian (matches the original tool and the PS Vita/PS4 save format).
/// </summary>
public sealed class Part
{
    public const int Size = 84;
    public const int AbilityCount = 10;

    private const int Id_Address = 0x0;
    private const int WeaponDps_Address = 0x4;
    private const int Slot_Address = 0x6;
    private const int Label_Address = 0xA;
    private const int DamageType_Address = 0xB;
    private const int Level_Address = 0xC;
    private const int Rarity_Address = 0xD;
    private const int Abilities_Address = 0x18;
    private const int AbilityValues_Address = 0x2C;

    private readonly byte[] _data;
    private readonly int _offset;

    internal Part(byte[] data, int offset)
    {
        if (offset + Size > data.Length)
            throw new ArgumentException($"Not enough room for a {Size}-byte part record at offset {offset}.", nameof(offset));

        _data = data;
        _offset = offset;
    }

    /// <summary>Creates a standalone part record (used for tests and tooling).</summary>
    public Part(byte[] record)
        : this(record, 0)
    {
        if (record.Length != Size)
            throw new ArgumentException($"Part record must be exactly {Size} bytes.", nameof(record));
    }

    public int Id
    {
        get => BitConverter.ToInt32(_data, _offset + Id_Address);
        set => WriteInt32(Id_Address, value);
    }

    public short WeaponDps
    {
        get => BitConverter.ToInt16(_data, _offset + WeaponDps_Address);
        set => WriteInt16(WeaponDps_Address, value);
    }

    public short Slot
    {
        get => BitConverter.ToInt16(_data, _offset + Slot_Address);
        set => WriteInt16(Slot_Address, value);
    }

    public PartLabel Label
    {
        get => (PartLabel)_data[_offset + Label_Address];
        set => _data[_offset + Label_Address] = (byte)value;
    }

    // Byte at record +0x0B selects which damage label the game prints for the
    // WeaponDps value. Confirmed from user-verified saves: FF = "Bonus Damage"
    // (Armor Schneider 500), 01 = "Prominence Damage" (Beam Cannon (Serpent) 700,
    // Beam Gun 700), 04 = "Dissolve Damage" (Beam Gun 800). 02/03 match the order of
    // "Brinicle damage"/"Pulse damage" in the game's name table and are unverified
    // against an in-game label; unknown values render whatever label the game maps.
    public const byte DamageTypeBonus = 0xFF;
    public const byte DamageTypeProminence = 0x01;
    public const byte DamageTypeBrinicle = 0x02;
    public const byte DamageTypePulse = 0x03;
    public const byte DamageTypeDissolve = 0x04;

    public byte DamageTypeLabel
    {
        get => _data[_offset + DamageType_Address];
        set => _data[_offset + DamageType_Address] = value;
    }

    public byte Level
    {
        get => _data[_offset + Level_Address];
        set => _data[_offset + Level_Address] = value;
    }

    public PartRarity Rarity
    {
        get => (PartRarity)_data[_offset + Rarity_Address];
        set => _data[_offset + Rarity_Address] = (byte)value;
    }

    public short GetAbilityId(int index)
    {
        CheckIndex(index);
        return BitConverter.ToInt16(_data, _offset + Abilities_Address + index * 2);
    }

    public void SetAbilityId(int index, short value)
    {
        CheckIndex(index);
        WriteInt16(Abilities_Address + index * 2, value);
    }

    public float GetAbilityValue(int index)
    {
        CheckIndex(index);
        return BitConverter.ToSingle(_data, _offset + AbilityValues_Address + index * 4);
    }

    public void SetAbilityValue(int index, float value)
    {
        CheckIndex(index);
        WriteSingle(AbilityValues_Address + index * 4, value);
    }

    private void CheckIndex(int index)
    {
        if (index < 0 || index >= AbilityCount)
            throw new ArgumentOutOfRangeException(nameof(index), $"Ability index must be between 0 and {AbilityCount - 1}.");
    }

    private void WriteInt32(int address, int value)
    {
        byte[] c = BitConverter.GetBytes(value);
        for (int i = 0; i < 4; i++)
            _data[_offset + address + i] = c[i];
    }

    private void WriteInt16(int address, short value)
    {
        byte[] c = BitConverter.GetBytes(value);
        for (int i = 0; i < 2; i++)
            _data[_offset + address + i] = c[i];
    }

    private void WriteSingle(int address, float value)
    {
        byte[] c = BitConverter.GetBytes(value);
        for (int i = 0; i < 4; i++)
            _data[_offset + address + i] = c[i];
    }
}

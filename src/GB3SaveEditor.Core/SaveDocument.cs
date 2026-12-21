using System;
using System.Collections.Generic;
using System.IO;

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

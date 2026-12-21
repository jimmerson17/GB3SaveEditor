using System;
using System.IO;
using GB3SaveEditor.Core;
using Xunit;

namespace GB3SaveEditor.Core.Tests;

public class SaveDocumentTests
{
    private const int PartCount = 3;

    /// <summary>Builds a synthetic save file of the minimum valid size with a few parts.</summary>
    private static byte[] MakeSave()
    {
        var data = new byte[SaveDocument.MinimumSize];

        // player data
        WriteInt32(data, SaveDocument.PlayerDataOffset, 123456);      // credits
        WriteInt32(data, SaveDocument.PlayerDataOffset + 4, 9999999); // exp
        WriteInt32(data, SaveDocument.PlayerDataOffset + 8, 42);      // rank

        // plastics
        for (short i = 1; i <= SaveDocument.PlasticCount; i++)
            WriteInt16(data, SaveDocument.PlasticOffset + (i - 1) * 2, (short)(i * 100));

        // parts
        for (int p = 0; p < PartCount; p++)
        {
            int o = (int)SaveDocument.PartsOffset + p * Part.Size;
            WriteInt32(data, o + 0, 1000 + p);       // id
            WriteInt16(data, o + 4, 321);            // dps
            WriteInt16(data, o + 6, 2);              // slot
            data[o + 0xA] = 2;                       // label Red
            data[o + 0xC] = 15;                      // level
            data[o + 0xD] = 4;                       // rarity Legendary
            WriteInt16(data, o + 0x18, 77);          // ability 0 id
            WriteSingle(data, o + 0x2C, 1.5f);       // ability 0 value
        }

        return data; // rest of file stays zeros → part list ends at first Id == 0
    }

    private static void WriteInt32(byte[] d, long o, int v) => Array.Copy(BitConverter.GetBytes(v), 0, d, o, 4);
    private static void WriteInt16(byte[] d, long o, short v) => Array.Copy(BitConverter.GetBytes(v), 0, d, o, 2);
    private static void WriteSingle(byte[] d, long o, float v) => Array.Copy(BitConverter.GetBytes(v), 0, d, o, 4);

    [Fact]
    public void Load_ReadsAllFields()
    {
        var save = SaveDocument.Load(MakeSave());

        Assert.Equal(123456, save.Credits);
        Assert.Equal(9999999, save.Experience);
        Assert.Equal(42, save.Rank);

        for (int i = 0; i < SaveDocument.PlasticCount; i++)
            Assert.Equal((short)((i + 1) * 100), save.GetPlastic(i));

        Assert.Equal(PartCount, save.Parts.Count);

        var second = save.Parts[1];
        Assert.Equal(1001, second.Id);
        Assert.Equal(321, second.WeaponDps);
        Assert.Equal(2, second.Slot);
        Assert.Equal(PartLabel.Red, second.Label);
        Assert.Equal(15, second.Level);
        Assert.Equal(PartRarity.Legendary, second.Rarity);
        Assert.Equal(77, second.GetAbilityId(0));
        Assert.Equal(1.5f, second.GetAbilityValue(0));
    }

    [Fact]
    public void RoundTrip_EditsSurviveReLoad()
    {
        var save = SaveDocument.Load(MakeSave());

        save.Credits = 999_999_999;
        save.Rank = 500;
        save.SetPlastic(0, 30000);
        save.Parts[0].Level = 30;
        save.Parts[0].Label = PartLabel.Blue;
        save.Parts[2].SetAbilityValue(9, 12.75f);
        save.Parts[2].SetAbilityId(9, 1006);
        save.Parts[1].SetAbilityId(0, -1); // cleared skill slot must round-trip as -1

        var reloaded = SaveDocument.Load(save.ToFileBytes());

        Assert.Equal(999_999_999, reloaded.Credits);
        Assert.Equal(500, reloaded.Rank);
        Assert.Equal(30000, reloaded.GetPlastic(0));
        Assert.Equal(30, reloaded.Parts[0].Level);
        Assert.Equal(PartLabel.Blue, reloaded.Parts[0].Label);
        Assert.Equal(12.75f, reloaded.Parts[2].GetAbilityValue(9));
        Assert.Equal((short)1006, reloaded.Parts[2].GetAbilityId(9));
        Assert.Equal((short)-1, reloaded.Parts[1].GetAbilityId(0));
        Assert.Equal(PartCount, reloaded.Parts.Count);
    }

    [Fact]
    public void Rank_IsClampedToCap()
    {
        var save = SaveDocument.Load(MakeSave());

        save.Rank = 5000;

        Assert.Equal(SaveDocument.RankCap, save.Rank);
    }

    [Fact]
    public void ToFileBytes_DoesNotAliasInternalBuffer()
    {
        var save = SaveDocument.Load(MakeSave());
        byte[] file = save.ToFileBytes();

        save.Credits = 1;

        Assert.NotEqual(1, BitConverter.ToInt32(file, (int)SaveDocument.PlayerDataOffset));
    }

    [Fact]
    public void Load_TooSmall_ThrowsInvalidData()
    {
        var tiny = new byte[1024];

        Assert.Throws<InvalidDataException>(() => SaveDocument.Load(tiny));
    }

    [Fact]
    public void PartList_TerminatesAtFirstZeroId()
    {
        var data = MakeSave();
        // blank out the middle part so the list stops after part 0
        Array.Clear(data, (int)SaveDocument.PartsOffset + Part.Size, Part.Size);

        var save = SaveDocument.Load(data);

        Assert.Single(save.Parts);
    }

    [Fact]
    public void Proficiency_ValuesRoundTrip()
    {
        var save = SaveDocument.Load(MakeSave());

        save.SetProficiency(0, 654);   // in-progress value (Quad Slicer-like)
        save.SetProficiency(5, -1);    // mastered sentinel
        save.SetProficiency(SaveDocument.ProficiencyCount - 1, 123);

        var reloaded = SaveDocument.Load(save.ToFileBytes());

        Assert.Equal(654, reloaded.GetProficiency(0));
        Assert.Equal(-1, reloaded.GetProficiency(5));
        Assert.Equal(123, reloaded.GetProficiency(SaveDocument.ProficiencyCount - 1));
        Assert.Equal(0, reloaded.GetProficiency(30)); // untouched entries stay 0
    }

    [Fact]
    public void MarkProficiencyMastered_WritesMinusOneSentinel()
    {
        var save = SaveDocument.Load(MakeSave());
        save.SetProficiency(2, 1326);

        save.MarkProficiencyMastered(2);
        Assert.Equal(-1, save.GetProficiency(2));

        Assert.Equal(-1, SaveDocument.Load(save.ToFileBytes()).GetProficiency(2));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(60)]
    [InlineData(int.MaxValue)]
    public void Proficiency_IndexOutOfRange_Throws(int index)
    {
        var save = SaveDocument.Load(MakeSave());

        Assert.Throws<ArgumentOutOfRangeException>(() => save.GetProficiency(index));
        Assert.Throws<ArgumentOutOfRangeException>(() => save.SetProficiency(index, 1));
    }
}

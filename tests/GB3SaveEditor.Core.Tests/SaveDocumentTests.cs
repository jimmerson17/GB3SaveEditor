using System;
using System.IO;
using System.Linq;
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

    [Fact]
    public void StarFlagOffset_DerivedFromAbilityIdForCalibratedRange()
    {
        Assert.Equal(0x1CF6E, SaveDocument.StarFlagOffset(169)); // Quad Slicer
        Assert.Equal(0x1CF71, SaveDocument.StarFlagOffset(170)); // Slash Rave
        Assert.Equal(0x1CF6B, SaveDocument.StarFlagOffset(168));
    }

    [Fact]
    public void StarSkill_WritesTwoAtDerivedOffset()
    {
        var save = SaveDocument.Load(MakeSave());
        save.StarSkill(169);
        Assert.Equal(2, save.GetSkillStarFlag(169));
        Assert.Equal(0, save.GetSkillStarFlag(170));
    }

    [Fact]
    public void StarFlagOffset_OutsideCalibratedRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SaveDocument.StarFlagOffset(100));
        Assert.Throws<ArgumentOutOfRangeException>(() => SaveDocument.StarFlagOffset(300));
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
    public void DamageTypeLabel_RoundTrips()
    {
        var record = new byte[Part.Size];
        record[0xB] = 0xFF;
        var part = new Part(record);

        Assert.Equal((byte)0xFF, part.DamageTypeLabel); // the game's "Bonus Damage" byte

        part.DamageTypeLabel = Part.DamageTypeProminence;
        Assert.Equal((byte)0x01, part.DamageTypeLabel);
        part.DamageTypeLabel = Part.DamageTypeDissolve;
        Assert.Equal((byte)0x04, part.DamageTypeLabel);
        part.DamageTypeLabel = Part.DamageTypeBonus;
        Assert.Equal((byte)0xFF, part.DamageTypeLabel);
        Assert.Equal(0, record[0xC]); // level byte must be untouched (0x0C follows 0x0B)
    }

    private static SaveDocument MakeDocWithBuild()
    {
        var bytes = new byte[(int)SaveDocument.MinimumSize + 0x244 + 7 * 0x80];
        // parts array at PartsOffset: equip target is the SECOND Heat Shotel (Slot 804)
        int po = (int)SaveDocument.PartsOffset;
        void WritePart(int index, int id, short slot, byte level)
        {
            int o = po + index * Part.Size;
            BitConverter.GetBytes(id).CopyTo(bytes, o);
            BitConverter.GetBytes(slot).CopyTo(bytes, o + 6);
            bytes[o + 12] = level;
        }
        WritePart(0, 112040, 16, 5);   // head
        WritePart(1, 11202, 788, 1);   // heat shotel copy #1
        WritePart(2, 11202, 804, 9);   // heat shotel copy #2 (equipped)
        // option part (not in parts array): long-range slot
        void WriteSlot(long off, int id, short key)
        {
            BitConverter.GetBytes(id).CopyTo(bytes, (int)off);
            BitConverter.GetBytes(key).CopyTo(bytes, (int)off + 4);
        }
        long b = SaveDocument.BuildOffset;
        WriteSlot(b + 0 * 0x74, 112040, 16);
        WriteSlot(b + 1 * 0x74, 100121, 179);   // body: owned id absent from parts array
        WriteSlot(b + 2 * 0x74, -1, -1);        // arms: empty
        WriteSlot(b + 3 * 0x74, 114084, 256);
        WriteSlot(b + 4 * 0x74, 111105, 359);
        long w = b + 0x244;
        WriteSlot(w + 0 * 0x80, 10502, 166);
        WriteSlot(w + 1 * 0x80, 11202, 804);    // equipped heat shotel
        WriteSlot(w + 2 * 0x80, 12111, 898);
        WriteSlot(w + 3 * 0x80, 13016, 55);     // option part, not in parts array
        for (int i = 4; i < 7; i++) WriteSlot(w + i * 0x80, -1, -1);
        return SaveDocument.Load(bytes);
    }

    [Fact]
    public void Equipped_ResolvesExactPartInstanceAmongDuplicates()
    {
        var doc = MakeDocWithBuild();
        var slots = doc.GetEquippedParts();
        Assert.Equal(12, slots.Count);

        var head = slots[0];
        Assert.Equal("Head", head.Category);
        Assert.Equal(112040, head.PartId);
        Assert.NotNull(head.Part);
        Assert.Equal((byte)5, head.Part!.Level);

        var melee = slots[6];
        Assert.Equal("Weapon melee", melee.Category);
        Assert.Equal(11202, melee.PartId);
        Assert.Equal((short)804, melee.SlotKey);
        Assert.NotNull(melee.Part);
        Assert.Equal((short)804, melee.Part!.Slot);
        Assert.Equal((byte)9, melee.Part.Level);
    }

    [Fact]
    public void Equipped_HandlesEmptyAndUnresolvedSlots()
    {
        var doc = MakeDocWithBuild();
        var slots = doc.GetEquippedParts();
        Assert.True(slots[2].IsEmpty);              // arms: id -1
        Assert.True(slots[1].Part is null);         // body: id not owned
        Assert.Equal((short)179, slots[1].SlotKey);
        Assert.True(slots[8].Part is null);        // option equipment part not in parts array
        Assert.False(slots[8].IsEmpty);
        Assert.Equal("Option equipment 1", slots[8].Category);
        Assert.Equal("Weapon long range", slots[5].Category);
        Assert.Equal("Option equipment 4", slots[12 - 1].Category);
        Assert.True(slots[11].IsEmpty);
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

    [Fact]
    public void PartCategories_MapIdsToSlots()
    {
        Assert.Equal("Weapon long range", PartCategories.For(10502));   // Mega Gatling Gun
        Assert.Equal("Weapon melee", PartCategories.For(11202));        // Heat Shotel
        Assert.Equal("Shield", PartCategories.For(12111));              // Shield (Unicorn)
        Assert.Equal("Option equipment", PartCategories.For(13016));    // Mega Particle Cannon
        Assert.Equal("Head", PartCategories.For(112040));               // Astray Blue Frame
        Assert.Equal("Body", PartCategories.For(100121));               // GM Command
        Assert.Equal("Arms", PartCategories.For(107032));               // Master Gundam
        Assert.Equal("Legs", PartCategories.For(114084));               // 00 Seven Sword/G
        Assert.Equal("Backpack", PartCategories.For(111105));           // Strike Freedom
        Assert.Null(PartCategories.For(100003));                        // unobserved digit 3
    }

    [Fact]
    public void EquipCandidates_KeepEveryOwnedInstance()
    {
        var doc = MakeDocWithBuild();
        var melee = doc.GetEquipCandidates("Weapon melee");
        Assert.Equal(2, melee.Count);            // both Heat Shotel copies listed
        Assert.All(melee, p => Assert.Equal(11202, p.Id));
        Assert.Equal(new short[] { 788, 804 }, melee.Select(p => p.Slot).OrderBy(s => s));
        Assert.Single(doc.GetEquipCandidates("Head"));
        Assert.Empty(doc.GetEquipCandidates("Legs"));
    }

    [Fact]
    public void SetEquipped_WritesPartInstanceAndCanUnequip()
    {
        var doc = MakeDocWithBuild();
        var shotelCopy1 = doc.Parts.First(p => p.Id == 11202 && p.Slot == 788);

        Assert.True(doc.TrySetEquipped("Weapon melee", shotelCopy1));
        var melee = doc.GetEquippedParts().First(s => s.Category == "Weapon melee");
        Assert.Equal(788, melee.SlotKey);
        Assert.Same(shotelCopy1, melee.Part);

        Assert.True(doc.TrySetEquipped("Head", null));
        Assert.True(doc.GetEquippedParts().First(s => s.Category == "Head").IsEmpty);

        Assert.False(doc.TrySetEquipped("Nope", null));
    }
}

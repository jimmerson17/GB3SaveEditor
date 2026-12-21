using GB3SaveEditor.Core;
using Xunit;

namespace GB3SaveEditor.Core.Tests;

public class AbilityNamesTests
{
    [Fact]
    public void StatAbility_ResolvesName()
    {
        Assert.Equal("Durability", AbilityNames.GetName(400));
        Assert.Equal("Thruster capacity", AbilityNames.GetName(460));
    }

    [Fact]
    public void Mastery_ResolvesName()
    {
        Assert.Equal("Rifle mastery", AbilityNames.GetName(1100));
    }

    [Fact]
    public void SpecialSkill_ResolvesName()
    {
        Assert.Equal("AGE system", AbilityNames.GetName(2100));
        Assert.Equal("8 （Hachi）", AbilityNames.GetName(2540));
    }

    [Fact]
    public void UnknownId_ReturnsNull()
    {
        Assert.Null(AbilityNames.GetName(32000));
        Assert.Equal("Ability 32000", AbilityNames.GetDisplayName(32000));
    }

    [Fact]
    public void FindId_ExactName_ReturnsAbilityId()
    {
        Assert.Equal(1006, AbilityNames.FindId("Saber DPS"));
    }

    [Fact]
    public void FindId_IgnoresCaseAndWhitespace()
    {
        Assert.Equal(1006, AbilityNames.FindId("  saber dps  "));
    }

    [Fact]
    public void FindId_UnknownOrBlankName_ReturnsNull()
    {
        Assert.Null(AbilityNames.FindId("definitely not a real skill"));
        Assert.Null(AbilityNames.FindId("   "));
        Assert.Null(AbilityNames.FindId(null));
    }

    [Fact]
    public void Table_HasManyEntries()
    {
        Assert.True(AbilityNames.All.Count > 300);
    }
}

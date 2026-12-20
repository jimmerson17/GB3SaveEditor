using GB3SaveEditor.Core;
using Xunit;

namespace GB3SaveEditor.Core.Tests;

public class PartNamesTests
{
    [Fact]
    public void WeaponId_ResolvesName()
    {
        Assert.Equal("Beam Gun", PartNames.GetName(10105));
    }

    [Fact]
    public void BodyId_ResolvesName()
    {
        Assert.Equal("GM Command", PartNames.GetName(100121));
    }

    [Fact]
    public void UnknownId_ReturnsNull()
    {
        Assert.Null(PartNames.GetName(9_999_999));
        Assert.Equal("Part 9999999", PartNames.GetDisplayName(9_999_999));
    }

    [Fact]
    public void Table_HasManyEntries()
    {
        Assert.True(PartNames.All.Count > 2000);
    }
}

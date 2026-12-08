using Pos.Kernel.Time;

namespace Pos.Kernel.Tests;

public class BusinessTimeZoneTests
{
    [Theory]
    [InlineData("America/Guatemala")]
    [InlineData("America/Bogota")]
    [InlineData("Etc/UTC")]
    public void Parse_IanaId_Succeeds(string id)
    {
        var result = BusinessTimeZone.Parse(id);

        Assert.True(result.IsSuccess);
        Assert.Equal(id, result.Value.Id);
    }

    [Theory]
    [InlineData("Central America Standard Time")]
    [InlineData("America/Nowhere")]
    [InlineData("america/guatemala")]
    [InlineData("AMERICA/GUATEMALA")]
    [InlineData("America/Guatemala ")]
    [InlineData("../Asia/Tokyo")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Parse_NotAnIanaId_Fails(string? id)
    {
        var result = BusinessTimeZone.Parse(id);

        Assert.False(result.IsSuccess);
        Assert.Equal(BusinessTimeZone.InvalidId, result.Error.Code);
    }
}

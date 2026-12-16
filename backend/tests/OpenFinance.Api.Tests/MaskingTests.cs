using OpenFinance.Api.Services;

namespace OpenFinance.Api.Tests;

public class MaskingTests
{
    [Theory]
    [InlineData("0001/12345-6", "****45-6")]
    [InlineData("1234", "****")]
    [InlineData(null, null)]
    public void MaskNumber_ShowsOnlyLastFourCharacters(string? number, string? expected)
    {
        Assert.Equal(expected, Masking.MaskNumber(number));
    }
}

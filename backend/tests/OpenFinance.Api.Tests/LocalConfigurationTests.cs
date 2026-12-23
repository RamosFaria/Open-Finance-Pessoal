using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Tests;

public class LocalConfigurationTests
{
    [Fact]
    public void ParseItemIds_SplitsCommaSeparatedValues()
    {
        var ids = LocalConfiguration.ParseItemIds(" aaa , bbb;ccc ");

        Assert.Equal(["aaa", "bbb", "ccc"], ids);
    }

    [Fact]
    public void ParseItemIds_ReturnsEmpty_WhenBlank()
    {
        Assert.Empty(LocalConfiguration.ParseItemIds(null));
        Assert.Empty(LocalConfiguration.ParseItemIds("  "));
    }

    [Fact]
    public void LoadDotEnv_DoesNotOverrideExistingEnvironmentVariable()
    {
        var path = Path.Combine(Path.GetTempPath(), $"openfinance-env-{Guid.NewGuid():N}.env");
        File.WriteAllText(path, "OPENFINANCE_TEST_KEY=from-file\n");
        Environment.SetEnvironmentVariable("OPENFINANCE_TEST_KEY", "already-set");

        try
        {
            LocalConfiguration.LoadDotEnv(path);
            Assert.Equal("already-set", Environment.GetEnvironmentVariable("OPENFINANCE_TEST_KEY"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("OPENFINANCE_TEST_KEY", null);
            File.Delete(path);
        }
    }
}

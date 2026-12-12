using QTKD.Tests.Integration;

namespace QTKD.Tests.Unit;

public sealed class TestDatabaseGuardTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateTestConnectionString_RejectsMissingConnectionString(string? connectionString)
    {
        Assert.Throws<InvalidOperationException>(() =>
            QtkdWebApplicationFactory.ValidateTestConnectionString(connectionString));
    }

    [Theory]
    [InlineData("Host=localhost;Port=5432;Database=qtkd_dev;Username=postgres;Password=dummy")]
    [InlineData("Host=localhost;Port=5432;Database=latest;Username=postgres;Password=dummy")]
    [InlineData("Host=localhost;Port=5432;Database=contest;Username=postgres;Password=dummy")]
    [InlineData("Host=localhost;Port=5432;Database=qtkd_test_other;Username=postgres;Password=dummy")]
    public void ValidateTestConnectionString_RejectsNonExactTestDatabaseNames(string connectionString)
    {
        Assert.Throws<InvalidOperationException>(() =>
            QtkdWebApplicationFactory.ValidateTestConnectionString(connectionString));
    }

    [Fact]
    public void ValidateTestConnectionString_AcceptsExactQtkdTestDatabase()
    {
        var conn = "Host=localhost;Port=5432;Database=qtkd_test;Username=postgres;Password=dummy";

        var validated = QtkdWebApplicationFactory.ValidateTestConnectionString(conn);

        Assert.Contains("Database=qtkd_test", validated, StringComparison.OrdinalIgnoreCase);
    }
}

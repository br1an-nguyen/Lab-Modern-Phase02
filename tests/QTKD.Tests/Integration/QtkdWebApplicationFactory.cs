using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QTKD.Api.Data;

namespace QTKD.Tests.Integration;

public sealed class QtkdWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string RequiredTestDatabaseName = "qtkd_test";

    public string ConnectionString { get; }

    public QtkdWebApplicationFactory()
    {
        ConnectionString = ResolveTestConnectionString();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Qtkd", ConnectionString);
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        await db.Database.MigrateAsync();
        await ResetDatabaseAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE TABLE
                public."ContractAttachments",
                public."PriceItems",
                public."PriceLists",
                public."Contracts",
                public."Customers"
            RESTART IDENTITY CASCADE;
            """);
    }

    public QtkdDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<QtkdDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        return new QtkdDbContext(options);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
    }

    public static string ValidateTestConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Chưa cấu hình chuỗi kết nối kiểm thử ConnectionStrings:QtkdTest. " +
                "Hãy đặt biến môi trường ConnectionStrings__QtkdTest hoặc User Secrets cho project tests/QTKD.Tests " +
                $"trỏ tới đúng database '{RequiredTestDatabaseName}'. Không tự suy ra từ ConnectionStrings:Qtkd của môi trường phát triển.");
        }

        var csb = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(csb.Database, RequiredTestDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Database kiểm thử '{csb.Database}' không hợp lệ. " +
                $"Chỉ chấp nhận đúng tên database '{RequiredTestDatabaseName}' để tránh xóa nhầm dữ liệu (như 'qtkd_dev' hoặc 'latest').");
        }

        return csb.ConnectionString;
    }

    private static string ResolveTestConnectionString()
    {
        var config = new ConfigurationBuilder()
            .AddUserSecrets<QtkdWebApplicationFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        return ValidateTestConnectionString(config.GetConnectionString("QtkdTest"));
    }
}

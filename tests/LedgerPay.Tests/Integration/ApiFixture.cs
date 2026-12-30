using LedgerPay.Infrastructure;
using LedgerPay.Tests.Integration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace LedgerPay.Tests.Integration;

/// <summary>Runs the API against a real PostgreSQL, in a new database that is dropped at the end.</summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private const string Variable = "LEDGERPAY_TEST_CONNECTION";

    private readonly string? _connectionString = Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } server
        ? new NpgsqlConnectionStringBuilder(server) { Database = $"ledgerpay_test_{Guid.NewGuid():N}" }.ConnectionString
        : null;

    private WebApplicationFactory<Program>? _factory;

    public HttpClient CreateClient()
    {
        Assert.SkipWhen(_factory is null, $"Set {Variable} to run the integration tests.");
        return _factory.CreateClient();
    }

    public LedgerPayDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<LedgerPayDbContext>().UseNpgsql(_connectionString).Options);

    // "Testing" keeps the developer's user secrets, and so their database, out of the tests.
    public static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:LedgerPay", connectionString));

    public async ValueTask InitializeAsync()
    {
        if (_connectionString is null)
            return;

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
        _factory = CreateFactory(_connectionString);
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is null)
            return;

        await _factory.DisposeAsync();
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
    }
}

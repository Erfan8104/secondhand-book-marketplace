using BookMarketplace.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BookMarketplace.Tests.Integration.Support;

public sealed class ApiFixture : IAsyncLifetime
{
    public ApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        TestSettings.ApplyEnvironment(TestSettings.GetTestConnectionString());

        Factory = new ApiFactory();

        await using var scope = Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MarketplaceDbContext>();

        // Last line of defence before dropping anything.
        TestSettings.EnsureIsTestDatabase(
            db.Database.GetDbConnection().Database);

        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }
    }

    // Cookies are handled manually in the tests (see ApiHelpers),
    // so we can replay old tokens and simulate a thief.
    public HttpClient CreateClient() => Factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });

    public async Task<T> QueryDbAsync<T>(
        Func<MarketplaceDbContext, Task<T>> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<MarketplaceDbContext>();

        return await query(db);
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
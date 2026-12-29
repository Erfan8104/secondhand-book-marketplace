using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BookMarketplace.Tests.Integration.Support;

internal static class TestSettings
{
    // A fixed key that exists only in tests. It is not a real secret.
    private const string TestJwtSecretKey =
        "test-only-signing-key-do-not-use-anywhere-else-0123456789";

    public static string GetTestConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<ApiFixture>()
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration["ConnectionStrings:Test"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:Test' is missing. " +
                "Set it with 'dotnet user-secrets' on the test project " +
                "or with the ConnectionStrings__Test environment variable.");
        }

        EnsureIsTestDatabase(
            new NpgsqlConnectionStringBuilder(connectionString).Database);

        return connectionString;
    }

    // The test run drops and recreates the database.
    // This check makes sure it can never be a real one.
    public static void EnsureIsTestDatabase(string? databaseName)
    {
        if (databaseName is null ||
            !databaseName.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Refusing to run tests against database '{databaseName}'. " +
                "The test database name must end with '_test'.");
        }
    }

    public static void ApplyEnvironment(string connectionString)
    {
        // Environment variables win over appsettings.json and user secrets,
        // so the app under test cannot accidentally use the development database.
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Default",
            connectionString);

        Environment.SetEnvironmentVariable(
            "Jwt__SecretKey",
            TestJwtSecretKey);
                // Uploaded test images go to a temporary folder.
        Environment.SetEnvironmentVariable(
            "Storage__ImagesPath",
            Path.Combine(Path.GetTempPath(), "book-marketplace-test-images"));
    }
}
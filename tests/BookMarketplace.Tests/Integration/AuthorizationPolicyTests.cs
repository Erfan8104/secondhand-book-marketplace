using System.Net;
using BookMarketplace.Domain.Entities;
using BookMarketplace.Domain.Enums;
using BookMarketplace.Infrastructure.Persistence;
using BookMarketplace.Tests.Integration.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BookMarketplace.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class AuthorizationPolicyTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.CreateClient();

    [Theory]
    [InlineData("authenticated")]
    [InlineData("seller")]
    [InlineData("admin")]
    public async Task Anonymous_IsRejectedEverywhere(string endpoint)
    {
        var response = await _client.GetWithCookiesAsync(
            $"/test-probe/{endpoint}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(UserRole.Customer, "authenticated", HttpStatusCode.OK)]
    [InlineData(UserRole.Customer, "seller", HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Customer, "admin", HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Seller, "authenticated", HttpStatusCode.OK)]
    [InlineData(UserRole.Seller, "seller", HttpStatusCode.OK)]
    [InlineData(UserRole.Seller, "admin", HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Admin, "authenticated", HttpStatusCode.OK)]
    [InlineData(UserRole.Admin, "seller", HttpStatusCode.OK)]
    [InlineData(UserRole.Admin, "admin", HttpStatusCode.OK)]
    public async Task Access_DependsOnRole(
        UserRole role,
        string endpoint,
        HttpStatusCode expected)
    {
        var session = await CreateUserAndLoginAsync(role);

        var response = await _client.GetWithCookiesAsync(
            $"/test-probe/{endpoint}",
            session.AccessCookie);

        Assert.Equal(expected, response.StatusCode);
    }

    // Public registration can only create Customers, so users with other
    // roles are inserted directly into the database.
    private async Task<Session> CreateUserAndLoginAsync(UserRole role)
    {
        var phone = ApiHelpers.NewLocalPhone();

        using (var scope = fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<MarketplaceDbContext>();

            var hasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<User>>();

            var user = new User
            {
                FullName = "Role Test",
                PhoneNumber = ApiHelpers.ToE164(phone),
                Role = role
            };

            user.PasswordHash = hasher.HashPassword(
                user,
                ApiHelpers.StrongPassword);

            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var response = await _client.LoginAsync(
            phone,
            ApiHelpers.StrongPassword);

        response.EnsureSuccessStatusCode();

        return ApiHelpers.ReadSession(response);
    }
}
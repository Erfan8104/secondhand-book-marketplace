using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookMarketplace.Application.Auth.DTOs;
using BookMarketplace.Tests.Integration.Support;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookMarketplace.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class AuthEndpointsTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.CreateClient();

    // ---------- Register ----------

    [Fact]
    public async Task Register_WithValidData_ReturnsCreated_AndSetsHttpOnlyCookies()
    {
        var phone = ApiHelpers.NewLocalPhone();

        var response = await _client.PostJsonAsync(
            "/api/auth/register",
            new
            {
                fullName = "Ali Test",
                phoneNumber = phone,
                password = ApiHelpers.StrongPassword
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var cookies = response.Headers.GetValues("Set-Cookie").ToList();
        Assert.Equal(2, cookies.Count);
        Assert.All(cookies, c =>
            Assert.Contains("httponly", c, StringComparison.OrdinalIgnoreCase));
        Assert.All(cookies, c =>
            Assert.Contains("samesite=lax", c, StringComparison.OrdinalIgnoreCase));

        var body = await response.Content.ReadAsStringAsync();

        // Tokens must live only in cookies, never in the JSON body.
        Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase);

        var user = JsonSerializer.Deserialize<UserResponse>(
            body,
            JsonSerializerOptions.Web);

        Assert.NotNull(user);
        Assert.Equal(ApiHelpers.ToE164(phone), user.PhoneNumber);
        Assert.Equal("Customer", user.Role);
    }

    [Fact]
    public async Task Register_WithRoleInBody_StillCreatesCustomer()
    {
        var response = await _client.PostJsonAsync(
            "/api/auth/register",
            new
            {
                fullName = "Sneaky User",
                phoneNumber = ApiHelpers.NewLocalPhone(),
                password = ApiHelpers.StrongPassword,
                role = "Admin"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();

        Assert.Equal("Customer", user!.Role);
    }

    [Fact]
    public async Task Register_WithSamePhoneInAnotherFormat_ReturnsConflict()
    {
        var registered = await _client.RegisterAsync();

        var response = await _client.PostJsonAsync(
            "/api/auth/register",
            new
            {
                fullName = "Other User",
                phoneNumber = "+98 " + registered.Phone[1..],
                password = ApiHelpers.StrongPassword
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("12345", "Test-Password-123")]
    [InlineData("", "Test-Password-123")]
    [InlineData("09121234567", "short")]
    public async Task Register_WithInvalidInput_ReturnsBadRequest(
        string phone,
        string password)
    {
        var response = await _client.PostJsonAsync(
            "/api/auth/register",
            new { fullName = "Test User", phoneNumber = phone, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- Me ----------

    [Fact]
    public async Task Me_WithoutCookie_ReturnsUnauthorized()
    {
        var response = await _client.GetWithCookiesAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithAccessCookie_ReturnsCurrentUser()
    {
        var registered = await _client.RegisterAsync();

        var response = await _client.GetWithCookiesAsync(
            "/api/auth/me",
            registered.Session.AccessCookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();

        Assert.Equal(registered.User.Id, user!.Id);
    }

    [Fact]
    public async Task Me_WithTamperedToken_ReturnsUnauthorized()
    {
        var registered = await _client.RegisterAsync();

        var response = await _client.GetWithCookiesAsync(
            "/api/auth/me",
            registered.Session.AccessCookie + "x");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Login ----------

    [Fact]
    public async Task Login_WithCorrectPassword_AcceptsPersianDigits()
    {
        var registered = await _client.RegisterAsync();

        var response = await _client.LoginAsync(
            ApiHelpers.ToPersianDigits(registered.Phone),
            registered.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(ApiHelpers.ReadSession(response));
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrUnknownPhone_ReturnsSameError()
    {
        var registered = await _client.RegisterAsync();

        var wrongPassword = await _client.LoginAsync(
            registered.Phone,
            "Wrong-Password-1");

        var unknownPhone = await _client.LoginAsync(
            ApiHelpers.NewLocalPhone(),
            "Wrong-Password-1");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownPhone.StatusCode);

        // The same message hides which phone numbers are registered.
        Assert.Equal(
            await ApiHelpers.ReadDetailAsync(wrongPassword),
            await ApiHelpers.ReadDetailAsync(unknownPhone));
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_LocksAccount()
    {
        var registered = await _client.RegisterAsync();

        for (var i = 0; i < 5; i++)
        {
            var failed = await _client.LoginAsync(
                registered.Phone,
                "Wrong-Password-1");

            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var locked = await _client.LoginAsync(
            registered.Phone,
            "Wrong-Password-1");

        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.True(locked.Headers.Contains("Retry-After"));

        // Even the correct password is refused while the account is locked.
        var correctButLocked = await _client.LoginAsync(
            registered.Phone,
            registered.Password);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            correctButLocked.StatusCode);
    }

    // ---------- Refresh ----------

    [Fact]
    public async Task Refresh_IssuesNewCookies_AndOldTokenIsRejected()
    {
        var registered = await _client.RegisterAsync();
        var first = registered.Session;

        var refreshed = await _client.PostJsonAsync(
            "/api/auth/refresh",
            cookies: first.RefreshCookie);

        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);

        var second = ApiHelpers.ReadSession(refreshed);
        Assert.NotEqual(first.RefreshCookie, second.RefreshCookie);

        // A token can be used only once.
        var replay = await _client.PostJsonAsync(
            "/api/auth/refresh",
            cookies: first.RefreshCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task Refresh_WhenOldTokenIsReused_RevokesTheNewTokenToo()
    {
        var registered = await _client.RegisterAsync();
        var first = registered.Session;

        var refreshed = await _client.PostJsonAsync(
            "/api/auth/refresh",
            cookies: first.RefreshCookie);

        var second = ApiHelpers.ReadSession(refreshed);

        // The old token is presented again: it may have been stolen.
        await _client.PostJsonAsync(
            "/api/auth/refresh",
            cookies: first.RefreshCookie);

        var afterTheft = await _client.PostJsonAsync(
            "/api/auth/refresh",
            cookies: second.RefreshCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, afterTheft.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_ReturnsUnauthorized()
    {
        var response = await _client.PostJsonAsync("/api/auth/refresh");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Logout ----------

    [Fact]
    public async Task Logout_ClearsCookies_AndRevokesRefreshToken()
    {
        var registered = await _client.RegisterAsync();

        var logout = await _client.PostJsonAsync(
            "/api/auth/logout",
            cookies: registered.Session.CookieHeader);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal("access_token=", ApiHelpers.FindCookie(logout, "access_token"));
        Assert.Equal("refresh_token=", ApiHelpers.FindCookie(logout, "refresh_token"));

        var refresh = await _client.PostJsonAsync(
            "/api/auth/refresh",
            cookies: registered.Session.RefreshCookie);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    // ---------- Storage ----------

    [Fact]
    public async Task Secrets_AreNotStoredInPlainText()
    {
        var registered = await _client.RegisterAsync();
        var rawToken = registered.Session.RawRefreshToken;
        var userId = registered.User.Id;

        var (rawTokenStored, tokenCount, passwordHash) =
            await fixture.QueryDbAsync(async db => (
                await db.RefreshTokens.AnyAsync(t => t.TokenHash == rawToken),
                await db.RefreshTokens.CountAsync(t => t.UserId == userId),
                (await db.Users.SingleAsync(u => u.Id == userId)).PasswordHash));

        Assert.False(rawTokenStored);
        Assert.Equal(1, tokenCount);
        Assert.NotEqual(registered.Password, passwordHash);
        Assert.DoesNotContain(registered.Password, passwordHash);
    }
}
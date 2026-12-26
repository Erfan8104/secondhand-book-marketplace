using System.Net.Http.Json;
using System.Text.Json;
using BookMarketplace.Api.Auth;
using BookMarketplace.Application.Auth.DTOs;

namespace BookMarketplace.Tests.Integration.Support;

// The two auth cookies as "name=value" strings, ready for a Cookie header.
public sealed record Session(string AccessCookie, string RefreshCookie)
{
    public string CookieHeader => $"{AccessCookie}; {RefreshCookie}";

    public string RawRefreshToken =>
        RefreshCookie[(RefreshCookie.IndexOf('=') + 1)..];
}

public sealed record RegisteredUser(
    UserResponse User,
    string Phone,
    string Password,
    Session Session);

public static class ApiHelpers
{
    public const string StrongPassword = "Test-Password-123";

    // Random local number like 09123456789 (unique per test).
    public static string NewLocalPhone() =>
        "09" + Random.Shared.NextInt64(0, 1_000_000_000).ToString("D9");

    public static string ToE164(string localPhone) => "+98" + localPhone[1..];

    public static string ToPersianDigits(string value) =>
        string.Concat(value.Select(c =>
            char.IsAsciiDigit(c) ? (char)('\u06F0' + (c - '0')) : c));

    public static Task<HttpResponseMessage> PostJsonAsync(
        this HttpClient client,
        string url,
        object? body = null,
        string? cookies = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (cookies is not null)
        {
            request.Headers.Add("Cookie", cookies);
        }

        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> GetWithCookiesAsync(
        this HttpClient client,
        string url,
        string? cookies = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);

        if (cookies is not null)
        {
            request.Headers.Add("Cookie", cookies);
        }

        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> LoginAsync(
        this HttpClient client,
        string phone,
        string password) =>
        client.PostJsonAsync(
            "/api/auth/login",
            new { phoneNumber = phone, password });

    public static async Task<RegisteredUser> RegisterAsync(
        this HttpClient client,
        string? phone = null,
        string password = StrongPassword)
    {
        phone ??= NewLocalPhone();

        var response = await client.PostJsonAsync(
            "/api/auth/register",
            new { fullName = "Test User", phoneNumber = phone, password });

        response.EnsureSuccessStatusCode();

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();

        return new RegisteredUser(
            user!,
            phone,
            password,
            ReadSession(response));
    }

    // Returns "name=value" of a Set-Cookie header, or null if it is absent.
    public static string? FindCookie(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return null;
        }

        foreach (var value in values)
        {
            if (!value.StartsWith(name + "=", StringComparison.Ordinal))
            {
                continue;
            }

            var end = value.IndexOf(';');

            return end < 0 ? value : value[..end];
        }

        return null;
    }

    public static Session ReadSession(HttpResponseMessage response)
    {
        var access = FindCookie(response, AuthCookies.AccessToken) ??
            throw new InvalidOperationException(
                "The response has no access token cookie.");

        var refresh = FindCookie(response, AuthCookies.RefreshToken) ??
            throw new InvalidOperationException(
                "The response has no refresh token cookie.");

        return new Session(access, refresh);
    }

    public static async Task<string> ReadDetailAsync(
        HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("detail")
            .GetString() ?? string.Empty;
    }
}
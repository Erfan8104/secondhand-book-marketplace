using BookMarketplace.Application.Auth.DTOs;

namespace BookMarketplace.Api.Auth;

public static class AuthCookies
{
    public const string AccessToken = "access_token";

    public const string RefreshToken = "refresh_token";

    private const string AccessTokenPath = "/";

    // The refresh token is only sent to the auth endpoints.
    private const string RefreshTokenPath = "/api/auth";

    public static void Append(
        HttpResponse response,
        AuthTokens tokens,
        bool secure)
    {
        response.Cookies.Append(
            AccessToken,
            tokens.AccessToken,
            CreateOptions(
                AccessTokenPath,
                secure,
                tokens.AccessTokenExpiresAtUtc));

        response.Cookies.Append(
            RefreshToken,
            tokens.RefreshToken,
            CreateOptions(
                RefreshTokenPath,
                secure,
                tokens.RefreshTokenExpiresAtUtc));
    }

    public static void Clear(HttpResponse response, bool secure)
    {
        response.Cookies.Delete(
            AccessToken,
            CreateOptions(AccessTokenPath, secure, null));

        response.Cookies.Delete(
            RefreshToken,
            CreateOptions(RefreshTokenPath, secure, null));
    }

    private static CookieOptions CreateOptions(
        string path,
        bool secure,
        DateTime? expiresAtUtc) => new()
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = SameSiteMode.Lax,
        Path = path,
        Expires = expiresAtUtc is { } expires
            ? new DateTimeOffset(
                DateTime.SpecifyKind(expires, DateTimeKind.Utc))
            : null
    };
}
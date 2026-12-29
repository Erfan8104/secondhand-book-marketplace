using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BookMarketplace.Domain.Enums;
using BookMarketplace.Tests.Integration.Support;
using Microsoft.EntityFrameworkCore;

namespace BookMarketplace.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class CatalogEndpointsTests(ApiFixture fixture)
{
    private static readonly byte[] TinyJpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0];

    private readonly HttpClient _client = fixture.CreateClient();

    [Fact]
    public async Task Customer_CannotCreateBook_UntilBecomingSeller()
    {
        var categoryId = await CreateCategoryAsync();
        var user = await _client.RegisterAsync();

        var before = await CreateBookAsync(user.Session, categoryId);
        Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);

        var seller = await UpgradeAsync(user.Session);

        var after = await CreateBookAsync(seller, categoryId);
        Assert.Equal(HttpStatusCode.Created, after.StatusCode);
    }

    [Fact]
    public async Task Search_FindsPersianText_AndHidesUnpublished()
    {
        var categoryId = await CreateCategoryAsync();
        var seller = await NewSellerAsync();
        var title = $"کتاب یکتا {Guid.NewGuid():N}";
        var id = await ReadIdAsync(
            await CreateBookAsync(seller, categoryId, title));

        // Arabic yeh and kaf in the query must still match.
        var query = title.Replace('ی', 'ي').Replace('ک', 'ك');
        var url =
            $"/api/books?categoryId={categoryId}&q={Uri.EscapeDataString(query)}";

        Assert.Equal(1, await CountAsync(url));

        var hide = await SendAsync(
            HttpMethod.Put,
            $"/api/books/{id}/publication",
            seller,
            JsonContent.Create(new { isPublished = false }));

        Assert.Equal(HttpStatusCode.NoContent, hide.StatusCode);
        Assert.Equal(0, await CountAsync(url));
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await _client.GetAsync($"/api/books/{id}")).StatusCode);
    }

    [Fact]
    public async Task Search_IncludesSubcategories_AndSortsByPrice()
    {
        var parent = await CreateCategoryAsync();
        var child = await CreateCategoryAsync(parent);
        var seller = await NewSellerAsync();

        await CreateBookAsync(seller, parent, price: 300);
        await CreateBookAsync(seller, child, price: 100);

        var json = await ReadJsonAsync(await _client.GetAsync(
            $"/api/books?categoryId={parent}&sort=PriceAsc"));

        var prices = json.GetProperty("items").EnumerateArray()
            .Select(b => b.GetProperty("price").GetDecimal())
            .ToArray();

        Assert.Equal([100m, 300m], prices);
    }

    [Fact]
    public async Task OtherSeller_CannotDeleteBook_OwnerCan()
    {
        var categoryId = await CreateCategoryAsync();
        var owner = await NewSellerAsync();
        var other = await NewSellerAsync();
        var id = await ReadIdAsync(await CreateBookAsync(owner, categoryId));

        var forbidden = await SendAsync(
            HttpMethod.Delete, $"/api/books/{id}", other);
        var deleted = await SendAsync(
            HttpMethod.Delete, $"/api/books/{id}", owner);

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await _client.GetAsync($"/api/books/{id}")).StatusCode);
    }

    [Fact]
    public async Task Images_AreValidatedByContent_AndLimited()
    {
        var categoryId = await CreateCategoryAsync();
        var seller = await NewSellerAsync();
        var id = await ReadIdAsync(await CreateBookAsync(seller, categoryId));

        var fake = await UploadAsync(seller, id, "not an image"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, fake.StatusCode);

        for (var i = 0; i < 5; i++)
        {
            var ok = await UploadAsync(seller, id, TinyJpeg);
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        }

        var sixth = await UploadAsync(seller, id, TinyJpeg);
        Assert.Equal(HttpStatusCode.Conflict, sixth.StatusCode);
    }

    [Fact]
    public async Task Category_WithBooks_CannotBeDeleted()
    {
        var categoryId = await CreateCategoryAsync();
        var seller = await NewSellerAsync();
        await CreateBookAsync(seller, categoryId);
        var admin = await NewAdminAsync();

        var response = await SendAsync(
            HttpMethod.Delete, $"/api/categories/{categoryId}", admin);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task<Session> NewSellerAsync() =>
        await UpgradeAsync((await _client.RegisterAsync()).Session);

    private async Task<Session> UpgradeAsync(Session session)
    {
        var upgrade = await _client.PostJsonAsync(
            "/api/sellers/me", cookies: session.AccessCookie);
        upgrade.EnsureSuccessStatusCode();

        var refresh = await _client.PostJsonAsync(
            "/api/auth/refresh", cookies: session.RefreshCookie);
        refresh.EnsureSuccessStatusCode();

        return ApiHelpers.ReadSession(refresh);
    }

    private async Task<Session> NewAdminAsync()
    {
        var user = await _client.RegisterAsync();

        await fixture.QueryDbAsync(db => db.Users
            .Where(u => u.Id == user.User.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(
                u => u.Role, UserRole.Admin)));

        var login = await _client.LoginAsync(user.Phone, user.Password);
        login.EnsureSuccessStatusCode();

        return ApiHelpers.ReadSession(login);
    }

    private async Task<Guid> CreateCategoryAsync(Guid? parentId = null)
    {
        var slug = $"c-{Guid.NewGuid():N}";

        return await ReadIdAsync(await SendAsync(
            HttpMethod.Post,
            "/api/categories",
            await NewAdminAsync(),
            JsonContent.Create(new
            {
                name = slug,
                slug,
                parentCategoryId = parentId
            })));
    }

    private Task<HttpResponseMessage> CreateBookAsync(
        Session session,
        Guid categoryId,
        string title = "Test Book",
        decimal price = 150) =>
        SendAsync(
            HttpMethod.Post,
            "/api/books",
            session,
            JsonContent.Create(new
            {
                title,
                author = "Test Author",
                price,
                condition = "Good",
                categoryId
            }));

    private Task<HttpResponseMessage> UploadAsync(
        Session session,
        Guid bookId,
        byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

        return SendAsync(
            HttpMethod.Post,
            $"/api/books/{bookId}/images",
            session,
            new MultipartFormDataContent { { file, "file", "a.jpg" } });
    }

    private Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        Session session,
        HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Add("Cookie", session.AccessCookie);

        return _client.SendAsync(request);
    }

    private async Task<int> CountAsync(string url) =>
        (await ReadJsonAsync(await _client.GetAsync(url)))
            .GetProperty("totalCount")
            .GetInt32();

    private static async Task<JsonElement> ReadJsonAsync(
        HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response) =>
        (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
}
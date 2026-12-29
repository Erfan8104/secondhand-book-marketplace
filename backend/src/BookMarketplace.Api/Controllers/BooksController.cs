using System.ComponentModel.DataAnnotations;
using BookMarketplace.Api.Auth;
using BookMarketplace.Application.Books.DTOs;
using BookMarketplace.Application.Books.Interfaces;
using BookMarketplace.Application.Common;
using BookMarketplace.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMarketplace.Api.Controllers;

[ApiController]
[Route("api/books")]
public sealed class BooksController(IBookService books) : ControllerBase
{
    // 5 MB image plus room for the multipart envelope.
    private const int MaxUploadRequestBytes = 6 * 1024 * 1024;

    private Guid? ViewerId =>
        Guid.TryParse(User.FindFirst("sub")?.Value, out var id) ? id : null;

    // Only used behind [Authorize], where the claim always exists.
    private Guid ActorId =>
        ViewerId ?? throw new UnauthorizedAccessException("Missing user id.");

    private bool IsAdmin => User.IsInRole(nameof(UserRole.Admin));

    [HttpGet]
    public async Task<ActionResult<PagedResult<BookSummaryResponse>>> Search(
        [FromQuery] BookSearchRequest request,
        CancellationToken cancellationToken) =>
        Ok(await books.SearchAsync(request, cancellationToken));

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<BookSummaryResponse>>> Mine(
        [FromQuery, Range(1, 10000)] int page = 1,
        [FromQuery, Range(1, 50)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await books.ListOwnAsync(
            ActorId, page, pageSize, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookDetailResponse>> Get(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await books.GetAsync(id, ViewerId, IsAdmin, cancellationToken));

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpPost]
    public async Task<ActionResult<BookDetailResponse>> Create(
        CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var book = await books.CreateAsync(
            ActorId, request, cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = book.Id }, book);
    }

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BookDetailResponse>> Update(
        Guid id,
        CreateBookRequest request,
        CancellationToken cancellationToken) =>
        Ok(await books.UpdateAsync(
            id, ActorId, IsAdmin, request, cancellationToken));

    public sealed record PublicationRequest([Required] bool? IsPublished);

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpPut("{id:guid}/publication")]
    public async Task<IActionResult> SetPublication(
        Guid id,
        PublicationRequest request,
        CancellationToken cancellationToken)
    {
        await books.SetPublishedAsync(
            id, ActorId, IsAdmin, request.IsPublished!.Value,
            cancellationToken);

        return NoContent();
    }

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await books.DeleteAsync(id, ActorId, IsAdmin, cancellationToken);

        return NoContent();
    }

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpPost("{id:guid}/images")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    public async Task<IActionResult> AddImage(
        Guid id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var imageId = await books.AddImageAsync(
            id, ActorId, IsAdmin, stream, cancellationToken);

        return CreatedAtAction(
            nameof(GetImage), new { id, imageId }, new { id = imageId });
    }

    [HttpGet("{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> GetImage(
        Guid id,
        Guid imageId,
        CancellationToken cancellationToken)
    {
        var image = await books.OpenImageAsync(
            id, imageId, ViewerId, IsAdmin, cancellationToken);

        Response.Headers.XContentTypeOptions = "nosniff";

        return File(image.Content, image.ContentType);
    }

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteImage(
        Guid id,
        Guid imageId,
        CancellationToken cancellationToken)
    {
        await books.DeleteImageAsync(
            id, imageId, ActorId, IsAdmin, cancellationToken);

        return NoContent();
    }
}
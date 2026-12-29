using BookMarketplace.Application.Books.DTOs;
using BookMarketplace.Application.Common;

namespace BookMarketplace.Application.Books.Interfaces;

public interface IBookService
{
    Task<PagedResult<BookSummaryResponse>> SearchAsync(
        BookSearchRequest request,
        CancellationToken cancellationToken = default);

    // Includes hidden and out-of-stock listings of this seller.
    Task<PagedResult<BookSummaryResponse>> ListOwnAsync(
        Guid sellerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<BookDetailResponse> GetAsync(
        Guid bookId,
        Guid? viewerId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<BookDetailResponse> CreateAsync(
        Guid sellerId,
        CreateBookRequest request,
        CancellationToken cancellationToken = default);

    Task<BookDetailResponse> UpdateAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        CreateBookRequest request,
        CancellationToken cancellationToken = default);

    Task SetPublishedAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        bool isPublished,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Guid> AddImageAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        Stream content,
        CancellationToken cancellationToken = default);

    Task DeleteImageAsync(
        Guid bookId,
        Guid imageId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<BookImageFile> OpenImageAsync(
        Guid bookId,
        Guid imageId,
        Guid? viewerId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
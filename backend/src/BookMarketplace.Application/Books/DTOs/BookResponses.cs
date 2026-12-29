namespace BookMarketplace.Application.Books.DTOs;

public sealed record BookSummaryResponse(
    Guid Id,
    string Title,
    string Author,
    decimal Price,
    string Condition,
    int Quantity,
    bool IsPublished,
    Guid CategoryId,
    Guid? CoverImageId);

// Never add the seller's phone or email here: this is a public response.
public sealed record BookDetailResponse(
    Guid Id,
    string Title,
    string Author,
    string? Isbn,
    string? Publisher,
    int? PublicationYear,
    string? Description,
    decimal Price,
    string Condition,
    int Quantity,
    bool IsPublished,
    Guid CategoryId,
    string CategoryName,
    Guid SellerId,
    string SellerName,
    IReadOnlyList<Guid> ImageIds,
    DateTime CreatedAtUtc);

public sealed record BookImageFile(Stream Content, string ContentType);
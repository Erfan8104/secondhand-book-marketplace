using System.ComponentModel.DataAnnotations;
using BookMarketplace.Domain.Enums;

namespace BookMarketplace.Application.Books.DTOs;

public enum BookSort
{
    Newest,
    PriceAsc,
    PriceDesc
}

public sealed class BookSearchRequest
{
    [StringLength(100)]
    public string? Q { get; init; }

    public Guid? CategoryId { get; init; }

    public Guid? SellerId { get; init; }

    [EnumDataType(typeof(BookCondition))]
    public BookCondition? Condition { get; init; }

    [Range(typeof(decimal), "0", "999999999.99")]
    public decimal? MinPrice { get; init; }

    [Range(typeof(decimal), "0", "999999999.99")]
    public decimal? MaxPrice { get; init; }

    [EnumDataType(typeof(BookSort))]
    public BookSort Sort { get; init; } = BookSort.Newest;

    [Range(1, 10000)]
    public int Page { get; init; } = 1;

    [Range(1, 50)]
    public int PageSize { get; init; } = 20;
}
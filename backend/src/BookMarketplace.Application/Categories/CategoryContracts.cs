using System.ComponentModel.DataAnnotations;

namespace BookMarketplace.Application.Categories;

public sealed class SaveCategoryRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    [RegularExpression(
        "^[a-z0-9]+(-[a-z0-9]+)*$",
        ErrorMessage = "Slug may contain lowercase English letters, digits and hyphens.")]
    public string Slug { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; init; }

    public Guid? ParentCategoryId { get; init; }
}

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    Guid? ParentCategoryId);

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> ListAsync(
        CancellationToken cancellationToken = default);

    Task<CategoryResponse> CreateAsync(
        SaveCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<CategoryResponse> UpdateAsync(
        Guid id,
        SaveCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ISellerService
{
    Task BecomeSellerAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
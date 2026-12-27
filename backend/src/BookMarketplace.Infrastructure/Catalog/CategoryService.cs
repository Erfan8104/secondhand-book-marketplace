using BookMarketplace.Application.Categories;
using BookMarketplace.Application.Common;
using BookMarketplace.Application.Common.Exceptions;
using BookMarketplace.Domain.Entities;
using BookMarketplace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BookMarketplace.Infrastructure.Catalog;

public sealed class CategoryService(MarketplaceDbContext db) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(
        CancellationToken cancellationToken = default) =>
        await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.ParentCategoryId))
            .ToListAsync(cancellationToken);

    public async Task<CategoryResponse> CreateAsync(
        SaveCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = new Category();

        await ApplyAsync(category, request, cancellationToken);
        db.Categories.Add(category);
        await SaveAsync(cancellationToken);

        return ToResponse(category);
    }

    public async Task<CategoryResponse> UpdateAsync(
        Guid id,
        SaveCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await FindAsync(id, cancellationToken);

        await ApplyAsync(category, request, cancellationToken);
        await SaveAsync(cancellationToken);

        return ToResponse(category);
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var category = await FindAsync(id, cancellationToken);

        if (await db.Categories.AnyAsync(
                c => c.ParentCategoryId == id,
                cancellationToken) ||
            await db.Books.AnyAsync(
                b => b.CategoryId == id,
                cancellationToken))
        {
            throw new ConflictException(
                "A category with subcategories or books cannot be deleted.");
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> FindAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await db.Categories.FirstOrDefaultAsync(
            c => c.Id == id,
            cancellationToken)
        ?? throw new KeyNotFoundException("Category not found.");

    private async Task ApplyAsync(
        Category category,
        SaveCategoryRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureValidParentAsync(
            category.Id,
            request.ParentCategoryId,
            cancellationToken);

        category.Name = PersianText.Normalize(request.Name);
        category.Slug = request.Slug;
        category.Description = request.Description?.Trim();
        category.ParentCategoryId = request.ParentCategoryId;
    }

    // Walks up from the new parent; meeting the category itself is a cycle.
    private async Task EnsureValidParentAsync(
        Guid categoryId,
        Guid? parentId,
        CancellationToken cancellationToken)
    {
        if (parentId is null)
        {
            return;
        }

        var parents = await db.Categories
            .AsNoTracking()
            .ToDictionaryAsync(
                c => c.Id,
                c => c.ParentCategoryId,
                cancellationToken);

        if (!parents.ContainsKey(parentId.Value))
        {
            throw new ArgumentException("Parent category does not exist.");
        }

        var visited = new HashSet<Guid>();

        for (var current = parentId;
             current is { } id && visited.Add(id);
             current = parents.GetValueOrDefault(id))
        {
            if (id == categoryId)
            {
                throw new ArgumentException(
                    "A category cannot be placed inside itself.");
            }
        }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            throw new ConflictException("This slug is already in use.");
        }
    }

    private static CategoryResponse ToResponse(Category c) =>
        new(c.Id, c.Name, c.Slug, c.Description, c.ParentCategoryId);
}
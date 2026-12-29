using BookMarketplace.Application.Books.DTOs;
using BookMarketplace.Application.Books.Interfaces;
using BookMarketplace.Application.Common;
using BookMarketplace.Application.Common.Exceptions;
using BookMarketplace.Domain.Entities;
using BookMarketplace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BookMarketplace.Infrastructure.Catalog;

public sealed class BookService(
    MarketplaceDbContext db,
    IImageStorage storage,
    TimeProvider timeProvider) : IBookService
{
    private const int MaxImagesPerBook = 5;

    private const int MaxImageBytes = 5 * 1024 * 1024;

    public async Task<PagedResult<BookSummaryResponse>> SearchAsync(
        BookSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.MinPrice > request.MaxPrice)
        {
            throw new ArgumentException(
                "MinPrice cannot be greater than MaxPrice.");
        }

        // The public visibility rule.
        var query = db.Books
            .AsNoTracking()
            .Where(b =>
                b.DeletedAtUtc == null &&
                b.IsActive &&
                b.Quantity > 0 &&
                b.Seller.IsActive);

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = PersianText.Normalize(request.Q);
            var pattern = $"%{PersianText.EscapeLike(term)}%";

            query = query.Where(b =>
                EF.Functions.ILike(b.Title, pattern, "\\") ||
                EF.Functions.ILike(b.Author, pattern, "\\") ||
                b.ISBN == term);
        }

        if (request.CategoryId is { } categoryId)
        {
            var ids = await CategoryWithDescendantsAsync(
                categoryId,
                cancellationToken);

            query = query.Where(b => ids.Contains(b.CategoryId));
        }

        if (request.SellerId is { } sellerId)
        {
            query = query.Where(b => b.SellerId == sellerId);
        }

        if (request.Condition is { } condition)
        {
            query = query.Where(b => b.Condition == condition);
        }

        if (request.MinPrice is { } min)
        {
            query = query.Where(b => b.Price >= min);
        }

        if (request.MaxPrice is { } max)
        {
            query = query.Where(b => b.Price <= max);
        }

        // ThenBy(Id) keeps paging stable when values are equal.
        var ordered = request.Sort switch
        {
            BookSort.PriceAsc => query.OrderBy(b => b.Price),
            BookSort.PriceDesc => query.OrderByDescending(b => b.Price),
            _ => query.OrderByDescending(b => b.CreatedAtUtc)
        };

        return await ToPageAsync(
            ordered.ThenBy(b => b.Id),
            request.Page,
            request.PageSize,
            cancellationToken);
    }

    public Task<PagedResult<BookSummaryResponse>> ListOwnAsync(
        Guid sellerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        ToPageAsync(
            db.Books
                .AsNoTracking()
                .Where(b => b.SellerId == sellerId && b.DeletedAtUtc == null)
                .OrderByDescending(b => b.CreatedAtUtc)
                .ThenBy(b => b.Id),
            page,
            pageSize,
            cancellationToken);

    public async Task<BookDetailResponse> GetAsync(
        Guid bookId,
        Guid? viewerId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var book = await db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Seller)
            .Include(b => b.Images)
            .FirstOrDefaultAsync(
                b => b.Id == bookId && b.DeletedAtUtc == null,
                cancellationToken);

        if (book is null || !CanView(book, viewerId, isAdmin))
        {
            throw new KeyNotFoundException("Book not found.");
        }

        return new BookDetailResponse(
            book.Id,
            book.Title,
            book.Author,
            book.ISBN,
            book.Publisher,
            book.PublicationYear,
            book.Description,
            book.Price,
            book.Condition.ToString(),
            book.Quantity,
            book.IsActive,
            book.CategoryId,
            book.Category.Name,
            book.SellerId,
            book.Seller.FullName,
            book.Images.OrderBy(i => i.SortOrder).Select(i => i.Id).ToList(),
            book.CreatedAtUtc);
    }

    public async Task<BookDetailResponse> CreateAsync(
        Guid sellerId,
        CreateBookRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(
                u => u.Id == sellerId && u.IsActive,
                cancellationToken))
        {
            throw new UnauthorizedAccessException(
                "This account cannot create listings.");
        }

        var book = new Book { SellerId = sellerId };

        await ApplyAsync(book, request, cancellationToken);
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(book.Id, sellerId, false, cancellationToken);
    }

    public async Task<BookDetailResponse> UpdateAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        CreateBookRequest request,
        CancellationToken cancellationToken = default)
    {
        var book = await FindOwnedAsync(
            bookId, actorId, isAdmin, cancellationToken);

        await ApplyAsync(book, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(bookId, actorId, isAdmin, cancellationToken);
    }

    public async Task SetPublishedAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        bool isPublished,
        CancellationToken cancellationToken = default)
    {
        var book = await FindOwnedAsync(
            bookId, actorId, isAdmin, cancellationToken);

        book.IsActive = isPublished;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var book = await FindOwnedAsync(
            bookId, actorId, isAdmin, cancellationToken);

        book.DeletedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        book.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> AddImageAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        await FindOwnedAsync(bookId, actorId, isAdmin, cancellationToken);

        var positions = await db.BookImages
            .Where(i => i.BookId == bookId)
            .Select(i => i.SortOrder)
            .ToListAsync(cancellationToken);

        if (positions.Count >= MaxImagesPerBook)
        {
            throw new ConflictException(
                $"A book can have at most {MaxImagesPerBook} images.");
        }

        var bytes = await ReadLimitedAsync(content, cancellationToken);

        var format = ImageFormat.Detect(bytes)
            ?? throw new ArgumentException(
                "Only JPEG, PNG and WEBP images are accepted.");

        var image = new BookImage
        {
            BookId = bookId,
            ContentType = format.ContentType,
            SortOrder = positions.Count == 0 ? 0 : positions.Max() + 1,
            StorageKey = await storage.SaveAsync(
                bytes, format.Extension, cancellationToken)
        };

        db.BookImages.Add(image);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            // Do not leave an orphan file behind.
            storage.Delete(image.StorageKey);

            if (exception is DbUpdateException
                {
                    InnerException: PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation
                    }
                })
            {
                throw new ConflictException(
                    "Another upload finished first. Please try again.");
            }

            throw;
        }

        return image.Id;
    }

    public async Task DeleteImageAsync(
        Guid bookId,
        Guid imageId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        await FindOwnedAsync(bookId, actorId, isAdmin, cancellationToken);

        var image = await db.BookImages.FirstOrDefaultAsync(
                i => i.Id == imageId && i.BookId == bookId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Image not found.");

        db.BookImages.Remove(image);
        await db.SaveChangesAsync(cancellationToken);
        storage.Delete(image.StorageKey);
    }

    public async Task<BookImageFile> OpenImageAsync(
        Guid bookId,
        Guid imageId,
        Guid? viewerId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var image = await db.BookImages
            .AsNoTracking()
            .Include(i => i.Book)
            .ThenInclude(b => b.Seller)
            .FirstOrDefaultAsync(
                i => i.Id == imageId &&
                     i.BookId == bookId &&
                     i.Book.DeletedAtUtc == null,
                cancellationToken);

        if (image is null || !CanView(image.Book, viewerId, isAdmin))
        {
            throw new KeyNotFoundException("Image not found.");
        }

        var stream = storage.OpenRead(image.StorageKey)
            ?? throw new KeyNotFoundException("Image not found.");

        return new BookImageFile(stream, image.ContentType);
    }

    // Sold-out books stay reachable by link; hidden ones do not.
    private static bool CanView(Book book, Guid? viewerId, bool isAdmin) =>
        isAdmin ||
        book.SellerId == viewerId ||
        (book.IsActive && book.Seller.IsActive);

    private async Task<Book> FindOwnedAsync(
        Guid bookId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var book = await db.Books.FirstOrDefaultAsync(
                b => b.Id == bookId && b.DeletedAtUtc == null,
                cancellationToken)
            ?? throw new KeyNotFoundException("Book not found.");

        if (!isAdmin && book.SellerId != actorId)
        {
            throw new UnauthorizedAccessException(
                "You can only change your own listings.");
        }

        return book;
    }

    private async Task ApplyAsync(
        Book book,
        CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var categoryId = request.CategoryId!.Value;

        if (!await db.Categories.AnyAsync(
                c => c.Id == categoryId,
                cancellationToken))
        {
            throw new ArgumentException("Category does not exist.");
        }

        var title = PersianText.Normalize(request.Title);
        var author = PersianText.Normalize(request.Author);

        if (title.Length < 2 || author.Length < 2)
        {
            throw new ArgumentException("Title or author is too short.");
        }

        book.Title = title;
        book.Author = author;
        book.ISBN = PersianText.NormalizeIsbn(request.ISBN);
        book.Publisher = string.IsNullOrWhiteSpace(request.Publisher)
            ? null
            : PersianText.Normalize(request.Publisher);
        book.PublicationYear = request.PublicationYear;
        book.Description = request.Description?.Trim();
        book.Price = request.Price;
        book.Condition = request.Condition;
        book.Quantity = request.Quantity;
        book.CategoryId = categoryId;
    }

    private async Task<List<Guid>> CategoryWithDescendantsAsync(
        Guid rootId,
        CancellationToken cancellationToken)
    {
        var all = await db.Categories
            .AsNoTracking()
            .Select(c => new { c.Id, c.ParentCategoryId })
            .ToListAsync(cancellationToken);

        var children = all.ToLookup(c => c.ParentCategoryId, c => c.Id);
        var result = new List<Guid> { rootId };

        for (var index = 0; index < result.Count; index++)
        {
            result.AddRange(children[result[index]]
                .Where(id => !result.Contains(id)));
        }

        return result;
    }

    private static async Task<PagedResult<BookSummaryResponse>> ToPageAsync(
        IQueryable<Book> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);

        // Condition is stored as text, so it is converted to a string
        // in memory, after the query has run.
        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new
            {
                b.Id,
                b.Title,
                b.Author,
                b.Price,
                b.Condition,
                b.Quantity,
                b.IsActive,
                b.CategoryId,
                CoverImageId = b.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => (Guid?)i.Id)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new BookSummaryResponse(
                r.Id,
                r.Title,
                r.Author,
                r.Price,
                r.Condition.ToString(),
                r.Quantity,
                r.IsActive,
                r.CategoryId,
                r.CoverImageId))
            .ToList();

        return new PagedResult<BookSummaryResponse>(
            items, page, pageSize, total);
    }

    private static async Task<byte[]> ReadLimitedAsync(
        Stream content,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;

        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxImageBytes)
            {
                throw new ArgumentException("Image must be 5 MB or smaller.");
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
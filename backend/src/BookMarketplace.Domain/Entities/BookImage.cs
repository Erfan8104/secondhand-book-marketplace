using BookMarketplace.Domain.Common;

namespace BookMarketplace.Domain.Entities;

public class BookImage : BaseEntity
{
    public Guid BookId { get; set; }

    public Book Book { get; set; } = null!;

    // Random file name inside the image storage. Never the client's name.
    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    // The image with the lowest value is the cover.
    public int SortOrder { get; set; }
}
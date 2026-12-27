using BookMarketplace.Domain.Common;
using BookMarketplace.Domain.Enums;

namespace BookMarketplace.Domain.Entities;

public class Book : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public string? ISBN { get; set; }

    public string? Publisher { get; set; }

    public int? PublicationYear { get; set; }

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public BookCondition Condition { get; set; }

    public int Quantity { get; set; } = 1;

    // Published (visible to buyers) or hidden by the seller/admin.
    public bool IsActive { get; set; } = true;

    // Soft delete: order history keeps pointing at the book.
    public DateTime? DeletedAtUtc { get; set; }

    public Guid SellerId { get; set; }

    public User Seller { get; set; } = null!;

    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public ICollection<BookImage> Images { get; set; }
        = new List<BookImage>();

    public ICollection<OrderItem> OrderItems { get; set; }
        = new List<OrderItem>();
}
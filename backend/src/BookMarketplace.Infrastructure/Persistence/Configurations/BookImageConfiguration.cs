using BookMarketplace.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookMarketplace.Infrastructure.Persistence.Configurations;

public sealed class BookImageConfiguration
    : IEntityTypeConfiguration<BookImage>
{
    public void Configure(EntityTypeBuilder<BookImage> builder)
    {
        builder.ToTable("book_images");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.StorageKey)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(50)
            .IsRequired();

        // Also stops two parallel uploads from taking the same position.
        builder.HasIndex(x => new { x.BookId, x.SortOrder })
            .IsUnique();

        builder.HasOne(x => x.Book)
            .WithMany(x => x.Images)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
using BookMarketplace.Application.Categories;
using BookMarketplace.Application.Common.Exceptions;
using BookMarketplace.Domain.Enums;
using BookMarketplace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookMarketplace.Infrastructure.Catalog;

public sealed class SellerService(MarketplaceDbContext db) : ISellerService
{
    public async Task BecomeSellerAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                cancellationToken)
            ?? throw new AuthenticationFailedException(
                "User not found or inactive.");

        // Never downgrade an Admin.
        if (user.Role == UserRole.Customer)
        {
            user.Role = UserRole.Seller;
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
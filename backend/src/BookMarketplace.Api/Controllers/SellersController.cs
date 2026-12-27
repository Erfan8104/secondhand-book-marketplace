using BookMarketplace.Application.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMarketplace.Api.Controllers;

[ApiController]
[Route("api/sellers")]
public sealed class SellersController(ISellerService sellers) : ControllerBase
{
    // The role is inside the access token, so the client must call
    // POST /api/auth/refresh after this to get the new role.
    [Authorize]
    [HttpPost("me")]
    public async Task<IActionResult> BecomeSeller(
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
        {
            return Unauthorized();
        }

        await sellers.BecomeSellerAsync(userId, cancellationToken);

        return NoContent();
    }
}
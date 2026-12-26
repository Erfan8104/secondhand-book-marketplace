using BookMarketplace.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMarketplace.Tests.Integration.Support;

// A test-only controller. It exists only inside the test host and is used
// to verify that roles and policies are really enforced.
[ApiController]
[Route("test-probe")]
public sealed class TestProbeController : ControllerBase
{
    [Authorize]
    [HttpGet("authenticated")]
    public IActionResult Authenticated() => Ok();

    [Authorize(Policy = Policies.SellerOrAdmin)]
    [HttpGet("seller")]
    public IActionResult Seller() => Ok();

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpGet("admin")]
    public IActionResult Admin() => Ok();
}
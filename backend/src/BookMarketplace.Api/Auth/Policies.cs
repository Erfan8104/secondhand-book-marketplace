namespace BookMarketplace.Api.Auth;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";

    public const string SellerOrAdmin = "SellerOrAdmin";
}
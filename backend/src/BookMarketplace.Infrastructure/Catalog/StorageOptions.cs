namespace BookMarketplace.Infrastructure.Catalog;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    // Relative paths are resolved against the current directory.
    public string ImagesPath { get; set; } = "App_Data/book-images";
}
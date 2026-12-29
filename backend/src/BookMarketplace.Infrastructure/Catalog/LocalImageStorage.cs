using BookMarketplace.Application.Common;
using Microsoft.Extensions.Options;

namespace BookMarketplace.Infrastructure.Catalog;

public sealed class LocalImageStorage(IOptions<StorageOptions> options)
    : IImageStorage
{
    private readonly string _root =
        Path.GetFullPath(options.Value.ImagesPath);

    public async Task<string> SaveAsync(
        byte[] content,
        string extension,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_root);

        var key = $"{Guid.NewGuid():N}{extension}";

        await File.WriteAllBytesAsync(
            PathFor(key),
            content,
            cancellationToken);

        return key;
    }

    public Stream? OpenRead(string key)
    {
        var path = PathFor(key);

        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void Delete(string key)
    {
        var path = PathFor(key);

        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    // GetFileName drops any directory part, so a key cannot leave the root.
    private string PathFor(string key) =>
        Path.Combine(_root, Path.GetFileName(key));
}
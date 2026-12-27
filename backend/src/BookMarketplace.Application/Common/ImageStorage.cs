namespace BookMarketplace.Application.Common;

// Local disk today; can be replaced by object storage at deployment time.
public interface IImageStorage
{
    Task<string> SaveAsync(
        byte[] content,
        string extension,
        CancellationToken cancellationToken = default);

    Stream? OpenRead(string key);

    void Delete(string key);
}
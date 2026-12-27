namespace BookMarketplace.Application.Common;

// The file type is decided by the first bytes of the content.
// The client's file name and Content-Type header are not trusted.
public sealed record ImageFormat(string Extension, string ContentType)
{
    public static ImageFormat? Detect(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return new ImageFormat(".jpg", "image/jpeg");
        }

        if (content.StartsWith(
                (ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return new ImageFormat(".png", "image/png");
        }

        if (content.Length >= 12 &&
            content.StartsWith("RIFF"u8) &&
            content[8..12].SequenceEqual("WEBP"u8))
        {
            return new ImageFormat(".webp", "image/webp");
        }

        return null;
    }
}
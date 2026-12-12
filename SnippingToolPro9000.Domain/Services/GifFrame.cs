namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// One parsed GIF image block: placement, packed flags, color table and LZW data (including sub-block framing).
    /// </summary>
    internal sealed record GifFrame(int Left, int Top, int Width, int Height, byte ImagePacked, byte[] ColorTable, byte[] ImageData);
}

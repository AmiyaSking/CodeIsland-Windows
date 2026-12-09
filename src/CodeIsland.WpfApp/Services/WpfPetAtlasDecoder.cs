using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SixLabors.ImageSharp.PixelFormats;

namespace CodeIsland.WpfApp.Services;

internal static class WpfPetAtlasDecoder
{
    private const int AtlasWidth = 1536;
    private const int AtlasV1Height = 1872;
    private const int AtlasV2Height = 2288;

    // Decoding a 1536×1872+ atlas costs ~14 MB of pixel copying. Every collapse back to pet mode
    // builds a new FloatingPetView, so without this the HUD sat blank through a full decode.
    private static readonly Dictionary<string, (string Stamp, WpfDecodedPetAtlas Atlas)> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object CacheGate = new();

    public static WpfDecodedPetAtlas Decode(string path)
    {
        var stamp = GetStamp(path);
        if (stamp is null)
            return DecodeCore(path);

        // Single-flight: a catalog re-validation and a new FloatingPetView can both miss on the
        // same tick and would otherwise decode — and park — the same atlas twice over.
        lock (CacheGate)
        {
            if (Cache.TryGetValue(path, out var cached) && cached.Stamp == stamp)
                return cached.Atlas;

            var atlas = DecodeCore(path);
            Cache[path] = (stamp, atlas);
            return atlas;
        }
    }

    private static string? GetStamp(string path)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists ? $"{info.Length}:{info.LastWriteTimeUtc.Ticks}" : null;
        }
        catch
        {
            return null;
        }
    }

    private static WpfDecodedPetAtlas DecodeCore(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var info = SixLabors.ImageSharp.Image.Identify(stream);
            if (info.Width != AtlasWidth || info.Height is not (AtlasV1Height or AtlasV2Height))
                throw new InvalidDataException($"精灵图尺寸必须为 {AtlasWidth}×{AtlasV1Height} 或 {AtlasWidth}×{AtlasV2Height}");

            stream.Position = 0;
            using var image = SixLabors.ImageSharp.Image.Load<Bgra32>(stream);
            var stride = checked(image.Width * 4);
            var pixels = new byte[checked(stride * image.Height)];
            image.CopyPixelDataTo(pixels);
            var bitmap = BitmapSource.Create(
                image.Width,
                image.Height,
                96,
                96,
                PixelFormats.Bgra32,
                null,
                pixels,
                stride);
            bitmap.Freeze();
            return new WpfDecodedPetAtlas(bitmap, pixels);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new InvalidDataException($"无法解码精灵图：{ex.Message}", ex);
        }
    }
}

internal sealed record WpfDecodedPetAtlas(BitmapSource Bitmap, byte[] BgraPixels);

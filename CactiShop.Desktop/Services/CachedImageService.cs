using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CactiShop.Desktop.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace CactiShop.Desktop.Services;

public abstract class CachedImageService(ILogger logger) : IImageService
{
    protected abstract Task<byte[]> ReadBytesAsync(string url);
    public abstract Task<string> UploadImageAsync(string filename);

    private const int DecodeWidth = 480;

    private readonly SemaphoreSlim _imageSlots = new(6);
    private readonly ConcurrentDictionary<string, Lazy<Task<ImageSource>>> _cache = new();
    private static readonly ImageSource NoImage = LoadPlaceholder();

    public Task<ImageSource> GetImageAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return Task.FromResult(NoImage);

        return _cache.GetOrAdd(url, u => new Lazy<Task<ImageSource>>(() => LoadAsync(u))).Value;
    }

    private async Task<ImageSource> LoadAsync(string url)
    {
        await _imageSlots.WaitAsync().ConfigureAwait(false);
        try
        {
            var bytes = await ReadBytesAsync(url).ConfigureAwait(false);
            return await Task.Run(() => Decode(bytes, DecodeWidth));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось загрузить изображение {Url}", url);
            _cache.TryRemove(url, out _);
            return NoImage;
        }
        finally { _imageSlots.Release(); }
    }

    private static BitmapSource Decode(byte[] bytes, int? decodeWidth)
    {
        using var stream = new MemoryStream(bytes);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        if (decodeWidth is { } w) image.DecodePixelWidth = w;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private static ImageSource LoadPlaceholder() =>
        Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Images", "no-image.png")), null);
}

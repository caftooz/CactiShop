using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CactiShop.Contracts;
using CactiShop.Contracts.Catalog;
using CactiShop.Desktop.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace CactiShop.Desktop.Services.Api;

public class ImageService(IHttpClientFactory _httpFactory, ILogger<ImageService> _logger, ApiClient apiClient, ApiOptions options) : IImageService
{
    public const string HttpClientName = "images";
    private const int DecodeWidth = 480;

    private readonly ConcurrentDictionary<string, Lazy<Task<ImageSource>>> _cache = new();
    private static readonly ImageSource NoImage = LoadPlaceholder();

    public Task<ImageSource> GetImageAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return Task.FromResult(NoImage);

        return _cache.GetOrAdd(url, u => new Lazy<Task<ImageSource>>(() => LoadAsync(u))).Value;
    }

    public async Task<string> UploadImageAsync(string filename)
    {
        if (string.IsNullOrWhiteSpace(filename) || !File.Exists(filename))
            throw new FileNotFoundException("Файл изображения не найден.", filename);
        if (options.UseFake)
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CactiShop", "Images");
            Directory.CreateDirectory(directory);
            var destinationPath = Path.Combine(directory, Guid.NewGuid().ToString("N") + Path.GetExtension(filename).ToLowerInvariant());
            await using var source = File.OpenRead(filename);
            await using var destination = File.Create(destinationPath);
            await source.CopyToAsync(destination);
            return new Uri(destinationPath).AbsoluteUri;
        }

        var response = await apiClient.UploadFileAsync<UploadImageResponseDto>(ApiRoutes.Admin.UploadImage, filename, "image");
        if (string.IsNullOrWhiteSpace(response.FileName))
            throw new InvalidDataException("Сервер не вернул имя загруженного изображения.");
        return response.FileName;
    }


    private async Task<ImageSource> LoadAsync(string url)
    {
        try
        {
            var http = _httpFactory.CreateClient(HttpClientName);
            var uri = new Uri(http.BaseAddress!, url);

            var bytes = uri.IsFile
                ? await File.ReadAllBytesAsync(uri.LocalPath)
                : await http.GetByteArrayAsync(uri);

            return await Task.Run(() => Decode(bytes, DecodeWidth));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось загрузить изображение {Url}", url);
            _cache.TryRemove(url, out _);
            return NoImage;
        }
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

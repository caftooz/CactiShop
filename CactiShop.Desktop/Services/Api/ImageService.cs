using System.IO;
using System.Net.Http;
using CactiShop.Contracts;
using CactiShop.Contracts.Catalog;
using Microsoft.Extensions.Logging;

namespace CactiShop.Desktop.Services.Api;

public sealed class ImageService(IHttpClientFactory clients, ApiClient api, ILogger<ImageService> logger)
    : CachedImageService(logger)
{
    public const string HttpClientName = "images";

    protected override async Task<byte[]> ReadBytesAsync(string url)
    {
        using var http = clients.CreateClient(HttpClientName);
        return await http.GetByteArrayAsync(url).ConfigureAwait(false);
    }

    public override async Task<string> UploadImageAsync(string filename)
    {
        var response = await api.UploadFileAsync<UploadImageResponseDto>(ApiRoutes.Admin.UploadImage, filename, "image");
        if (string.IsNullOrWhiteSpace(response.FileName))
            throw new InvalidDataException("Сервер не вернул имя загруженного изображения.");
        return response.FileName;
    }
}

using System.IO;
using Microsoft.Extensions.Logging;

namespace CactiShop.Desktop.Services.Fake;

public sealed class FakeImageService(ILogger<FakeImageService> logger) : CachedImageService(logger)
{
    protected override Task<byte[]> ReadBytesAsync(string url)
    {
        var uri = new Uri(new Uri(AppContext.BaseDirectory), url);
        return File.ReadAllBytesAsync(uri.LocalPath);
    }

    public override async Task<string> UploadImageAsync(string filename)
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CactiShop", "Images");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, Guid.NewGuid().ToString("N") + Path.GetExtension(filename));
        await using var source = File.OpenRead(filename);
        await using var destination = File.Create(path);
        await source.CopyToAsync(destination);
        return new Uri(path).AbsoluteUri;
    }
}

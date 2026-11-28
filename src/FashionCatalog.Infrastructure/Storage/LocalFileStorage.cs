using FashionCatalog.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;

namespace FashionCatalog.Infrastructure.Storage;

/// <summary>
/// Stores files in wwwroot/uploads; app.UseStaticFiles() serves them at /uploads/... .
/// Every path is checked to stay inside that folder, so a crafted path cannot write or delete elsewhere.
/// </summary>
internal sealed class LocalFileStorage(IWebHostEnvironment environment) : IFileStorage
{
    private const string UrlPrefix = "/uploads/";

    private readonly string _root = Path.GetFullPath(Path.Combine(
        environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads"));

    public async Task<string> SaveAsync(string path, Stream content, CancellationToken cancellationToken)
    {
        var fullPath = ToFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        // CreateNew: never overwrite an existing file (names are server-generated Guids anyway).
        await using var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file, cancellationToken);

        return UrlPrefix + path.Replace('\\', '/');
    }

    public Task DeleteAsync(string url, CancellationToken cancellationToken)
    {
        if (!url.StartsWith(UrlPrefix, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Not a local upload URL: {url}", nameof(url));
        }

        var fullPath = ToFullPath(url[UrlPrefix.Length..]);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ToFullPath(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Path escapes the upload folder: {relativePath}", nameof(relativePath));
        }

        return fullPath;
    }
}

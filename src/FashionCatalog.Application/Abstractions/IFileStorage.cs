namespace FashionCatalog.Application.Abstractions;

/// <summary>
/// Where uploaded files live. v1: LocalFileStorage (wwwroot/uploads, served as static files).
/// Production: an Azure Blob Storage implementation + CDN, with no change to the services.
/// </summary>
public interface IFileStorage
{
    /// <summary>Saves the file under <paramref name="path"/> (e.g. "{productId}/{guid}.webp") and returns its public URL.</summary>
    Task<string> SaveAsync(string path, Stream content, CancellationToken cancellationToken);

    /// <summary>Deletes the file behind a URL returned by <see cref="SaveAsync"/>. A missing file is not an error.</summary>
    Task DeleteAsync(string url, CancellationToken cancellationToken);
}

namespace CalendarApp.Infrastructure.Storage;

using CalendarApp.Application.Services.Interfaces;
using Microsoft.Extensions.Options;

/// <summary>Where uploaded files are stored: the web root (<c>wwwroot</c>), set by the Web project.</summary>
public class FileStorageOptions
{
    public string RootPath { get; set; } = string.Empty;
}

/// <summary><see cref="IFileStorage"/> on the local file system below <see cref="FileStorageOptions.RootPath"/>.</summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageOptions> options)
    {
        var root = options.Value.RootPath;
        if (string.IsNullOrWhiteSpace(root))
        {
            throw new InvalidOperationException("File storage root path is not configured.");
        }

        _root = Path.GetFullPath(root);
    }

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var file = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(file, cancellationToken);
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Resolve(relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    /// <summary>The absolute path, refusing anything that would leave the root (e.g. <c>../</c> or an absolute path).</summary>
    private string Resolve(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_root, relativePath.TrimStart('/', '\\')));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("The path is outside the storage root.", nameof(relativePath));
        }

        return fullPath;
    }
}

namespace CalendarApp.Tests.TestHelpers;

using CalendarApp.Application.Services.Interfaces;

/// <summary>IFileStorage keeping the files in memory, keyed by their web-relative path.</summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Files { get; } = new();

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        Files[relativePath] = buffer.ToArray();
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        Files.Remove(relativePath);
        return Task.CompletedTask;
    }
}

namespace CalendarApp.Tests.Infrastructure;

using CalendarApp.Infrastructure.Storage;
using Microsoft.Extensions.Options;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "calendarapp-storage-" + Guid.NewGuid().ToString("N"));
    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests()
    {
        Directory.CreateDirectory(_root);
        _storage = new LocalFileStorage(Options.Create(new FileStorageOptions { RootPath = _root }));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Save_CreatesDirectoriesAndOverwrites_DeleteRemovesTheFile()
    {
        await _storage.SaveAsync("uploads/profiles/a.png", new MemoryStream([1, 2, 3]));
        await _storage.SaveAsync("uploads/profiles/a.png", new MemoryStream([9]));

        var path = Path.Combine(_root, "uploads", "profiles", "a.png");
        Assert.Equal([9], await File.ReadAllBytesAsync(path));

        await _storage.DeleteAsync("uploads/profiles/a.png");
        Assert.False(File.Exists(path));
        await _storage.DeleteAsync("uploads/profiles/a.png");
    }

    [Theory]
    [InlineData("../outside.png")]
    [InlineData("uploads/../../outside.png")]
    [InlineData("..")]
    public async Task PathsLeavingTheRootAreRefused(string relativePath)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.SaveAsync(relativePath, new MemoryStream([1])));
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.DeleteAsync(relativePath));
    }

    [Fact]
    public void MissingRootPathFailsFast()
    {
        Assert.Throws<InvalidOperationException>(() => new LocalFileStorage(Options.Create(new FileStorageOptions())));
    }
}

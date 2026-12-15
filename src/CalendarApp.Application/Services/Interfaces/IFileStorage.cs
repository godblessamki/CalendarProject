namespace CalendarApp.Application.Services.Interfaces;

/// <summary>
/// Stores files below the public web root. Implemented in Infrastructure (file system); the Application layer
/// only deals in web-relative paths such as <c>uploads/profiles/{userId}.png</c>.
/// </summary>
public interface IFileStorage
{
    /// <summary>Writes (or overwrites) the file at the web-relative <paramref name="relativePath"/>.</summary>
    Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Deletes the file; nothing happens when it does not exist.</summary>
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}

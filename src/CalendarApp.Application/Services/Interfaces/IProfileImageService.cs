namespace CalendarApp.Application.Services.Interfaces;

using CalendarApp.Application.Common;

/// <summary>Upload of the profile image: <c>.jpg/.jpeg/.png/.gif</c>, at most 2 MB, stored as <c>uploads/profiles/{userId}.{ext}</c>.</summary>
public interface IProfileImageService
{
    public const long MaxFileSizeBytes = 2 * 1024 * 1024;
    public const string UploadDirectory = "uploads/profiles";

    /// <summary>
    /// Validates the file (extension, size and that its content really is that image type), stores it, replaces the
    /// user's previous image and saves the path. Returns the web-relative path.
    /// </summary>
    Task<ServiceResult<string>> UploadAsync(string userId, string fileName, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Deletes the user's profile image, if there is one, so the default avatar is shown again.</summary>
    Task<ServiceResult> RemoveAsync(string userId, CancellationToken cancellationToken = default);
}

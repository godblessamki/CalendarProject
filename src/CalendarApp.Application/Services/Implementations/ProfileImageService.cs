namespace CalendarApp.Application.Services.Implementations;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Interfaces;

public class ProfileImageService : IProfileImageService
{
    /// <summary>Allowed extensions with the signature (magic bytes) the content must start with.</summary>
    private static readonly Dictionary<string, byte[][]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".gif"] = [[0x47, 0x49, 0x46, 0x38, 0x37, 0x61], [0x47, 0x49, 0x46, 0x38, 0x39, 0x61]]
    };

    private readonly IFileStorage _storage;
    private readonly IUserService _userService;

    public ProfileImageService(IFileStorage storage, IUserService userService)
    {
        _storage = storage;
        _userService = userService;
    }

    public async Task<ServiceResult<string>> UploadAsync(string userId, string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        var profile = await _userService.GetProfileAsync(userId, cancellationToken);
        if (!profile.Succeeded)
        {
            return ServiceResult<string>.From(profile);
        }

        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!Signatures.TryGetValue(extension, out var signatures))
        {
            return ServiceResult<string>.Invalid("Only .jpg, .jpeg, .png and .gif images are allowed.", "Image");
        }

        // Read at most one byte over the limit, so a huge or lying upload is never buffered whole.
        using var buffer = new MemoryStream();
        await content.CopyToAsync(new LimitedWriteStream(buffer, IProfileImageService.MaxFileSizeBytes + 1), cancellationToken);
        if (buffer.Length == 0)
        {
            return ServiceResult<string>.Invalid("Select an image file.", "Image");
        }

        if (buffer.Length > IProfileImageService.MaxFileSizeBytes)
        {
            return ServiceResult<string>.Invalid("The image can be at most 2 MB.", "Image");
        }

        var bytes = buffer.GetBuffer();
        if (!signatures.Any(signature => bytes.AsSpan(0, (int)buffer.Length).StartsWith(signature)))
        {
            return ServiceResult<string>.Invalid("The file content does not match the selected image type.", "Image");
        }

        // Files are named after the user id (a generated GUID), never after the uploaded name.
        var path = $"{IProfileImageService.UploadDirectory}/{userId}{extension}";
        buffer.Position = 0;
        await _storage.SaveAsync(path, buffer, cancellationToken);

        var saved = await _userService.SetProfileImagePathAsync(userId, path, cancellationToken);
        if (!saved.Succeeded)
        {
            await _storage.DeleteAsync(path, cancellationToken);
            return ServiceResult<string>.From(saved);
        }

        var previous = profile.Value!.ProfileImagePath;
        if (!string.IsNullOrEmpty(previous) && !string.Equals(previous, path, StringComparison.Ordinal))
        {
            await _storage.DeleteAsync(previous, cancellationToken);
        }

        return ServiceResult<string>.Success(path);
    }

    public async Task<ServiceResult> RemoveAsync(string userId, CancellationToken cancellationToken = default)
    {
        var profile = await _userService.GetProfileAsync(userId, cancellationToken);
        if (!profile.Succeeded)
        {
            return profile;
        }

        var path = profile.Value!.ProfileImagePath;
        var cleared = await _userService.SetProfileImagePathAsync(userId, null, cancellationToken);
        if (cleared.Succeeded && !string.IsNullOrEmpty(path))
        {
            await _storage.DeleteAsync(path, cancellationToken);
        }

        return cleared;
    }

    /// <summary>Forwards writes up to a limit and silently drops the rest (so the limit + 1 check above still sees the overflow).</summary>
    private sealed class LimitedWriteStream : Stream
    {
        private readonly MemoryStream _inner;
        private readonly long _limit;

        public LimitedWriteStream(MemoryStream inner, long limit)
        {
            _inner = inner;
            _limit = limit;
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => _inner.Length;
        public override long Position { get => _inner.Position; set => throw new NotSupportedException(); }

        public override void Write(byte[] buffer, int offset, int count)
        {
            var allowed = (int)Math.Min(count, Math.Max(0, _limit - _inner.Length));
            if (allowed > 0)
            {
                _inner.Write(buffer, offset, allowed);
            }
        }

        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}

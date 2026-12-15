namespace CalendarApp.Tests.Services;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.Services.Interfaces;
using CalendarApp.Infrastructure.Data;
using CalendarApp.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

public class ProfileImageServiceTests : ServiceTestBase
{
    internal static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    internal static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    internal static readonly byte[] Gif = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1, 2, 3];

    private readonly InMemoryFileStorage _storage = new();

    private async Task<ServiceResult<string>> UploadAsync(string userId, string fileName, byte[] content)
    {
        await using var context = Database.CreateContext();
        var service = new ProfileImageService(_storage, new FakeUserService(context));
        return await service.UploadAsync(userId, fileName, new MemoryStream(content));
    }

    private Task<string?> StoredPathAsync(string userId) => QueryAsync(db => db.Users.Where(u => u.Id == userId).Select(u => u.ProfileImagePath).SingleAsync());

    [Theory]
    [InlineData("photo.png", nameof(Png))]
    [InlineData("PHOTO.JPG", nameof(Jpeg))]
    [InlineData("a.b.jpeg", nameof(Jpeg))]
    [InlineData("anim.gif", nameof(Gif))]
    public async Task Upload_AcceptsAllowedImagesAndNamesThemAfterTheUser(string fileName, string content)
    {
        var bytes = content switch { nameof(Png) => Png, nameof(Jpeg) => Jpeg, _ => Gif };

        var result = await UploadAsync(AliceId, fileName, bytes);

        var expected = $"uploads/profiles/{AliceId}{Path.GetExtension(fileName).ToLowerInvariant()}";
        Assert.True(result.Succeeded);
        Assert.Equal(expected, result.Value);
        Assert.Equal(expected, await StoredPathAsync(AliceId));
        Assert.Equal(bytes, _storage.Files[expected]);
    }

    [Theory]
    [InlineData("photo.bmp")]
    [InlineData("script.exe")]
    [InlineData("photo")]
    [InlineData("photo.png.php")]
    public async Task Upload_RejectsOtherExtensions(string fileName)
    {
        var result = await UploadAsync(AliceId, fileName, Png);

        Assert.Equal(ServiceResultStatus.Invalid, result.Status);
        Assert.Empty(_storage.Files);
        Assert.Null(await StoredPathAsync(AliceId));
    }

    [Fact]
    public async Task Upload_RejectsContentThatIsNotTheClaimedImageType()
    {
        var disguised = await UploadAsync(AliceId, "evil.png", "<script>alert(1)</script>"u8.ToArray());
        var wrongType = await UploadAsync(AliceId, "photo.jpg", Png);

        Assert.Equal(ServiceResultStatus.Invalid, disguised.Status);
        Assert.Equal(ServiceResultStatus.Invalid, wrongType.Status);
        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task Upload_RejectsEmptyAndTooLargeFiles_AllowsExactlyTwoMegabytes()
    {
        byte[] OfSize(long size) { var data = new byte[size]; Png.CopyTo(data, 0); return data; }

        Assert.Equal(ServiceResultStatus.Invalid, (await UploadAsync(AliceId, "a.png", [])).Status);
        Assert.Equal(ServiceResultStatus.Invalid, (await UploadAsync(AliceId, "a.png", OfSize(IProfileImageService.MaxFileSizeBytes + 1))).Status);
        Assert.Empty(_storage.Files);

        Assert.True((await UploadAsync(AliceId, "a.png", OfSize(IProfileImageService.MaxFileSizeBytes))).Succeeded);
    }

    [Fact]
    public async Task Upload_ReplacesThePreviousImageEvenWithAnotherExtension()
    {
        await UploadAsync(AliceId, "a.png", Png);
        var second = await UploadAsync(AliceId, "b.gif", Gif);

        Assert.True(second.Succeeded);
        Assert.Equal([$"uploads/profiles/{AliceId}.gif"], _storage.Files.Keys);
        Assert.Equal($"uploads/profiles/{AliceId}.gif", await StoredPathAsync(AliceId));
    }

    [Fact]
    public async Task Upload_UnknownUserIsNotFound_AndStoresNothing()
    {
        var result = await UploadAsync("nobody", "a.png", Png);

        Assert.Equal(ServiceResultStatus.NotFound, result.Status);
        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task Remove_DeletesTheFileAndClearsThePath_OnlyForThatUser()
    {
        await UploadAsync(AliceId, "a.png", Png);
        await UploadAsync(BobId, "b.png", Png);

        await using (var context = Database.CreateContext())
        {
            var result = await new ProfileImageService(_storage, new FakeUserService(context)).RemoveAsync(AliceId);
            Assert.True(result.Succeeded);
        }

        Assert.Null(await StoredPathAsync(AliceId));
        Assert.Equal([$"uploads/profiles/{BobId}.png"], _storage.Files.Keys);
        Assert.NotNull(await StoredPathAsync(BobId));
    }

    [Fact]
    public async Task Remove_WithoutAnImageSucceeds_UnknownUserIsNotFound()
    {
        await using var context = Database.CreateContext();
        var service = new ProfileImageService(_storage, new FakeUserService(context));

        Assert.True((await service.RemoveAsync(CarolId)).Succeeded);
        Assert.Equal(ServiceResultStatus.NotFound, (await service.RemoveAsync("nobody")).Status);
    }
}

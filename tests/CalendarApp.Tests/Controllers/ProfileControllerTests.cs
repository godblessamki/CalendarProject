namespace CalendarApp.Tests.Controllers;

using System.Text;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Tests.Services;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using static CalendarApp.Tests.TestHelpers.TestDatabase;

/// <summary>ProfileController over the real ProfileImageService (in-memory file storage) and the SQL Server database.</summary>
public class ProfileControllerTests : ServiceTestBase
{
    private readonly InMemoryFileStorage _storage = new();

    private (ProfileController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var users = new FakeUserService(context);
        var controller = new ProfileController(users, new ProfileImageService(_storage, users), NullLogger<ProfileController>.Instance);

        controller.WithUser(AliceId, "alice@test.com");
        return (controller, context);
    }

    private static IFormFile FormFile(string fileName, byte[] content)
        => new FormFile(new MemoryStream(content), 0, content.Length, "image", fileName);

    [Fact]
    public async Task Index_ShowsTheProfileOfTheCurrentUser()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        var model = Assert.IsType<UserProfileViewModel>(Assert.IsType<ViewResult>(await controller.Index(CancellationToken.None)).Model);

        Assert.Equal(("alice@test.com", "Alice"), (model.Email, model.FirstName));
        Assert.Null(model.ProfileImagePath);
    }

    [Fact]
    public async Task Edit_SavesTheNameAndRedirects_InvalidModelReShowsTheProfile()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            controller.ModelState.AddModelError("FirstName", "required");
            var invalid = await controller.Edit(new UserProfileViewModel { FirstName = "", LastName = "X" }, CancellationToken.None);
            Assert.Equal(nameof(ProfileController.Index), Assert.IsType<ViewResult>(invalid).ViewName);

            controller.ModelState.Clear();
            var ok = await controller.Edit(new UserProfileViewModel { FirstName = " Alice ", LastName = "New", Email = "hacker@test.com" }, CancellationToken.None);
            Assert.Equal(nameof(ProfileController.Index), Assert.IsType<RedirectToActionResult>(ok).ActionName);
        }

        var user = await QueryAsync(db => db.Users.SingleAsync(u => u.Id == AliceId));
        Assert.Equal(("Alice", "New", "alice@test.com"), (user.FirstName, user.LastName, user.Email));
    }

    [Fact]
    public async Task UploadImage_StoresTheImageAndRedirects()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.UploadImage(FormFile("me.png", ProfileImageServiceTests.Png), CancellationToken.None);

            Assert.Equal(nameof(ProfileController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
        }

        Assert.Equal($"uploads/profiles/{AliceId}.png", await QueryAsync(db => db.Users.Where(u => u.Id == AliceId).Select(u => u.ProfileImagePath).SingleAsync()));
        Assert.Single(_storage.Files);
        Assert.NotNull(controller.TempData["Success"]);
    }

    [Fact]
    public async Task UploadImage_WithoutFileOrWithBadFile_ReShowsTheProfileWithAnError()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        var none = await controller.UploadImage(null, CancellationToken.None);
        Assert.Equal(nameof(ProfileController.Index), Assert.IsType<ViewResult>(none).ViewName);
        Assert.NotEmpty(controller.ModelState["Image"]!.Errors);

        controller.ModelState.Clear();
        var bad = await controller.UploadImage(FormFile("notes.txt", Encoding.UTF8.GetBytes("hello")), CancellationToken.None);
        Assert.IsType<ViewResult>(bad);
        Assert.NotEmpty(controller.ModelState["Image"]!.Errors);

        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task RemoveImage_ClearsTheImage()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            await controller.UploadImage(FormFile("me.gif", ProfileImageServiceTests.Gif), CancellationToken.None);
            Assert.IsType<RedirectToActionResult>(await controller.RemoveImage(CancellationToken.None));
        }

        Assert.Null(await QueryAsync(db => db.Users.Where(u => u.Id == AliceId).Select(u => u.ProfileImagePath).SingleAsync()));
        Assert.Empty(_storage.Files);
    }
}

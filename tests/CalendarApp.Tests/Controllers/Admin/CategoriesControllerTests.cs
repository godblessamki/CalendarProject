namespace CalendarApp.Tests.Controllers.Admin;

using System.Security.Claims;
using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>CategoriesController over the real CategoryService, Unit of Work and SQLite database.</summary>
public class CategoriesControllerTests : ServiceTestBase
{
    private (CategoriesController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new CategoriesController(new CategoryService(new ApplicationUnitOfWork(context)), NullLogger<CategoriesController>.Instance);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, TestDatabase.BobId), new Claim(ClaimTypes.Name, "bob@test.sk"), new Claim(ClaimTypes.Role, Roles.Manager)],
                authenticationType: "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new InMemoryTempDataProvider());
        return (controller, context);
    }

    private Task ArrangeCategoriesAsync() => ArrangeAsync(db => db.Categories.AddRange(
        new Category { Id = 1, Name = "Šport", Color = "#ff8c42", Icon = "bi-bicycle" },
        new Category { Id = 2, Name = "Iné", Color = "#8d99ae" }));

    [Fact]
    public async Task Index_ReturnsCategoriesSortedByName()
    {
        await ArrangeCategoriesAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(CancellationToken.None);

        var model = Assert.IsAssignableFrom<IReadOnlyList<CategoryViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(["Iné", "Šport"], model.Select(c => c.Name));
    }

    [Fact]
    public async Task Create_Valid_SavesAndRedirectsWithMessage()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Create(new CategoryViewModel { Name = "Prednáška", Color = "#9d4edd", Icon = "bi-mortarboard" }, CancellationToken.None);

            Assert.Equal(nameof(CategoriesController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
            Assert.Equal("Kategória „Prednáška“ bola vytvorená.", controller.TempData[AdminControllerBase.SuccessMessageKey]);
        }

        Assert.Equal("bi-mortarboard", await QueryAsync(db => db.Categories.Where(c => c.Name == "Prednáška").Select(c => c.Icon).SingleAsync()));
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsViewWithFieldError()
    {
        await ArrangeCategoriesAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Create(new CategoryViewModel { Name = "Šport", Color = "#000000" }, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("Kategória s týmto názvom už existuje.", Assert.Single(controller.ModelState[nameof(CategoryViewModel.Name)]!.Errors).ErrorMessage);
        Assert.Equal(2, await QueryAsync(db => db.Categories.CountAsync()));
    }

    [Fact]
    public async Task Create_InvalidModelState_DoesNotCallService()
    {
        var (controller, context) = CreateController();
        using var _ = context;
        controller.ModelState.AddModelError(nameof(CategoryViewModel.Name), "Názov je povinný.");

        var result = await controller.Create(new CategoryViewModel { Name = "", Color = "#000000" }, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.False(await QueryAsync(db => db.Categories.AnyAsync()));
    }

    [Fact]
    public async Task Edit_UnknownId_ReturnsNotFound()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<NotFoundResult>(await controller.Edit(99, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await controller.Edit(99, new CategoryViewModel { Id = 99, Name = "X", Color = "#000000" }, CancellationToken.None));
    }

    [Fact]
    public async Task Edit_MismatchedId_ReturnsBadRequest()
    {
        var (controller, context) = CreateController();
        using var _ = context;

        Assert.IsType<BadRequestResult>(await controller.Edit(1, new CategoryViewModel { Id = 2, Name = "X", Color = "#000000" }, CancellationToken.None));
    }

    [Fact]
    public async Task Edit_Valid_UpdatesCategory()
    {
        await ArrangeCategoriesAsync();
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Edit(1, new CategoryViewModel { Id = 1, Name = "Šport a pohyb", Color = "#00ff00", Icon = "bi-trophy" }, CancellationToken.None);
            Assert.IsType<RedirectToActionResult>(result);
        }

        var category = await QueryAsync(db => db.Categories.SingleAsync(c => c.Id == 1));
        Assert.Equal(("Šport a pohyb", "#00ff00", "bi-trophy"), (category.Name, category.Color, category.Icon));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesCategory_AndKeepsItsEventsWithoutCategory()
    {
        await ArrangeCategoriesAsync();
        await ArrangeAsync(db =>
        {
            db.Calendars.Add(new Calendar { Id = 1, Name = "Bob", Color = "#000000", OwnerId = TestDatabase.BobId });
            db.Events.Add(new Event { Id = 1, Title = "Futbal", CalendarId = 1, CategoryId = 1, StartDate = Now, EndDate = Now.AddHours(1) });
        });

        var (controller, context) = CreateController();
        using (context)
        {
            Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
            Assert.IsType<NotFoundResult>(await controller.DeleteConfirmed(1, CancellationToken.None));
        }

        Assert.False(await QueryAsync(db => db.Categories.AnyAsync(c => c.Id == 1)));
        Assert.Null(await QueryAsync(db => db.Events.Where(e => e.Id == 1).Select(e => e.CategoryId).SingleAsync()));
    }

    private sealed class InMemoryTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> _data = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context) => _data;

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _data = values;
    }
}

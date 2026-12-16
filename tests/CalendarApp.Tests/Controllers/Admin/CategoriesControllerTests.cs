namespace CalendarApp.Tests.Controllers.Admin;

using CalendarApp.Application.Common;
using CalendarApp.Application.Services.Implementations;
using CalendarApp.Application.ViewModels;
using CalendarApp.Domain.Entities;
using CalendarApp.Infrastructure.UnitOfWork;
using CalendarApp.Tests.TestHelpers;
using CalendarApp.Web.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>CategoriesController over the real CategoryService, Unit of Work and SQL Server database.</summary>
public class CategoriesControllerTests : ServiceTestBase
{
    private (CategoriesController Controller, IDisposable Context) CreateController()
    {
        var context = Database.CreateContext();
        var controller = new CategoriesController(new CategoryService(new ApplicationUnitOfWork(context)), NullLogger<CategoriesController>.Instance);

        controller.WithUser(TestDatabase.BobId, "bob@test.com", Roles.Manager);
        return (controller, context);
    }

    private Task ArrangeCategoriesAsync() => ArrangeAsync(db => db.Categories.AddRange(
        new Category { Id = 1, Name = "Sport", Color = "#ff8c42", Icon = "bi-bicycle" },
        new Category { Id = 2, Name = "Other", Color = "#8d99ae" }));

    [Fact]
    public async Task Index_ReturnsCategoriesSortedByName()
    {
        await ArrangeCategoriesAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(new AdminListQuery(), CancellationToken.None);

        var model = Assert.IsType<PagedViewModel<CategoryViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(["Other", "Sport"], model.Items.Select(c => c.Name));
        Assert.Equal(2, model.TotalCount);
    }

    [Fact]
    public async Task Index_SearchFiltersByNameCaseInsensitively()
    {
        await ArrangeCategoriesAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Index(new AdminListQuery { Search = "OT" }, CancellationToken.None);

        var model = Assert.IsType<PagedViewModel<CategoryViewModel>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Other", Assert.Single(model.Items).Name);
        Assert.Equal("OT", model.Search);
    }

    [Fact]
    public async Task Create_Valid_SavesAndRedirectsWithMessage()
    {
        var (controller, context) = CreateController();
        using (context)
        {
            var result = await controller.Create(new CategoryViewModel { Name = "Lecture", Color = "#9d4edd", Icon = "bi-mortarboard" }, CancellationToken.None);

            Assert.Equal(nameof(CategoriesController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
            Assert.Equal("Category “Lecture” was created.", controller.TempData[AdminControllerBase.SuccessMessageKey]);
        }

        Assert.Equal("bi-mortarboard", await QueryAsync(db => db.Categories.Where(c => c.Name == "Lecture").Select(c => c.Icon).SingleAsync()));
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsViewWithFieldError()
    {
        await ArrangeCategoriesAsync();
        var (controller, context) = CreateController();
        using var _ = context;

        var result = await controller.Create(new CategoryViewModel { Name = "Sport", Color = "#000000" }, CancellationToken.None);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("A category with this name already exists.", Assert.Single(controller.ModelState[nameof(CategoryViewModel.Name)]!.Errors).ErrorMessage);
        Assert.Equal(2, await QueryAsync(db => db.Categories.CountAsync()));
    }

    [Fact]
    public async Task Create_InvalidModelState_DoesNotCallService()
    {
        var (controller, context) = CreateController();
        using var _ = context;
        controller.ModelState.AddModelError(nameof(CategoryViewModel.Name), "The name is required.");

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
            var result = await controller.Edit(1, new CategoryViewModel { Id = 1, Name = "Sport and movement", Color = "#00ff00", Icon = "bi-trophy" }, CancellationToken.None);
            Assert.IsType<RedirectToActionResult>(result);
        }

        var category = await QueryAsync(db => db.Categories.SingleAsync(c => c.Id == 1));
        Assert.Equal(("Sport and movement", "#00ff00", "bi-trophy"), (category.Name, category.Color, category.Icon));
    }

    [Fact]
    public async Task DeleteConfirmed_RemovesCategory_AndKeepsItsEventsWithoutCategory()
    {
        await ArrangeCategoriesAsync();
        await ArrangeAsync(db =>
        {
            db.Calendars.Add(new Calendar { Id = 1, Name = "Bob", Color = "#000000", OwnerId = TestDatabase.BobId });
            db.Events.Add(new Event { Id = 1, Title = "Football", CalendarId = 1, CategoryId = 1, StartDate = Now, EndDate = Now.AddHours(1) });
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
}

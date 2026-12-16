namespace CalendarApp.Tests.Web;

using System.Reflection;
using CalendarApp.Application.Common;
using CalendarApp.Web.Areas.Admin.Controllers;
using CalendarApp.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

/// <summary>Guards the authorization setup: Admin Area controllers can't forget their role check.</summary>
public class AuthorizationTests
{
    private static readonly IReadOnlyList<Type> AdminControllers = typeof(AdminControllerBase).Assembly.GetTypes()
        .Where(t => t.Namespace == typeof(AdminControllerBase).Namespace && t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
        .ToList();

    [Fact]
    public void AdminControllerBase_RequiresAdminOrManagerInAdminArea()
    {
        var area = typeof(AdminControllerBase).GetCustomAttribute<AreaAttribute>();
        var authorize = typeof(AdminControllerBase).GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal("Admin", area?.RouteValue);
        Assert.Equal($"{Roles.Admin},{Roles.Manager}", authorize?.Roles);
    }

    [Fact]
    public void EveryAdminAreaController_InheritsAdminControllerBase_AndNeverAllowsAnonymous()
    {
        Assert.NotEmpty(AdminControllers);
        Assert.All(AdminControllers, controller =>
        {
            Assert.True(controller.IsSubclassOf(typeof(AdminControllerBase)), $"{controller.Name} must inherit AdminControllerBase.");
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true));
            Assert.All(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                action => Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>()));
        });
    }

    [Fact]
    public void PublicPages_AllowAnonymous_ButLogoutRequiresSignIn()
    {
        Assert.NotNull(typeof(HomeController).GetCustomAttribute<AllowAnonymousAttribute>());

        var account = typeof(AccountController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.All(account.Where(m => m.Name is nameof(AccountController.Login) or nameof(AccountController.Register) or nameof(AccountController.AccessDenied)),
            action => Assert.NotNull(action.GetCustomAttribute<AllowAnonymousAttribute>()));
        Assert.Null(account.Single(m => m.Name == nameof(AccountController.Logout)).GetCustomAttribute<AllowAnonymousAttribute>());
    }
}

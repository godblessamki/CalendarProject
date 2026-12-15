namespace CalendarApp.Tests.Web;

using System.Reflection;
using CalendarApp.Application.Common;
using CalendarApp.Web.Areas.Admin.Controllers;
using CalendarApp.Web.Controllers;
using CalendarApp.Web.Controllers.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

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

    private static readonly IReadOnlyList<Type> ApiControllers = typeof(ApiControllerBase).Assembly.GetTypes()
        .Where(t => t.Namespace == typeof(ApiControllerBase).Namespace && t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
        .ToList();

    [Fact]
    public void ApiControllerBase_IsAnApiControllerRequiringTheBearerSchemeOnly()
    {
        var authorize = typeof(ApiControllerBase).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(typeof(ApiControllerBase).GetCustomAttribute<ApiControllerAttribute>());
        Assert.Equal(ApiAuth.Scheme, authorize?.AuthenticationSchemes);
        Assert.Null(authorize?.Roles);
    }

    [Fact]
    public void EveryApiController_InheritsApiControllerBase_AndOnlyTheAuthEndpointsAllowAnonymous()
    {
        Assert.NotEmpty(ApiControllers);
        Assert.All(ApiControllers, controller =>
        {
            Assert.True(controller.IsSubclassOf(typeof(ApiControllerBase)), $"{controller.Name} must inherit ApiControllerBase.");
            Assert.Equal(controller == typeof(AuthApiController), controller.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true) is not null);
            Assert.Null(controller.GetCustomAttribute<AuthorizeAttribute>(inherit: false));
            Assert.All(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                action => Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>()));
        });
    }

    [Fact]
    public void ApiControllers_AreOnlyReachableThroughApiRoutes_NotTheMvcDefaultRouteOrTheAdminArea()
    {
        Assert.All(ApiControllers, controller =>
        {
            Assert.Null(controller.GetCustomAttribute<AreaAttribute>());
            var prefix = controller.GetCustomAttribute<RouteAttribute>(inherit: false)?.Template;
            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(m => m.GetCustomAttributes().OfType<IRouteTemplateProvider>().FirstOrDefault())
                .Where(a => a is not null)
                .ToList();

            Assert.NotEmpty(actions);
            Assert.All(actions, action => Assert.StartsWith("api/", string.Join('/', new[] { prefix, action!.Template }.Where(t => !string.IsNullOrEmpty(t)))));
        });
    }
}

namespace CalendarApp.Tests.TestHelpers;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

/// <summary>Sets up the HTTP context, signed-in user and TempData of a controller under test.</summary>
public static class ControllerTestHelper
{
    public static TController WithUser<TController>(this TController controller, string userId, string userName, params string[] roles)
        where TController : ControllerBase
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId), new(ClaimTypes.Name, userName) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        if (controller is Controller mvcController)
        {
            mvcController.TempData = new TempDataDictionary(httpContext, new InMemoryTempDataProvider());
        }

        return controller;
    }

    private sealed class InMemoryTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> _data = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context) => _data;

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _data = values;
    }
}

using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class EndpointInventoryTests
{
    [Fact]
    public async Task Admin_endpoints_require_role_and_all_unsafe_mvc_actions_require_antiforgery()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        var actions = factory.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>().ToList();
        var csv = new StringBuilder("module,method,path,controller,action,access,authentication_schemes,policies,antiforgery,verification,notes\n");
        foreach (var action in actions.OrderBy(x => x.ControllerName).ThenBy(x => x.ActionName))
        {
            var roles = action.ControllerTypeInfo.GetCustomAttributes<AuthorizeAttribute>(true)
                .Concat(action.MethodInfo.GetCustomAttributes<AuthorizeAttribute>(true)).ToList();
            bool admin = action.RouteValues.TryGetValue("area", out var area) && area == "Admin" || roles.Any(x=>x.Roles?.Split(',').Contains("Admin")==true);
            if (admin) Assert.Contains(roles, x => x.Roles?.Split(',').Contains("Admin") == true);
            var methods = action.ActionConstraints?.OfType<HttpMethodActionConstraint>().SelectMany(x => x.HttpMethods).ToList() ?? new();
            bool csrf = action.FilterDescriptors.Any(x => x.Filter is AutoValidateAntiforgeryTokenAttribute or ValidateAntiForgeryTokenAttribute);
            bool api = action.ControllerName == "Integration";
            if(api && action.ActionName != "Catalog") {
                Assert.Contains(roles, x => x.Policy is "licenses:read" or "licenses:validate" or "orders:read");
                var policies=factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
                foreach(var attribute in roles.Where(x=>x.Policy is not null))
                    Assert.Contains(LicenseManager.Web.Services.ApiKeyAuthentication.SchemeName,(await policies.GetPolicyAsync(attribute.Policy!))!.AuthenticationSchemes);
            }
            if (methods.Any(x => x is "POST" or "PUT" or "PATCH" or "DELETE")) Assert.True(csrf || api, action.DisplayName);
            if (methods.Count == 0) methods.Add("ANY");
            string path = "/" + (action.AttributeRouteInfo?.Template ?? (action.ControllerName == "Home" && action.ActionName == "Index" ? "" :
                action.ControllerName + (action.ActionName == "Index" ? "" : "/" + action.ActionName) +
                (action.Parameters.Any(x => x.Name == "id") ? "/{id}" : ""))).TrimStart('/');
            foreach (string method in methods)
                csv.AppendLine(string.Join(',', new[] { admin ? "Admin" + action.ControllerName : action.ControllerName, method, path,
                    action.ControllerName + "Controller", action.ActionName, admin ? "Admin" : api && roles.Count>0 ? "ApiKey: "+string.Join(";",roles.Select(x=>x.Policy)) : roles.Count > 0 ? "Authenticated owner" : "Public",
                    api && roles.Count>0 ? "ApiKey" : roles.Count>0 ? "Identity.Application" : "None",
                    string.Join(";",roles.Where(x=>x.Policy is not null).Select(x=>x.Policy)),
                    method == "POST" ? csrf ? "Antiforgery" : api ? "API key header only" : "MISSING" : "Not applicable", "Runtime MVC metadata and protection tests",
                    "Identity static files and aliases excluded" }.Select(Escape)));
        }
        if (Environment.GetEnvironmentVariable("EXPORT_ENDPOINTS") == "1")
        {
            string web = factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
            string target = Path.Combine(Directory.GetParent(web)!.FullName, "docs", "actual-endpoints.csv");
            Assert.True(File.Exists(target));
            await File.WriteAllTextAsync(target, csv.ToString(), new UTF8Encoding(false));
        }
    }
    private static string Escape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}

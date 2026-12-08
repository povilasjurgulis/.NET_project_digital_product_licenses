using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LicenseManager.Web.Services;

public class ApiKeyAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, ApiKeyService keys) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string header=Request.Headers.Authorization.ToString();
        if(!header.StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase)) return AuthenticateResult.NoResult();
        var key=await keys.AuthenticateAsync(header[7..]);
        if(key is null) return AuthenticateResult.Fail("Invalid API credentials.");
        var claims=new List<Claim>{new(ClaimTypes.NameIdentifier,key.OwnerId),new("api_key_id",key.Id.ToString())};
        claims.AddRange(key.Scopes.Split(' ').Select(x=>new Claim("scope",x)));
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims,SchemeName)),SchemeName));
    }
    protected override Task HandleChallengeAsync(AuthenticationProperties properties) => Error(401,"A valid API key is required.");
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) => Error(403,"This key does not have the required permission.");
    private Task Error(int status,string title)
    {
        Response.StatusCode=status;
        if(status==401) Response.Headers.WWWAuthenticate="Bearer";
        return Response.WriteAsJsonAsync(new ProblemDetails{Status=status,Title=title,Type=$"https://httpstatuses.com/{status}"}, options:(System.Text.Json.JsonSerializerOptions?)null,contentType:"application/problem+json");
    }
}

using LearningPortal.Blazor;
using LearningPortal.Blazor.Components;
using LearningPortal.Application.Authorization;
using LearningPortal.Shared.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddBlazorPresentation(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/health");
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.MapPost("/auth/login", async (HttpContext context, IHttpClientFactory clients) =>
{
    var form = await context.Request.ReadFormAsync(context.RequestAborted);
    var email = form["email"].ToString().Trim();
    var password = form["password"].ToString();
    var returnUrl = form["returnUrl"].ToString();
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        return Results.LocalRedirect("/login?error=required");

    HttpResponseMessage response;
    try
    {
        response = await clients.CreateClient("AuthenticationApi")
            .PostAsJsonAsync("api/auth/login", new LoginRequest(email, password), context.RequestAborted);
    }
    catch (HttpRequestException)
    {
        return Results.LocalRedirect("/login?error=unavailable");
    }
    using (response)
    {
    if (!response.IsSuccessStatusCode)
        return Results.LocalRedirect("/login?error=invalid");

    var authentication = await response.Content.ReadFromJsonAsync<AuthenticationResponse>(
        cancellationToken: context.RequestAborted);
    if (authentication is null)
        return Results.LocalRedirect("/login?error=unavailable");

    var claims = ReadJwtClaims(authentication.AccessToken);
    var displayName = claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Name)?.Value;
    if (!string.IsNullOrWhiteSpace(displayName)
        && claims.All(claim => claim.Type != ApplicationClaimTypes.DisplayName))
        claims.Add(new Claim(ApplicationClaimTypes.DisplayName, displayName));
    foreach (var role in claims.Where(claim => claim.Type == ClaimTypes.Role).Select(claim => claim.Value).ToArray())
        if (claims.All(claim => claim.Type != ApplicationClaimTypes.Role || claim.Value != role))
            claims.Add(new Claim(ApplicationClaimTypes.Role, role));
    claims.Add(new Claim("portal_access_token", authentication.AccessToken));
    claims.Add(new Claim("portal_refresh_token", authentication.RefreshToken));

    var properties = new AuthenticationProperties
    {
        IsPersistent = true,
        AllowRefresh = true,
        ExpiresUtc = authentication.RefreshTokenExpiresAtUtc
    };
    properties.StoreTokens(
    [
        new AuthenticationToken { Name = "access_token", Value = authentication.AccessToken },
        new AuthenticationToken { Name = "refresh_token", Value = authentication.RefreshToken }
    ]);
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role)),
        properties);
    }

    var safeReturnUrl = Uri.IsWellFormedUriString(returnUrl, UriKind.Relative)
        && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//", StringComparison.Ordinal)
            ? returnUrl : "/";
    return Results.LocalRedirect(safeReturnUrl);
}).AllowAnonymous().DisableAntiforgery();

app.MapPost("/auth/logout", async (HttpContext context, IHttpClientFactory clients) =>
{
    var refreshToken = await context.GetTokenAsync("refresh_token");
    if (!string.IsNullOrWhiteSpace(refreshToken))
    {
        try
        {
            using var response = await clients.CreateClient("AuthenticationApi")
                .PostAsJsonAsync("api/auth/revoke", new RevokeTokenRequest(refreshToken), context.RequestAborted);
        }
        catch (HttpRequestException)
        {
            // Local sign-out must still succeed when the API is temporarily unavailable.
        }
    }
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect("/login?signedOut=true");
}).DisableAntiforgery();

await app.RunAsync();

static List<Claim> ReadJwtClaims(string token)
{
    var segments = token.Split('.');
    if (segments.Length != 3) throw new InvalidOperationException("The API returned an invalid access token.");
    using var document = JsonDocument.Parse(WebEncoders.Base64UrlDecode(segments[1]));
    var claims = new List<Claim>();
    foreach (var property in document.RootElement.EnumerateObject())
    {
        var claimType = property.Name switch
        {
            "role" => ClaimTypes.Role,
            "name" => ClaimTypes.Name,
            "email" => ClaimTypes.Email,
            "sub" => ClaimTypes.NameIdentifier,
            _ => property.Name
        };
        if (property.Value.ValueKind == JsonValueKind.Array)
        {
            claims.AddRange(property.Value.EnumerateArray()
                .Where(value => value.ValueKind == JsonValueKind.String)
                .Select(value => new Claim(claimType, value.GetString()!)));
        }
        else if (property.Value.ValueKind == JsonValueKind.String)
        {
            claims.Add(new Claim(claimType, property.Value.GetString()!));
        }
    }
    return claims;
}

/// <summary>Provides a public entry point for integration-test hosting.</summary>
public partial class Program;

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LearningPortal.Shared.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.WebUtilities;

namespace LearningPortal.Blazor.Services;

/// <summary>Forwards and refreshes the signed-in browser session's API bearer token.</summary>
public sealed class CurrentBearerTokenHandler(
    IHttpContextAccessor httpContextAccessor,
    IHttpClientFactory httpClientFactory,
    AuthenticationStateProvider authenticationStateProvider,
    PortalTokenStore tokenStore) : DelegatingHandler
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Headers.Authorization is null)
        {
            await EnsureTokenAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(tokenStore.AccessToken))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenStore.AccessToken);
        }
        return await base.SendAsync(request, cancellationToken);
    }

    private async Task EnsureTokenAsync(CancellationToken cancellationToken)
    {
        var context = httpContextAccessor.HttpContext;
        if (string.IsNullOrWhiteSpace(tokenStore.AccessToken) && context is not null)
        {
            tokenStore.AccessToken = await context.GetTokenAsync("access_token");
            tokenStore.RefreshToken = await context.GetTokenAsync("refresh_token");
        }
        if (string.IsNullOrWhiteSpace(tokenStore.AccessToken))
        {
            var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
            tokenStore.AccessToken = user.FindFirst("portal_access_token")?.Value;
            tokenStore.RefreshToken = user.FindFirst("portal_refresh_token")?.Value;
        }
        tokenStore.AccessTokenExpiresAtUtc = ReadExpiry(tokenStore.AccessToken);
        if (string.IsNullOrWhiteSpace(tokenStore.AccessToken)
            || tokenStore.AccessTokenExpiresAtUtc > DateTimeOffset.UtcNow.AddSeconds(30)
            || string.IsNullOrWhiteSpace(tokenStore.RefreshToken)) return;

        await tokenStore.RefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (tokenStore.AccessTokenExpiresAtUtc > DateTimeOffset.UtcNow.AddSeconds(30)) return;
                    using var response = await httpClientFactory.CreateClient("AuthenticationApi")
                .PostAsJsonAsync("api/auth/refresh",
                    new RefreshTokenRequest(tokenStore.RefreshToken), cancellationToken);
            if (!response.IsSuccessStatusCode) return;
            var refreshed = await response.Content.ReadFromJsonAsync<AuthenticationResponse>(
                cancellationToken: cancellationToken);
            if (refreshed is null) return;
            tokenStore.AccessToken = refreshed.AccessToken;
            tokenStore.RefreshToken = refreshed.RefreshToken;
            tokenStore.AccessTokenExpiresAtUtc = refreshed.AccessTokenExpiresAtUtc;
        }
        finally
        {
            tokenStore.RefreshLock.Release();
        }
    }

    private static DateTimeOffset ReadExpiry(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return DateTimeOffset.MinValue;
        try
        {
            var segments = token.Split('.');
            using var document = JsonDocument.Parse(WebEncoders.Base64UrlDecode(segments[1]));
            return document.RootElement.TryGetProperty("exp", out var exp)
                ? DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64())
                : DateTimeOffset.MinValue;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or IndexOutOfRangeException)
        {
            return DateTimeOffset.MinValue;
        }
    }
}

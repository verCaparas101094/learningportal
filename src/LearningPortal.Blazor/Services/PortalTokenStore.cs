#pragma warning disable CS1591
namespace LearningPortal.Blazor.Services;

public sealed class PortalTokenStore
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTimeOffset AccessTokenExpiresAtUtc { get; set; }
    public SemaphoreSlim RefreshLock => _refreshLock;
}

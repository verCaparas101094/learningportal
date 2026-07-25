#pragma warning disable CS1591
namespace LearningPortal.Shared.UserManagement;

public sealed record CreateUserRequest(string Email, string DisplayName, string Password, string Role);

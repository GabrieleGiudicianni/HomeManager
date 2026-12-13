using Microsoft.AspNetCore.Identity;

namespace HomeManager.Infrastructure.Identity;

/// <summary>
/// Application user, extending the ASP.NET Core Identity user.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;
using HomeManager.Api.Contracts;
using HomeManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HomeManager.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    /// <summary>
    /// Maps ASP.NET Identity error codes to the stable codes translated by clients.
    /// </summary>
    private static readonly Dictionary<string, string> IdentityErrorCodes = new()
    {
        ["DuplicateEmail"] = "email_already_used",
        ["DuplicateUserName"] = "email_already_used",
        ["InvalidEmail"] = "email_invalid",
        ["InvalidUserName"] = "email_invalid",
        ["PasswordTooShort"] = "password_too_short",
        ["PasswordRequiresDigit"] = "password_requires_digit",
        ["PasswordRequiresLower"] = "password_requires_lower",
        ["PasswordRequiresUpper"] = "password_requires_upper",
        ["PasswordRequiresNonAlphanumeric"] = "password_requires_non_alphanumeric",
        ["PasswordRequiresUniqueChars"] = "password_requires_unique_chars",
    };

    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public AuthController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    {
        _users = users;
        _signIn = signIn;
    }

    public sealed record RegisterRequest(
        [Required(ErrorMessage = "required"), StringLength(50, MinimumLength = 1, ErrorMessage = "length_invalid")]
        string DisplayName,
        [Required(ErrorMessage = "required"), EmailAddress(ErrorMessage = "email_invalid")]
        string Email,
        [Required(ErrorMessage = "required"), MinLength(8, ErrorMessage = "password_too_short")]
        string Password);

    public sealed record LoginRequest(
        [Required(ErrorMessage = "required"), EmailAddress(ErrorMessage = "email_invalid")]
        string Email,
        [Required(ErrorMessage = "required")] string Password,
        bool RememberMe = false);

    public sealed record UserResponse(Guid Id, string DisplayName, string Email);

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            DisplayName = request.DisplayName.Trim(),
        };

        var result = await _users.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(error => new ApiError(
                    IdentityErrorCodes.GetValueOrDefault(error.Code, "identity_error"),
                    error.Description))
                .DistinctBy(error => error.Code)
                .ToList();

            return BadRequest(new ApiValidationError(
                "validation_failed",
                "One or more validation errors occurred.",
                errors));
        }

        await _signIn.SignInAsync(user, isPersistent: true);

        return Ok(ToResponse(user));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email.Trim());

        if (user is null)
        {
            return Unauthorized();
        }

        var result = await _signIn.PasswordSignInAsync(
            user,
            request.Password,
            request.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Unauthorized();
        }

        return Ok(ToResponse(user));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var user = await _users.GetUserAsync(User);

        return user is null
            ? Unauthorized()
            : Ok(ToResponse(user));
    }

    private static UserResponse ToResponse(ApplicationUser user)
        => new(user.Id, user.DisplayName, user.Email ?? string.Empty);
}

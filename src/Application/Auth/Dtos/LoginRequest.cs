using System.ComponentModel.DataAnnotations;

namespace VeterinaryClinic.Application.Auth.Dtos;

/// <summary>
/// Request payload for <c>POST /auth/login</c>.
/// </summary>
public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

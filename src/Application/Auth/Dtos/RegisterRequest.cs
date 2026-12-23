using System.ComponentModel.DataAnnotations;
using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Application.Auth.Dtos;

/// <summary>
/// Request payload for <c>POST /auth/register</c>.
/// </summary>
public sealed class RegisterRequest
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [EnumDataType(typeof(Role), ErrorMessage = "Role must be a valid value (1 = Admin, 2 = Veterinarian, 3 = PetOwner).")]
    public Role Role { get; init; }
}

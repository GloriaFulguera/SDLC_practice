namespace VeterinaryClinic.Domain.Users;

/// <summary>
/// Defines the roles available in the system for Role-Based Access Control.
/// Integer values are stored in the database; do not change existing values.
/// </summary>
public enum Role
{
    Admin = 1,
    Veterinarian = 2,
    PetOwner = 3
}

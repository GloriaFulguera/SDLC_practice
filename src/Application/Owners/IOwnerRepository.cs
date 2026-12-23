using VeterinaryClinic.Application.Common;
using VeterinaryClinic.Domain.Owners;

namespace VeterinaryClinic.Application.Owners;

/// <summary>
/// Repository for <see cref="Owner"/> persistence and owner-specific queries.
/// </summary>
public interface IOwnerRepository : IRepository<Owner>
{
    /// <summary>
    /// Finds an owner by their phone number.
    /// Returns <c>null</c> if no active (non-deleted) owner has that number.
    /// </summary>
    /// <param name="phone">The exact phone number to search for.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<Owner?> FindByPhoneAsync(string phone, CancellationToken ct = default);
}

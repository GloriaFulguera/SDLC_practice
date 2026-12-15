using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Application.Users;
using VeterinaryClinic.Domain.Users;

namespace VeterinaryClinic.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IUserRepository"/>.
/// </summary>
public sealed class UserRepository : RepositoryBase<User>, IUserRepository
{
    public UserRepository(VeterinaryClinicDbContext context) : base(context) { }

    /// <inheritdoc/>
    public async Task<User?> FindByEmailAsync(string email, CancellationToken ct = default)
        => await Context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower(), ct);
}

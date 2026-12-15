using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using VeterinaryClinic.Application.Auth;
using VeterinaryClinic.Infrastructure.Auth;
using VeterinaryClinic.Infrastructure.Persistence;

namespace IntegrationTests;

/// <summary>
/// Custom <see cref="WebApplicationFactory{TProgram}"/> for integration tests.
/// <para>
/// Replaces the PostgreSQL <see cref="VeterinaryClinicDbContext"/> with an isolated
/// EF Core InMemory database so integration tests run without a live database.
/// </para>
/// <para>
/// <strong>EF Core 9 two-provider restriction:</strong> When <c>AddDbContext(UseNpgsql)</c>
/// is called in <c>Program.cs</c>, EF Core registers provider-specific services (including
/// the provider's <c>IDatabaseProvider</c> implementation).  EF Core 9 introduced a strict
/// check that throws when it detects services from more than one database provider in the
/// service container — even if those services are only listed and never resolved for the
/// same DbContext.  To avoid this, <em>all</em> services whose service type or
/// implementation type originates from the EF Core or Npgsql assemblies are removed before
/// re-registering with InMemory.  <c>AddDbContext(UseInMemoryDatabase)</c> then re-adds all
/// EF Core core services alongside the InMemory provider services, leaving a clean
/// single-provider setup.
/// </para>
/// </summary>
public class VeterinaryClinicWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"TestDb_{Guid.NewGuid():N}";
    private readonly InMemoryDatabaseRoot _dbRoot = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // ── Strip all EF Core + Npgsql services, re-register InMemory ─────────
        // No ConfigureAppConfiguration override is needed.  The JWT key is read by
        // Program.cs at startup from appsettings.Development.json and the SAME key
        // is used by IOptions<JwtSettings> (through the lazy options pipeline), so
        // tokens generated during tests are always valid for the middleware.
        // The connection string in appsettings.Development.json points to a local
        // PostgreSQL instance, but the DbContext is fully replaced with InMemory
        // in the ConfigureServices block below before any connection is attempted.
        builder.ConfigureServices(services =>
        {
            // Remove every service descriptor whose service-type or implementation
            // comes from any EF Core or Npgsql assembly.  This cleans out the Npgsql
            // provider registration that Program.cs added, allowing the InMemory
            // registration below to be the sole database provider.
            var efCoreAssemblyPrefixes = new[]
            {
                "Microsoft.EntityFrameworkCore",
                "Npgsql.EntityFrameworkCore"
            };

            var toRemove = services
                .Where(d => IsFromEfOrNpgsql(d, efCoreAssemblyPrefixes))
                .ToList();

            foreach (var d in toRemove)
                services.Remove(d);

            // Re-register with InMemory only.  AddDbContext re-adds all EF Core
            // core services it needs alongside the InMemory provider.
            services.AddDbContext<VeterinaryClinicDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName, _dbRoot));

            // Replace the password hasher with a low work factor for fast tests.
            var hasherDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IPasswordHasher));
            if (hasherDescriptor is not null)
                services.Remove(hasherDescriptor);

            services.AddSingleton<IPasswordHasher>(new BcryptPasswordHasher(workFactor: 4));
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static bool IsFromEfOrNpgsql(ServiceDescriptor d, string[] prefixes)
    {
        // Check the service-type assembly
        if (IsFromAssembly(d.ServiceType, prefixes)) return true;

        // Check implementation type (for type-based registrations)
        if (d.ImplementationType is not null && IsFromAssembly(d.ImplementationType, prefixes))
            return true;

        // Check implementation instance (for instance-based registrations)
        if (d.ImplementationInstance is not null
            && IsFromAssembly(d.ImplementationInstance.GetType(), prefixes))
            return true;

        return false;
    }

    private static bool IsFromAssembly(Type type, string[] prefixes)
    {
        var assemblyName = type.Assembly.GetName().Name;
        if (assemblyName is null) return false;
        return prefixes.Any(p => assemblyName.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }
}

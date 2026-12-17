using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using DDRP.EF;

namespace DDRP.EF;

/// <summary>
/// Design-time context factory for EF Core commands.
/// </summary>
public class DesignTimeDdrpContextFactory : IDesignTimeDbContextFactory<DdrpContext>
{
    /// <summary>
    /// Creates an instance of <see cref="DdrpContext"/> for EF tools.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>SQL Server-configured context.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the environment variable is missing.</exception>
    public DdrpContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("DDRP_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("The DDRP_CONNECTION_STRING environment variable is required to create the design-time EF context.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<DdrpContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new DdrpContext(optionsBuilder.Options);
    }
}

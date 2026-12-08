using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef migrations</c> build the context without starting the API. The connection
/// string only matters for commands that touch a database, such as <c>database update</c>.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GymBookingDbContext>
{
    public GymBookingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__GymBooking")
            ?? DependencyInjection.LocalDevelopmentConnectionString;

        var options = new DbContextOptionsBuilder<GymBookingDbContext>().UseSqlServer(connectionString).Options;
        return new GymBookingDbContext(options);
    }
}
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using GymBooking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(GymBooking.Api.IntegrationTests.GymBookingApiFactory))]

namespace GymBooking.Api.IntegrationTests;

/// <summary>
/// The real API on a real SQL Server, started once for the whole test assembly. Tests create
/// their own gym, members and sessions, so they never depend on each other's data.
/// </summary>
public sealed class GymBookingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    public async ValueTask InitializeAsync()
    {
        await _sqlServer.StartAsync();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GymBookingDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The container's default connection string points at master; the app gets its own database.
        var connectionString = new SqlConnectionStringBuilder(_sqlServer.GetConnectionString()) { InitialCatalog = "GymBookingTests" };
        builder.UseSetting("ConnectionStrings:GymBooking", connectionString.ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "false");
    }

    /// <summary>Saves a new gym with the given policy (default policy when null).</summary>
    internal async Task<Gym> AddGymAsync(BookingPolicy? policy = null)
    {
        var gym = Gym.Create("Test Gym", $"gym-{Guid.NewGuid():N}"[..20], "Asia/Manila", policy ?? BookingPolicy.Default).Value;
        await SaveAsync(db => db.Gyms.Add(gym));
        return gym;
    }

    internal async Task<IReadOnlyList<Member>> AddMembersAsync(GymId gymId, int count)
    {
        var membership = Membership.Create(Now.AddDays(-30), Now.AddYears(1)).Value;
        var members = Enumerable.Range(0, count)
            .Select(_ =>
            {
                var unique = Guid.NewGuid().ToString("N");
                return Member.Register(gymId, $"user-{unique}", "Test Member", Email.Create($"{unique}@example.com").Value, membership, Now).Value;
            })
            .ToList();

        await SaveAsync(db => db.Members.AddRange(members));
        return members;
    }

    /// <summary>Saves a one-hour session starting at <paramref name="start"/> (default: one day from now).</summary>
    internal async Task<ClassSession> AddSessionAsync(GymId gymId, int capacity, DateTimeOffset? start = null, string title = "Spin")
    {
        var startsAt = start ?? Now.AddDays(1);
        var session = ClassSession.Schedule(
            gymId, title, "Jo Tan", TimeSlot.Create(startsAt, startsAt.AddHours(1)).Value, Capacity.Create(capacity).Value, Now).Value;

        await SaveAsync(db => db.ClassSessions.Add(session));
        return session;
    }

    /// <summary>Loads a session with its bookings through a fresh context, as a new request would.</summary>
    internal async Task<ClassSession> LoadSessionAsync(ClassSessionId id)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
        return await db.ClassSessions.AsNoTracking().SingleAsync(session => session.Id == id);
    }

    /// <summary>Suspends a member, as the front desk would, through a fresh context.</summary>
    internal async Task SuspendMemberAsync(MemberId id)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
        var member = await db.Members.SingleAsync(candidate => candidate.Id == id);
        member.Suspend(Now).IsSuccess.ShouldBeTrue();
        await db.SaveChangesAsync();
    }

    /// <summary>A client that sends the Development sign-in headers: a member, staff of a gym, or both.</summary>
    internal HttpClient CreateClientAs(MemberId? member = null, GymId? staffOf = null)
    {
        var client = CreateClient();
        if (member is { } memberId)
        {
            client.DefaultRequestHeaders.Add("X-Member-Id", memberId.Value.ToString());
        }

        if (staffOf is { } gymId)
        {
            client.DefaultRequestHeaders.Add("X-Staff-Gym-Id", gymId.Value.ToString());
        }

        return client;
    }

    private async Task SaveAsync(Action<GymBookingDbContext> change)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>();
        change(db);
        await db.SaveChangesAsync();
    }
}
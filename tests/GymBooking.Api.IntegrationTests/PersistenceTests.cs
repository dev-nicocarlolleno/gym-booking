using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.ClassSessions.Commands.BookClassSession;
using GymBooking.Application.ClassSessions.Commands.CancelBooking;
using GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Api.IntegrationTests;

/// <summary>Commands go through the real pipeline and EF Core, and the result is read back from SQL Server.</summary>
public sealed class PersistenceTests(GymBookingApiFactory factory)
{
    private async Task<TResult> SendAsync<TResult>(Func<IServiceProvider, Task<TResult>> send)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await send(scope.ServiceProvider);
    }

    [Fact]
    public async Task ScheduledSession_IsStoredWithEveryValue()
    {
        var gym = await factory.AddGymAsync();
        var start = GymBookingApiFactory.Now.AddDays(3);

        var id = await SendAsync(services => services.GetRequiredService<ICommandHandler<ScheduleClassSessionCommand, ClassSessionId>>()
            .HandleAsync(new(gym.Id, "Pilates", "Mia Santos", start, start.AddMinutes(45), 15), TestContext.Current.CancellationToken));

        var stored = await factory.LoadSessionAsync(id.Value);
        stored.Title.ShouldBe("Pilates");
        stored.Capacity.Value.ShouldBe(15);
        stored.TimeSlot.StartUtc.ShouldBe(start);
        stored.TimeSlot.Duration.ShouldBe(TimeSpan.FromMinutes(45));
        stored.Status.ShouldBe(ClassSessionStatus.Scheduled);
    }

    [Fact]
    public async Task Gym_RoundTripsItsBookingPolicy()
    {
        var policy = BookingPolicy.Create(TimeSpan.FromDays(10), TimeSpan.FromHours(6), TimeSpan.FromMinutes(20), TimeSpan.FromMinutes(5), 7).Value;
        var gym = await factory.AddGymAsync(policy);

        await using var scope = factory.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<GymBookingDbContext>().Gyms.AsNoTracking()
            .SingleAsync(candidate => candidate.Id == gym.Id, TestContext.Current.CancellationToken);

        stored.BookingPolicy.ShouldBe(policy);
    }

    [Fact]
    public async Task BookingsAndWaitlistPromotion_AreStoredWithTheSession()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 1);
        var members = await factory.AddMembersAsync(gym.Id, 2);
        var ct = TestContext.Current.CancellationToken;

        var first = await SendAsync(services => services.GetRequiredService<ICommandHandler<BookClassSessionCommand, BookingId>>()
            .HandleAsync(new(session.Id, members[0].Id), ct));
        var second = await SendAsync(services => services.GetRequiredService<ICommandHandler<BookClassSessionCommand, BookingId>>()
            .HandleAsync(new(session.Id, members[1].Id), ct));

        var afterBooking = await factory.LoadSessionAsync(session.Id);
        afterBooking.Bookings.Single(booking => booking.Id == first.Value).Status.ShouldBe(BookingStatus.Confirmed);
        afterBooking.Bookings.Single(booking => booking.Id == second.Value).Status.ShouldBe(BookingStatus.Waitlisted);
        afterBooking.Bookings.Single(booking => booking.Id == second.Value).Sequence.ShouldBe(2);

        var cancelled = await SendAsync(services => services.GetRequiredService<ICommandHandler<CancelBookingCommand>>()
            .HandleAsync(new(session.Id, first.Value, members[0].Id), ct));

        cancelled.IsSuccess.ShouldBeTrue();
        var afterCancel = await factory.LoadSessionAsync(session.Id);
        afterCancel.Bookings.Single(booking => booking.Id == first.Value).Status.ShouldBe(BookingStatus.Cancelled);
        afterCancel.Bookings.Single(booking => booking.Id == second.Value).Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task DuplicateSlug_IsARealError_NotAConcurrencyConflict()
    {
        var existing = await factory.AddGymAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var duplicate = Gym.Create("Copy", existing.Slug, "Asia/Manila", BookingPolicy.Default).Value;
        scope.ServiceProvider.GetRequiredService<GymBookingDbContext>().Gyms.Add(duplicate);

        var exception = await Should.ThrowAsync<DbUpdateException>(
            () => scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken));

        exception.ShouldNotBeOfType<DbUpdateConcurrencyException>();
    }
}
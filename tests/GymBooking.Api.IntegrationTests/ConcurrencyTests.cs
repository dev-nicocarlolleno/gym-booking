using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.ClassSessions.Commands.BookClassSession;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Api.IntegrationTests;

/// <summary>
/// Many members book the same class at the same moment, each in its own request, against a real
/// SQL Server. The rowversion check and the retrying transaction must keep the rules intact.
/// </summary>
public sealed class ConcurrencyTests(GymBookingApiFactory factory)
{
    private async Task<Result<BookingId>[]> BookInParallelAsync(ClassSessionId sessionId, IEnumerable<MemberId> memberIds)
    {
        var ct = TestContext.Current.CancellationToken;
        using var start = new SemaphoreSlim(0);

        var requests = memberIds.Select(memberId => Task.Run(async () =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<BookClassSessionCommand, BookingId>>();
            await start.WaitAsync(ct);
            return await handler.HandleAsync(new BookClassSessionCommand(sessionId, memberId), ct);
        }, ct)).ToList();

        start.Release(requests.Count);
        return await Task.WhenAll(requests);
    }

    [Fact]
    public async Task ParallelBookings_NeverConfirmMoreThanCapacity()
    {
        const int capacity = 3;
        const int waitlist = 5;
        var gym = await factory.AddGymAsync(BookingPolicy.Create(TimeSpan.FromDays(7), TimeSpan.FromHours(2), TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(15), waitlist).Value);
        var session = await factory.AddSessionAsync(gym.Id, capacity);
        var members = await factory.AddMembersAsync(gym.Id, 20);

        var results = await BookInParallelAsync(session.Id, members.Select(member => member.Id));

        var stored = await factory.LoadSessionAsync(session.Id);
        var successes = results.Count(result => result.IsSuccess);
        var confirmed = stored.Bookings.Count(booking => booking.Status == BookingStatus.Confirmed);
        var waitlisted = stored.Bookings.Count(booking => booking.Status == BookingStatus.Waitlisted);

        confirmed.ShouldBe(Math.Min(capacity, successes));
        waitlisted.ShouldBe(successes - confirmed);
        waitlisted.ShouldBeLessThanOrEqualTo(waitlist);
        stored.Bookings.Count.ShouldBe(successes);
        results.Where(result => result.IsSuccess).Select(result => result.Value).ShouldBeUnique();
        results.Where(result => result.IsFailure)
            .ShouldAllBe(result => result.Error == ClassSessionErrors.Full || result.Error == PersistenceErrors.ConcurrencyConflict);
        successes.ShouldBeGreaterThanOrEqualTo(capacity);
    }

    [Fact]
    public async Task SameMemberBookingTwiceAtOnce_GetsOneBooking()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 10);
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();

        var results = await BookInParallelAsync(session.Id, Enumerable.Repeat(member.Id, 5));

        var stored = await factory.LoadSessionAsync(session.Id);
        stored.Bookings.ShouldHaveSingleItem().MemberId.ShouldBe(member.Id);
        results.Count(result => result.IsSuccess).ShouldBe(1);
        results.Where(result => result.IsFailure)
            .ShouldAllBe(result => result.Error == ClassSessionErrors.AlreadyBooked || result.Error == PersistenceErrors.ConcurrencyConflict);
    }

    [Fact]
    public async Task TwoSavesWithTheSameClockValue_StillConflict()
    {
        // The session was scheduled at Now, so booking at Now leaves UpdatedAtUtc unchanged:
        // without the unit of work's guard, EF Core would skip the session UPDATE and both saves win.
        var ct = TestContext.Current.CancellationToken;
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 1);
        var members = await factory.AddMembersAsync(gym.Id, 2);

        await using var first = factory.Services.CreateAsyncScope();
        await using var second = factory.Services.CreateAsyncScope();
        var firstSession = await LoadForUpdateAsync(first, session.Id, ct);
        var secondSession = await LoadForUpdateAsync(second, session.Id, ct);

        firstSession.Book(members[0], gym, GymBookingApiFactory.Now).IsSuccess.ShouldBeTrue();
        secondSession.Book(members[1], gym, GymBookingApiFactory.Now).IsSuccess.ShouldBeTrue();

        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct);
        await Should.ThrowAsync<ConcurrencyConflictException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct));

        (await factory.LoadSessionAsync(session.Id)).Bookings.ShouldHaveSingleItem().MemberId.ShouldBe(members[0].Id);
    }

    private static async Task<ClassSession> LoadForUpdateAsync(AsyncServiceScope scope, ClassSessionId id, CancellationToken ct) =>
        (await scope.ServiceProvider.GetRequiredService<IClassSessionRepository>().GetByIdAsync(id, ct))!;
}
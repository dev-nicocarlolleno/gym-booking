using System.Net;
using System.Net.Http.Json;
using GymBooking.Api.Controllers.Requests;
using GymBooking.Application.Abstractions.Authorization;
using GymBooking.Application.ClassSessions.Queries.GetClassSession;
using GymBooking.Application.ClassSessions.Queries.GetMyBooking;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using Microsoft.AspNetCore.Mvc;

namespace GymBooking.Api.IntegrationTests;

/// <summary>The business API over HTTP: routing, sign-in, status codes and bodies.</summary>
public sealed class ClassSessionsApiTests(GymBookingApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Uri Url(string path) => new(path, UriKind.Relative);

    [Fact]
    public async Task Booking_WithoutSignIn_Returns401Problem()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 5);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task MemberHeaderThatIsNotAGuid_Returns401()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 5);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Member-Id", "not-a-guid");

        using var response = await client.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task BookingFlow_ConfirmsWaitlistsAndPromotesOverHttp()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 1);
        var members = await factory.AddMembersAsync(gym.Id, 2);
        using var first = factory.CreateClientAs(members[0].Id);
        using var second = factory.CreateClientAs(members[1].Id);

        using var firstBooked = await first.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);
        using var secondBooked = await second.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);

        firstBooked.StatusCode.ShouldBe(HttpStatusCode.Created);
        var firstBooking = await firstBooked.ReadAsync<BookingResponse>();
        firstBooking.Status.ShouldBe(BookingStatus.Confirmed);
        firstBooking.WaitlistPosition.ShouldBeNull();
        firstBooked.Headers.Location!.ToString().ShouldEndWith($"/api/class-sessions/{session.Id.Value}/bookings/{firstBooking.Id}");

        var secondBooking = await secondBooked.ReadAsync<BookingResponse>();
        secondBooking.Status.ShouldBe(BookingStatus.Waitlisted);
        secondBooking.WaitlistPosition.ShouldBe(1);

        using var cancelled = await first.DeleteAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings/{firstBooking.Id}"), Ct);
        cancelled.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var promoted = await second.GetFromJsonAsync<BookingResponse>(Url($"/api/class-sessions/{session.Id.Value}/bookings/{secondBooking.Id}"), Json.Options, Ct);
        promoted!.Status.ShouldBe(BookingStatus.Confirmed);
        promoted.WaitlistPosition.ShouldBeNull();
    }

    [Fact]
    public async Task BookingTwice_Returns409WithTheDomainErrorCode()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 5);
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();
        using var client = factory.CreateClientAs(member.Id);

        using var _ = await client.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);
        using var again = await client.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);

        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await again.ReadAsync<ProblemDetails>();
        problem.Extensions["errorCode"]!.ToString().ShouldBe(ClassSessionErrors.AlreadyBooked.Code);
    }

    [Fact]
    public async Task AnotherMembersBooking_IsNotFound()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 5);
        var members = await factory.AddMembersAsync(gym.Id, 2);
        using var owner = factory.CreateClientAs(members[0].Id);
        using var stranger = factory.CreateClientAs(members[1].Id);
        using var booked = await owner.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);
        var booking = await booked.ReadAsync<BookingResponse>();

        using var read = await stranger.GetAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings/{booking.Id}"), Ct);
        using var cancel = await stranger.DeleteAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings/{booking.Id}"), Ct);

        read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        cancel.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Scheduling_NeedsStaff()
    {
        var gym = await factory.AddGymAsync();
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();
        using var memberClient = factory.CreateClientAs(member.Id);
        var start = GymBookingApiFactory.Now.AddDays(2);

        using var response = await memberClient.PostAsJsonAsync(
            Url("/api/class-sessions"), new ScheduleClassSessionRequest("Yoga", "Mia", start, start.AddHours(1), 10), Json.Options, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task StaffSchedules_ThenTheSessionCanBeRead()
    {
        var gym = await factory.AddGymAsync();
        using var staff = factory.CreateClientAs(staffOf: gym.Id);
        var start = GymBookingApiFactory.Now.AddDays(2);

        using var response = await staff.PostAsJsonAsync(
            Url("/api/class-sessions"), new ScheduleClassSessionRequest("Yoga", "Mia", start, start.AddHours(1), 10), Json.Options, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.ReadAsync<ClassSessionResponse>();
        created.Title.ShouldBe("Yoga");
        created.AvailableSeats.ShouldBe(10);
        created.Status.ShouldBe(ClassSessionStatus.Scheduled);

        var read = await staff.GetFromJsonAsync<ClassSessionResponse>(response.Headers.Location, Json.Options, Ct);
        read.ShouldBe(created);
    }

    [Fact]
    public async Task InvalidSchedule_Returns400WithFieldErrors()
    {
        var gym = await factory.AddGymAsync();
        using var staff = factory.CreateClientAs(staffOf: gym.Id);
        var start = GymBookingApiFactory.Now.AddDays(2);

        using var response = await staff.PostAsJsonAsync(
            Url("/api/class-sessions"), new ScheduleClassSessionRequest("", "Mia", start, start.AddHours(1), 0), Json.Options, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        problem.Errors.Keys.ShouldContain("Capacity");
        problem.Extensions["errorCode"]!.ToString().ShouldBe("Validation.Failed");
    }

    [Fact]
    public async Task MalformedBody_Returns400WithTheSameErrorCode()
    {
        using var staff = factory.CreateClientAs(staffOf: GymId.New());
        using var body = new StringContent("{ \"title\": ", System.Text.Encoding.UTF8, "application/json");

        using var response = await staff.PostAsync(Url("/api/class-sessions"), body, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadAsync<ValidationProblemDetails>()).Extensions["errorCode"]!.ToString().ShouldBe("Validation.Failed");
    }

    [Fact]
    public async Task StaffChecksInAndCancelsTheClass()
    {
        var gym = await factory.AddGymAsync();
        var soon = await factory.AddSessionAsync(gym.Id, capacity: 5, start: DateTimeOffset.UtcNow.AddMinutes(10));
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();
        using var memberClient = factory.CreateClientAs(member.Id);
        using var staff = factory.CreateClientAs(staffOf: gym.Id);
        using var booked = await memberClient.PostAsync(Url($"/api/class-sessions/{soon.Id.Value}/bookings"), content: null, Ct);
        var booking = await booked.ReadAsync<BookingResponse>();

        using var checkedIn = await staff.PostAsync(Url($"/api/class-sessions/{soon.Id.Value}/bookings/{booking.Id}/check-in"), content: null, Ct);
        checkedIn.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var later = await factory.AddSessionAsync(gym.Id, capacity: 5);
        using var cancelled = await staff.PostAsJsonAsync(
            Url($"/api/class-sessions/{later.Id.Value}/cancel"), new CancelClassSessionRequest("Instructor is ill"), Json.Options, Ct);
        cancelled.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var read = await staff.GetFromJsonAsync<ClassSessionResponse>(Url($"/api/class-sessions/{later.Id.Value}"), Json.Options, Ct);
        read!.Status.ShouldBe(ClassSessionStatus.Cancelled);
        read.CancellationReason.ShouldBe("Instructor is ill");
    }

    [Fact]
    public async Task UnknownSession_Returns404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Url($"/api/class-sessions/{Guid.NewGuid()}"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.ReadAsync<ProblemDetails>()).Extensions["errorCode"]!.ToString().ShouldBe(ClassSessionErrors.NotFound.Code);
    }

    [Fact]
    public async Task StaffSchedule_AtTheirOwnGym()
    {
        var gym = await factory.AddGymAsync();
        using var staff = factory.CreateClientAs(staffOf: gym.Id);
        var start = GymBookingApiFactory.Now.AddDays(2);

        using var response = await staff.PostAsJsonAsync(
            Url("/api/class-sessions"), new ScheduleClassSessionRequest("Yoga", "Mia", start, start.AddHours(1), 10), Json.Options, Ct);

        (await response.ReadAsync<ClassSessionResponse>()).GymId.ShouldBe(gym.Id.Value);
    }

    [Fact]
    public async Task StaffOfAnotherGym_CannotCancelOrCheckIn()
    {
        var gym = await factory.AddGymAsync();
        var otherGym = await factory.AddGymAsync();
        var soon = await factory.AddSessionAsync(gym.Id, capacity: 5, start: DateTimeOffset.UtcNow.AddMinutes(10));
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();
        using var memberClient = factory.CreateClientAs(member.Id);
        using var outsider = factory.CreateClientAs(staffOf: otherGym.Id);
        using var booked = await memberClient.PostAsync(Url($"/api/class-sessions/{soon.Id.Value}/bookings"), content: null, Ct);
        var booking = await booked.ReadAsync<BookingResponse>();

        using var checkIn = await outsider.PostAsync(Url($"/api/class-sessions/{soon.Id.Value}/bookings/{booking.Id}/check-in"), content: null, Ct);
        using var cancel = await outsider.PostAsJsonAsync(
            Url($"/api/class-sessions/{soon.Id.Value}/cancel"), new CancelClassSessionRequest("Not my class"), Json.Options, Ct);

        checkIn.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await checkIn.ReadAsync<ProblemDetails>()).Extensions["errorCode"]!.ToString().ShouldBe(AccessErrors.OtherGym.Code);
        cancel.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var session = await factory.LoadSessionAsync(soon.Id);
        session.Status.ShouldBe(ClassSessionStatus.Scheduled);
        session.Bookings.Single().Status.ShouldBe(BookingStatus.Confirmed);
    }

    [Fact]
    public async Task StaffHeaderWithAnEmptyMemberHeader_StillActsAsStaff()
    {
        var gym = await factory.AddGymAsync();
        using var staff = factory.CreateClientAs(staffOf: gym.Id);
        staff.DefaultRequestHeaders.Add("X-Member-Id", "");
        var start = GymBookingApiFactory.Now.AddDays(2);

        using var response = await staff.PostAsJsonAsync(
            Url("/api/class-sessions"), new ScheduleClassSessionRequest("Yoga", "Mia", start, start.AddHours(1), 10), Json.Options, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task WaitlistPosition_SkipsMembersWhoCannotBeNext()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 1);
        var members = await factory.AddMembersAsync(gym.Id, 3);
        using var seated = factory.CreateClientAs(members[0].Id);
        using var suspended = factory.CreateClientAs(members[1].Id);
        using var waiting = factory.CreateClientAs(members[2].Id);
        using var _ = await seated.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);
        using var __ = await suspended.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);
        using var booked = await waiting.PostAsync(Url($"/api/class-sessions/{session.Id.Value}/bookings"), content: null, Ct);
        var booking = await booked.ReadAsync<BookingResponse>();
        booking.WaitlistPosition.ShouldBe(2);

        await factory.SuspendMemberAsync(members[1].Id);

        var read = await waiting.GetFromJsonAsync<BookingResponse>(Url($"/api/class-sessions/{session.Id.Value}/bookings/{booking.Id}"), Json.Options, Ct);
        read!.WaitlistPosition.ShouldBe(1);
    }
}
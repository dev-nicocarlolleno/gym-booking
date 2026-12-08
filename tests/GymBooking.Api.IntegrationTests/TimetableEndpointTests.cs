using System.Net;
using System.Net.Http.Json;
using GymBooking.Application.Gyms.Queries.GetTimetable;
using GymBooking.Domain.ClassSessions;
using Microsoft.AspNetCore.Mvc;

namespace GymBooking.Api.IntegrationTests;

public sealed class TimetableEndpointTests(GymBookingApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Timetable_ListsTheComingWeekInOrder_WithFreeSeats_ForAnonymousVisitors()
    {
        var gym = await factory.AddGymAsync();
        var now = GymBookingApiFactory.Now;
        var later = await factory.AddSessionAsync(gym.Id, capacity: 4, start: now.AddDays(2), title: "Later");
        var sooner = await factory.AddSessionAsync(gym.Id, capacity: 4, start: now.AddDays(1), title: "Sooner");
        await factory.AddSessionAsync(gym.Id, capacity: 4, start: now.AddDays(10), title: "Next fortnight");
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();
        using var memberClient = factory.CreateClientAs(member.Id);
        using var _ = await memberClient.PostAsync(new Uri($"/api/class-sessions/{sooner.Id.Value}/bookings", UriKind.Relative), content: null, Ct);
        using var anonymous = factory.CreateClient();

        var timetable = await anonymous.GetFromJsonAsync<TimetableResponse>(
            new Uri($"/api/public/gyms/{gym.Slug}/timetable", UriKind.Relative), Json.Options, Ct);

        timetable!.GymSlug.ShouldBe(gym.Slug);
        timetable.Sessions.Select(session => session.Id).ShouldBe([sooner.Id.Value, later.Id.Value]);
        timetable.Sessions[0].AvailableSeats.ShouldBe(3);
        timetable.Sessions[1].AvailableSeats.ShouldBe(4);
        timetable.Sessions.ShouldAllBe(session => session.Status == ClassSessionStatus.Scheduled);
    }

    [Fact]
    public async Task Days_WidensTheRange()
    {
        var gym = await factory.AddGymAsync();
        await factory.AddSessionAsync(gym.Id, capacity: 4, start: GymBookingApiFactory.Now.AddDays(10));
        using var client = factory.CreateClient();

        var timetable = await client.GetFromJsonAsync<TimetableResponse>(
            new Uri($"/api/public/gyms/{gym.Slug}/timetable?days=14", UriKind.Relative), Json.Options, Ct);

        timetable!.Sessions.ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public async Task DaysOutOfRange_Returns400(int days)
    {
        var gym = await factory.AddGymAsync();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"/api/public/gyms/{gym.Slug}/timetable?days={days}", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        problem.Errors.Keys.ShouldContain("days");
    }

    [Fact]
    public async Task UnknownGym_Returns404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/public/gyms/no-such-gym/timetable", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.ReadAsync<ProblemDetails>()).Extensions["errorCode"]!.ToString().ShouldBe("Gym.NotFound");
    }

    [Theory]
    [InlineData("days=abc", "days")]
    [InlineData("days=1.5", "days")]
    [InlineData("from=garbage", "from")]
    [InlineData("from=9999-12-31T00:00:00Z", "from")]
    public async Task UnreadableOrOutOfRangeQuery_Returns400ValidationProblem(string queryString, string field)
    {
        var gym = await factory.AddGymAsync();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"/api/public/gyms/{gym.Slug}/timetable?{queryString}", UriKind.Relative), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        problem.Errors.Keys.ShouldContain(field);
        problem.Extensions["errorCode"]!.ToString().ShouldBe("Validation.Failed");
    }

    [Fact]
    public async Task From_ShiftsTheRange()
    {
        var gym = await factory.AddGymAsync();
        var start = GymBookingApiFactory.Now.AddDays(20);
        var session = await factory.AddSessionAsync(gym.Id, capacity: 4, start: start);
        using var client = factory.CreateClient();
        var from = Uri.EscapeDataString(start.AddDays(-1).ToString("O", System.Globalization.CultureInfo.InvariantCulture));

        var timetable = await client.GetFromJsonAsync<TimetableResponse>(
            new Uri($"/api/public/gyms/{gym.Slug}/timetable?from={from}", UriKind.Relative), Json.Options, Ct);

        timetable!.Sessions.Select(entry => entry.Id).ShouldBe([session.Id.Value]);
    }
}
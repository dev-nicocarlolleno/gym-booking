using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace GymBooking.Api.IntegrationTests;

/// <summary>The temporary header sign-in must never work outside Development.</summary>
public sealed class DevelopmentSignInTests(GymBookingApiFactory factory)
{
    [Fact]
    public async Task OutsideDevelopment_TheHeadersAreIgnored()
    {
        var gym = await factory.AddGymAsync();
        var session = await factory.AddSessionAsync(gym.Id, capacity: 5);
        var member = (await factory.AddMembersAsync(gym.Id, 1)).Single();
        await using var production = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = production.CreateClient();
        client.DefaultRequestHeaders.Add("X-Member-Id", member.Id.Value.ToString());
        client.DefaultRequestHeaders.Add("X-Staff-Gym-Id", gym.Id.Value.ToString());

        using var response = await client.PostAsync(
            new Uri($"/api/class-sessions/{session.Id.Value}/bookings", UriKind.Relative), content: null, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
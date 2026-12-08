using System.Text.Json;

namespace GymBooking.Api.IntegrationTests;

/// <summary>The OpenAPI document tells clients which sign-in header each operation needs.</summary>
public sealed class OpenApiDocumentTests(GymBookingApiFactory factory)
{
    [Fact]
    public async Task EachOperation_ListsOnlyTheHeaderItsPolicyNeeds()
    {
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(
            await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken));
        var root = document.RootElement;
        var paths = root.GetProperty("paths");

        root.TryGetProperty("security", out _).ShouldBeFalse();
        SchemesOf(paths.GetProperty("/api/public/gyms/{slug}/timetable").GetProperty("get")).ShouldBeEmpty();
        SchemesOf(paths.GetProperty("/api/class-sessions/{id}").GetProperty("get")).ShouldBeEmpty();
        SchemesOf(paths.GetProperty("/api/class-sessions/{id}/bookings").GetProperty("post")).ShouldBe(["MemberId"]);
        SchemesOf(paths.GetProperty("/api/class-sessions").GetProperty("post")).ShouldBe(["StaffGymId"]);
    }

    private static List<string> SchemesOf(JsonElement operation) =>
        operation.TryGetProperty("security", out var security)
            ? security.EnumerateArray().SelectMany(requirement => requirement.EnumerateObject().Select(scheme => scheme.Name)).ToList()
            : [];
}
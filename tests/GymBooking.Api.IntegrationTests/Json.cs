using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GymBooking.Api.IntegrationTests;

/// <summary>The API's JSON settings: web defaults with enums as names.</summary>
internal static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Options, TestContext.Current.CancellationToken))!;
}
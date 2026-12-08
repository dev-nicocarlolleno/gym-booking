using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.ClassSessions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Api.IntegrationTests;

/// <summary>The temporary in-memory store must not let two requests change data at the same time.</summary>
public sealed class InMemoryStoreTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task SecondRequest_WaitsUntilTheFirstRequestEnds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var first = factory.Services.CreateScope();
        await first.ServiceProvider.GetRequiredService<IClassSessionRepository>().GetByIdAsync(ClassSessionId.New(), cancellationToken);

        using var second = factory.Services.CreateScope();
        var secondLoad = second.ServiceProvider.GetRequiredService<IClassSessionRepository>().GetByIdAsync(ClassSessionId.New(), cancellationToken);
        await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        secondLoad.IsCompleted.ShouldBeFalse();

        first.Dispose();

        await secondLoad.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
        secondLoad.IsCompletedSuccessfully.ShouldBeTrue();
    }
}
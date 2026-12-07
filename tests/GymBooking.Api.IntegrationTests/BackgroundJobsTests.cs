using GymBooking.Infrastructure.Jobs;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GymBooking.Api.IntegrationTests;

/// <summary>Every background job must stay off unless someone turns it on on purpose.</summary>
public sealed class BackgroundJobsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void Defaults_DisableEveryJob()
    {
        new BackgroundJobsOptions().All().ShouldAllBe(job => !job.Options.Enabled);
    }

    [Fact]
    public void ShippedConfiguration_DisablesEveryJob()
    {
        var options = factory.Services.GetRequiredService<IOptions<BackgroundJobsOptions>>().Value;

        options.All().ShouldAllBe(job => !job.Options.Enabled);
    }
}
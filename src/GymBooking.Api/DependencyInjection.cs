using GymBooking.Api.Endpoints;
using GymBooking.Api.Errors;

namespace GymBooking.Api;

internal static class DependencyInjection
{
    /// <summary>Registers the HTTP layer: controllers, minimal API endpoints, problem details and OpenAPI.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddEndpoints(typeof(DependencyInjection).Assembly);

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddOpenApi();
        services.AddHealthChecks();

        return services;
    }
}
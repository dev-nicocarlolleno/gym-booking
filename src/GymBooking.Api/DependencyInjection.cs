using System.Text.Json.Serialization;
using GymBooking.Api.Endpoints;
using GymBooking.Api.Errors;
using GymBooking.Api.Identity;
using GymBooking.Application.Abstractions.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace GymBooking.Api;

internal static class DependencyInjection
{
    /// <summary>Registers the HTTP layer: controllers, minimal API endpoints, identity, problem details and OpenAPI.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // Enums travel as names ("Waitlisted"), not numbers, in both controllers and minimal APIs.
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidRequestBody);
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddEndpoints(typeof(DependencyInjection).Assembly);
        services.AddGymIdentity();

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddOpenApi(options => options.AddDevelopmentHeaderSchemes());
        services.AddHealthChecks();

        return services;
    }

    /// <summary>
    /// A malformed or incomplete body (caught by model binding, before any handler runs) gets the
    /// same validation problem shape and error code as a rule broken in a validator.
    /// </summary>
    private static BadRequestObjectResult InvalidRequestBody(ActionContext context)
    {
        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateValidationProblemDetails(context.HttpContext, context.ModelState, StatusCodes.Status400BadRequest);
        problem.Extensions[ResultExtensions.ErrorCodeKey] = ValidationError.ErrorCode;

        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
    }
}
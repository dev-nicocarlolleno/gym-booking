using GymBooking.Api.Errors;
using GymBooking.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace GymBooking.Api.Controllers;

/// <summary>
/// Base for the business API controllers. Gives every controller the same mapping from a failed
/// <see cref="Result"/> to a problem response as the minimal API endpoints use.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiController : ControllerBase
{
    protected ObjectResult Problem(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var problem = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext,
            statusCode: error.Type.ToStatusCode(),
            detail: error.Description);
        problem.Extensions[ResultExtensions.ErrorCodeKey] = error.Code;

        return new ObjectResult(problem) { StatusCode = problem.Status };
    }
}
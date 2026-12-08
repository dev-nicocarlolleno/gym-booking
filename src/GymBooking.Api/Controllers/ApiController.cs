using GymBooking.Api.Errors;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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

        if (error is ValidationError validation)
        {
            var modelState = new ModelStateDictionary();
            foreach (var (field, messages) in validation.ToFieldErrors())
            {
                foreach (var message in messages)
                {
                    modelState.AddModelError(field, message);
                }
            }

            var validationProblem = ProblemDetailsFactory.CreateValidationProblemDetails(
                HttpContext, modelState, StatusCodes.Status400BadRequest, detail: validation.Description);
            validationProblem.Extensions[ResultExtensions.ErrorCodeKey] = validation.Code;

            return new ObjectResult(validationProblem) { StatusCode = validationProblem.Status };
        }

        var problem = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext,
            statusCode: error.Type.ToStatusCode(),
            detail: error.Description);
        problem.Extensions[ResultExtensions.ErrorCodeKey] = error.Code;

        return new ObjectResult(problem) { StatusCode = problem.Status };
    }
}
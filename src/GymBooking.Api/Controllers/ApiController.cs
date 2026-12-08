using System.Globalization;
using System.Security.Claims;
using GymBooking.Api.Errors;
using GymBooking.Api.Identity;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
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
    /// <summary>The signed-in member. Only valid on actions that require the member policy.</summary>
    protected MemberId CurrentMemberId =>
        new(Guid.Parse(
            User.FindFirstValue(GymClaims.MemberId) ?? throw new InvalidOperationException("This action must require the member policy."),
            CultureInfo.InvariantCulture));

    /// <summary>The gym the signed-in staff user works at. Only valid on actions that require the staff policy.</summary>
    protected GymId CurrentStaffGymId =>
        new(Guid.Parse(
            User.FindFirstValue(GymClaims.StaffGymId) ?? throw new InvalidOperationException("This action must require the staff policy."),
            CultureInfo.InvariantCulture));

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
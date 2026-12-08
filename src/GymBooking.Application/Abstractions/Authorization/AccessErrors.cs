using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Authorization;

/// <summary>
/// Who may do what is a use-case rule, not a domain rule, so these errors live in Application.
/// The API maps them to 403 like any other forbidden result.
/// </summary>
public static class AccessErrors
{
    public static readonly Error OtherGym = Error.Forbidden(
        "Access.OtherGym", "Staff can only manage classes at their own gym.");
}
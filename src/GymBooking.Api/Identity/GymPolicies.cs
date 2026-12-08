namespace GymBooking.Api.Identity;

internal static class GymClaims
{
    /// <summary>The signed-in member's id. From v0.3 it is looked up from the Keycloak user id.</summary>
    public const string MemberId = "member_id";
}

internal static class GymRoles
{
    public const string Member = "member";
    public const string Staff = "staff";
}

internal static class GymPolicies
{
    /// <summary>A signed-in member acting for themselves.</summary>
    public const string Member = "Member";

    /// <summary>Front desk and instructors: scheduling, check-in, cancelling classes.</summary>
    public const string Staff = "Staff";
}
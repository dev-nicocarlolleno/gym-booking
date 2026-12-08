using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Members;

public static class MemberErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Member.NotFound", "The member does not exist.");

    public static readonly Error ExternalUserIdRequired = Error.Validation(
        "Member.ExternalUserIdRequired", "A member must be linked to a user account.");

    public static readonly Error FullNameRequired = Error.Validation(
        "Member.FullNameRequired", $"A member needs a name of at most {Member.MaxFullNameLength} characters.");

    public static readonly Error EmailRequired = Error.Validation(
        "Member.EmailRequired", "A member needs an email address.");

    public static readonly Error EmailInvalid = Error.Validation(
        "Member.EmailInvalid", "The email address is not valid.");

    public static readonly Error InvalidMembershipPeriod = Error.Validation(
        "Member.InvalidMembershipPeriod", "A membership must end after it starts.");

    public static readonly Error RenewalMustExtendMembership = Error.Validation(
        "Member.RenewalMustExtendMembership", "A renewal must end after both the current membership and today.");

    public static readonly Error AlreadySuspended = Error.Conflict(
        "Member.AlreadySuspended", "The member is already suspended.");

    public static readonly Error NotSuspended = Error.Conflict(
        "Member.NotSuspended", "The member is not suspended.");

    public static readonly Error CannotBook = Error.Forbidden(
        "Member.CannotBook", "The member is suspended or has no active membership on the class date.");
}
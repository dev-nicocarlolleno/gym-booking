using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Gyms;

public static class GymErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Gym.NotFound", "The gym does not exist.");

    public static readonly Error NameRequired = Error.Validation(
        "Gym.NameRequired", $"A gym needs a name of at most {Gym.MaxNameLength} characters.");

    public static readonly Error InvalidSlug = Error.Validation(
        "Gym.InvalidSlug", "The slug must be 3 to 50 lowercase letters, digits or single hyphens.");

    public static readonly Error UnknownTimeZone = Error.Validation(
        "Gym.UnknownTimeZone", "The time zone is not a known IANA or Windows time zone id.");

    public static readonly Error InvalidBookingWindow = Error.Validation(
        "BookingPolicy.InvalidBookingWindow", "The booking window must be longer than zero.");

    public static readonly Error InvalidCancellationCutoff = Error.Validation(
        "BookingPolicy.InvalidCancellationCutoff",
        "The cancellation cutoff cannot be negative and must be shorter than the booking window.");

    public static readonly Error InvalidCheckInWindow = Error.Validation(
        "BookingPolicy.InvalidCheckInWindow", "Check-in times cannot be negative.");

    public static readonly Error InvalidMaxWaitlistSize = Error.Validation(
        "BookingPolicy.InvalidMaxWaitlistSize",
        $"The waitlist size must be between 0 and {BookingPolicy.MaxWaitlistLimit}.");
}
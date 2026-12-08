using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.ClassSessions;

public static class ClassSessionErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "ClassSession.NotFound", "The class session does not exist.");

    /// <summary>Checked by the application layer: members may only cancel their own bookings.</summary>
    public static readonly Error NotYourBooking = Error.Forbidden(
        "ClassSession.NotYourBooking", "Members can only cancel their own bookings.");

    public static readonly Error TitleRequired = Error.Validation(
        "ClassSession.TitleRequired", $"A class needs a title of at most {ClassSession.MaxTitleLength} characters.");

    public static readonly Error InstructorRequired = Error.Validation(
        "ClassSession.InstructorRequired", $"A class needs an instructor name of at most {ClassSession.MaxInstructorNameLength} characters.");

    public static readonly Error InvalidTimeSlot = Error.Validation(
        "ClassSession.InvalidTimeSlot", "A class must end after it starts.");

    public static readonly Error InvalidCapacity = Error.Validation(
        "ClassSession.InvalidCapacity", $"Capacity must be between {Capacity.Min} and {Capacity.Max}.");

    public static readonly Error StartMustBeInFuture = Error.Validation(
        "ClassSession.StartMustBeInFuture", "A class can only be scheduled to start in the future.");

    public static readonly Error CancellationReasonRequired = Error.Validation(
        "ClassSession.CancellationReasonRequired", $"Cancelling a class needs a reason of at most {ClassSession.MaxCancellationReasonLength} characters.");

    public static readonly Error MemberFromAnotherGym = Error.Forbidden(
        "ClassSession.MemberFromAnotherGym", "Members can only book classes at their own gym.");

    public static readonly Error NotScheduled = Error.Conflict(
        "ClassSession.NotScheduled", "The class has been completed or cancelled.");

    public static readonly Error AlreadyStarted = Error.Conflict(
        "ClassSession.AlreadyStarted", "The class has already started.");

    public static readonly Error NotEnded = Error.Conflict(
        "ClassSession.NotEnded", "The class has not ended yet.");

    public static readonly Error BookingNotOpenYet = Error.Conflict(
        "ClassSession.BookingNotOpenYet", "Booking for this class has not opened yet.");

    public static readonly Error AlreadyBooked = Error.Conflict(
        "ClassSession.AlreadyBooked", "The member already has a booking or waitlist place for this class.");

    public static readonly Error Full = Error.Conflict(
        "ClassSession.Full", "The class and its waitlist are full.");

    public static readonly Error BookingNotFound = Error.NotFound(
        "ClassSession.BookingNotFound", "The booking does not exist in this class.");

    public static readonly Error InvalidBookingTransition = Error.Conflict(
        "ClassSession.InvalidBookingTransition", "The booking is not in a state that allows this change.");

    public static readonly Error CheckInWindowClosed = Error.Conflict(
        "ClassSession.CheckInWindowClosed", "Check-in is not open for this class right now.");
}
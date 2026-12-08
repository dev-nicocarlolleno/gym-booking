using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Members;

namespace GymBooking.Application.ClassSessions.Commands.CancelBooking;

/// <summary>A member cancels their own seat or waitlist place. Another member's booking is reported as not found.</summary>
public sealed record CancelBookingCommand(ClassSessionId ClassSessionId, BookingId BookingId, MemberId MemberId) : ICommand;
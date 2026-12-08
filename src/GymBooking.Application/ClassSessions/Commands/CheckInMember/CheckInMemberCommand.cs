using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Commands.CheckInMember;

/// <summary>Staff check a member in at the door.</summary>
public sealed record CheckInMemberCommand(ClassSessionId ClassSessionId, BookingId BookingId) : ICommand;
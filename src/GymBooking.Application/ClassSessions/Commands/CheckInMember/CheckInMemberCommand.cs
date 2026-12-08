using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.ClassSessions.Commands.CheckInMember;

/// <summary>
/// Staff check a member in at the door. <paramref name="StaffGymId"/> is the gym the signed-in
/// staff member works at; only its classes can be checked into.
/// </summary>
public sealed record CheckInMemberCommand(ClassSessionId ClassSessionId, BookingId BookingId, GymId StaffGymId) : ICommand;
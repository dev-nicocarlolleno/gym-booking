using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.ClassSessions.Commands.CancelClassSession;

/// <summary>
/// Staff cancel a whole class before it starts. Every booked and waitlisted member is affected.
/// <paramref name="StaffGymId"/> is the gym the signed-in staff member works at; only its classes can be cancelled.
/// </summary>
public sealed record CancelClassSessionCommand(ClassSessionId ClassSessionId, string Reason, GymId StaffGymId) : ICommand;
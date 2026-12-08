using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Commands.CancelClassSession;

/// <summary>Staff cancel a whole class before it starts. Every booked and waitlisted member is affected.</summary>
public sealed record CancelClassSessionCommand(ClassSessionId ClassSessionId, string Reason) : ICommand;
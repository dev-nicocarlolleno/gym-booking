using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;

namespace GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;

/// <summary>Staff put a new class on the timetable.</summary>
public sealed record ScheduleClassSessionCommand(
    GymId GymId,
    string Title,
    string InstructorName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int Capacity) : ICommand<ClassSessionId>;
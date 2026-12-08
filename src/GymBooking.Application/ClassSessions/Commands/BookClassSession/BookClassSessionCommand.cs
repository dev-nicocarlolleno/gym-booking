using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Members;

namespace GymBooking.Application.ClassSessions.Commands.BookClassSession;

/// <summary>A member books a seat, or joins the waitlist when the class is full.</summary>
public sealed record BookClassSessionCommand(ClassSessionId ClassSessionId, MemberId MemberId) : ICommand<BookingId>;
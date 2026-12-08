using FluentValidation;

namespace GymBooking.Application.ClassSessions.Commands.CancelBooking;

internal sealed class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(command => command.ClassSessionId.Value).NotEmpty().OverridePropertyName(nameof(CancelBookingCommand.ClassSessionId));
        RuleFor(command => command.BookingId.Value).NotEmpty().OverridePropertyName(nameof(CancelBookingCommand.BookingId));
        RuleFor(command => command.MemberId.Value).NotEmpty().OverridePropertyName(nameof(CancelBookingCommand.MemberId));
    }
}
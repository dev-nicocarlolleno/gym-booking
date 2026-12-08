using FluentValidation;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Commands.CancelClassSession;

internal sealed class CancelClassSessionCommandValidator : AbstractValidator<CancelClassSessionCommand>
{
    public CancelClassSessionCommandValidator()
    {
        RuleFor(command => command.ClassSessionId.Value).NotEmpty().OverridePropertyName(nameof(CancelClassSessionCommand.ClassSessionId));
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(ClassSession.MaxCancellationReasonLength);
    }
}
using FluentValidation;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Commands.CancelClassSession;

internal sealed class CancelClassSessionCommandValidator : AbstractValidator<CancelClassSessionCommand>
{
    public CancelClassSessionCommandValidator()
    {
        RuleFor(command => command.ClassSessionId.Value).NotEmpty().OverridePropertyName(nameof(CancelClassSessionCommand.ClassSessionId));
        RuleFor(command => command.StaffGymId.Value).NotEmpty().OverridePropertyName(nameof(CancelClassSessionCommand.StaffGymId));
        RuleFor(command => command.Reason).RequiredText(ClassSession.MaxCancellationReasonLength);
    }
}
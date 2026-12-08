using FluentValidation;

namespace GymBooking.Application.ClassSessions.Commands.CheckInMember;

internal sealed class CheckInMemberCommandValidator : AbstractValidator<CheckInMemberCommand>
{
    public CheckInMemberCommandValidator()
    {
        RuleFor(command => command.ClassSessionId.Value).NotEmpty().OverridePropertyName(nameof(CheckInMemberCommand.ClassSessionId));
        RuleFor(command => command.StaffGymId.Value).NotEmpty().OverridePropertyName(nameof(CheckInMemberCommand.StaffGymId));
        RuleFor(command => command.BookingId.Value).NotEmpty().OverridePropertyName(nameof(CheckInMemberCommand.BookingId));
    }
}
using FluentValidation;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;

internal sealed class ScheduleClassSessionCommandValidator : AbstractValidator<ScheduleClassSessionCommand>
{
    public ScheduleClassSessionCommandValidator()
    {
        RuleFor(command => command.GymId.Value).NotEmpty().OverridePropertyName(nameof(ScheduleClassSessionCommand.GymId));
        RuleFor(command => command.Title).RequiredText(ClassSession.MaxTitleLength);
        RuleFor(command => command.InstructorName).RequiredText(ClassSession.MaxInstructorNameLength);
        RuleFor(command => command.EndsAtUtc).GreaterThan(command => command.StartsAtUtc)
            .WithMessage("The class must end after it starts.");
        RuleFor(command => command.Capacity).InclusiveBetween(Capacity.Min, Capacity.Max);
    }
}
using FluentValidation;

namespace GymBooking.Application.ClassSessions.Commands.BookClassSession;

internal sealed class BookClassSessionCommandValidator : AbstractValidator<BookClassSessionCommand>
{
    public BookClassSessionCommandValidator()
    {
        RuleFor(command => command.ClassSessionId.Value).NotEmpty().OverridePropertyName(nameof(BookClassSessionCommand.ClassSessionId));
        RuleFor(command => command.MemberId.Value).NotEmpty().OverridePropertyName(nameof(BookClassSessionCommand.MemberId));
    }
}
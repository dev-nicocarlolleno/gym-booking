using GymBooking.Api.Controllers.Requests;
using GymBooking.Api.Identity;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.ClassSessions.Commands.BookClassSession;
using GymBooking.Application.ClassSessions.Commands.CancelBooking;
using GymBooking.Application.ClassSessions.Commands.CancelClassSession;
using GymBooking.Application.ClassSessions.Commands.CheckInMember;
using GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;
using GymBooking.Application.ClassSessions.Queries.GetClassSession;
using GymBooking.Application.ClassSessions.Queries.GetMyBooking;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymBooking.Api.Controllers;

/// <summary>
/// The business API for class sessions. Each action maps HTTP to one command or query and back;
/// every rule lives in the handlers and the domain. Handlers are injected per action.
/// </summary>
[Route("api/class-sessions")]
public sealed class ClassSessionsController : ApiController
{
    /// <summary>Gets a class session with its seat counts.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ClassSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetClassSession(
        Guid id,
        [FromServices] IQueryHandler<GetClassSessionQuery, ClassSessionResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetClassSessionQuery(new ClassSessionId(id)), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    /// <summary>Staff: puts a new class on their own gym's timetable.</summary>
    [HttpPost]
    [Authorize(Policy = GymPolicies.Staff)]
    [ProducesResponseType<ClassSessionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Schedule(
        ScheduleClassSessionRequest request,
        [FromServices] ICommandHandler<ScheduleClassSessionCommand, ClassSessionId> schedule,
        [FromServices] IQueryHandler<GetClassSessionQuery, ClassSessionResponse> getClassSession,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var command = new ScheduleClassSessionCommand(
            CurrentStaffGymId, request.Title, request.InstructorName, request.StartsAtUtc, request.EndsAtUtc, request.Capacity);
        var scheduled = await schedule.HandleAsync(command, cancellationToken);
        if (scheduled.IsFailure)
        {
            return Problem(scheduled.Error);
        }

        // The class is committed. If reading it back fails (it was changed in between), still say
        // so with 201 and the Location header, just without a body.
        var created = await getClassSession.HandleAsync(new GetClassSessionQuery(scheduled.Value), cancellationToken);
        return CreatedAtAction(nameof(GetClassSession), new { id = scheduled.Value.Value }, created.IsSuccess ? created.Value : null);
    }

    /// <summary>Staff: cancels a class at their own gym. Every booked and waitlisted member is affected.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = GymPolicies.Staff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelClassSession(
        Guid id,
        CancelClassSessionRequest request,
        [FromServices] ICommandHandler<CancelClassSessionCommand> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await handler.HandleAsync(new CancelClassSessionCommand(new ClassSessionId(id), request.Reason, CurrentStaffGymId), cancellationToken);
        return result.IsSuccess ? NoContent() : Problem(result.Error);
    }

    /// <summary>Member: books a seat, or a waitlist place when the class is full.</summary>
    /// <remarks>The response says which one: <c>Confirmed</c>, or <c>Waitlisted</c> with the position.</remarks>
    [HttpPost("{id:guid}/bookings")]
    [Authorize(Policy = GymPolicies.Member)]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Book(
        Guid id,
        [FromServices] ICommandHandler<BookClassSessionCommand, BookingId> book,
        [FromServices] IQueryHandler<GetMyBookingQuery, BookingResponse> getBooking,
        CancellationToken cancellationToken)
    {
        var sessionId = new ClassSessionId(id);
        var booked = await book.HandleAsync(new BookClassSessionCommand(sessionId, CurrentMemberId), cancellationToken);
        if (booked.IsFailure)
        {
            return Problem(booked.Error);
        }

        var booking = await getBooking.HandleAsync(new GetMyBookingQuery(sessionId, booked.Value, CurrentMemberId), cancellationToken);
        return CreatedAtAction(nameof(GetMyBooking), new { id, bookingId = booked.Value.Value }, booking.IsSuccess ? booking.Value : null);
    }

    /// <summary>Member: gets one of their own bookings, with the waitlist position.</summary>
    [HttpGet("{id:guid}/bookings/{bookingId:guid}")]
    [Authorize(Policy = GymPolicies.Member)]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyBooking(
        Guid id,
        Guid bookingId,
        [FromServices] IQueryHandler<GetMyBookingQuery, BookingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetMyBookingQuery(new ClassSessionId(id), new BookingId(bookingId), CurrentMemberId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    /// <summary>Member: cancels their own booking. After the cutoff it counts as a late cancellation.</summary>
    [HttpDelete("{id:guid}/bookings/{bookingId:guid}")]
    [Authorize(Policy = GymPolicies.Member)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelBooking(
        Guid id,
        Guid bookingId,
        [FromServices] ICommandHandler<CancelBookingCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CancelBookingCommand(new ClassSessionId(id), new BookingId(bookingId), CurrentMemberId), cancellationToken);
        return result.IsSuccess ? NoContent() : Problem(result.Error);
    }

    /// <summary>Staff: checks a member in at their own gym's front desk, inside the check-in window.</summary>
    [HttpPost("{id:guid}/bookings/{bookingId:guid}/check-in")]
    [Authorize(Policy = GymPolicies.Staff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CheckIn(
        Guid id,
        Guid bookingId,
        [FromServices] ICommandHandler<CheckInMemberCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CheckInMemberCommand(new ClassSessionId(id), new BookingId(bookingId), CurrentStaffGymId), cancellationToken);
        return result.IsSuccess ? NoContent() : Problem(result.Error);
    }
}
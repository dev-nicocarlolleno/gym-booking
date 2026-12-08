using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using GymBooking.Domain.Members;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>Stores the strongly typed ids as plain <see cref="Guid"/> columns.</summary>
internal sealed class GymIdConverter() : ValueConverter<GymId, Guid>(id => id.Value, value => new GymId(value));

internal sealed class MemberIdConverter() : ValueConverter<MemberId, Guid>(id => id.Value, value => new MemberId(value));

internal sealed class ClassSessionIdConverter() : ValueConverter<ClassSessionId, Guid>(id => id.Value, value => new ClassSessionId(value));

internal sealed class BookingIdConverter() : ValueConverter<BookingId, Guid>(id => id.Value, value => new BookingId(value));
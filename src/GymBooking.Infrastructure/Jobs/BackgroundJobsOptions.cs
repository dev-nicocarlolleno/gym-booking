namespace GymBooking.Infrastructure.Jobs;

/// <summary>
/// Switches for every background job. All jobs are off unless configuration turns them on:
/// on the Azure SQL free offer, a job polling every few minutes would keep the database awake
/// and use up the monthly free allowance. The job code is kept to show how it is built.
/// </summary>
public sealed class BackgroundJobsOptions
{
    public const string SectionName = "BackgroundJobs";

    /// <summary>Dispatches outbox messages to domain event handlers (v0.4).</summary>
    public JobOptions OutboxProcessor { get; init; } = new();

    /// <summary>Marks confirmed bookings as no-shows after a session ends (v0.4).</summary>
    public JobOptions NoShowMarker { get; init; } = new();

    /// <summary>Sends reminders before upcoming sessions (v0.4).</summary>
    public JobOptions ReminderScheduler { get; init; } = new();

    public IEnumerable<(string Name, JobOptions Options)> All()
    {
        yield return (nameof(OutboxProcessor), OutboxProcessor);
        yield return (nameof(NoShowMarker), NoShowMarker);
        yield return (nameof(ReminderScheduler), ReminderScheduler);
    }
}

/// <summary>Settings for one background job.</summary>
public sealed class JobOptions
{
    /// <summary>Off by default. A disabled job returns as soon as the host starts it.</summary>
    public bool Enabled { get; init; }

    /// <summary>Time between runs when the job is enabled.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(5);
}
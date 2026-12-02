using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Manages future automatic cleanup scheduling backed by Windows Task Scheduler.
/// Concrete Task Scheduler integration is scheduled for Phase 6.
/// </summary>
public interface IScheduleService
{
    Task<ScheduleConfiguration> GetScheduleAsync(CancellationToken cancellationToken = default);

    Task SaveScheduleAsync(
        ScheduleConfiguration configuration,
        CancellationToken cancellationToken = default);

    Task<bool> IsSchedulingSupportedAsync(CancellationToken cancellationToken = default);
}

namespace ClearDrive.Infrastructure.Scheduling;

/// <summary>
/// Read-only capability status for Windows Task Scheduler integration.
/// Scheduling registration is intentionally disabled during Phase 1 and planned for Phase 6.
/// </summary>
public sealed class SchedulingCapabilities
{
    public bool IsTaskSchedulerIntegrationAvailable => false;

    public string AvailabilityNotice => "Automatic cleanup will be available in a future update.";

    public string PlannedPhase => "Phase 6 — Windows Task Scheduler Integration";
}

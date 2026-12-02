using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Aggregated execution report returned by <see cref="Interfaces.ICleanupExecutor"/>.
/// </summary>
public sealed class CleanupExecutionResult
{
    public CleanupExecutionResult(
        CleanupOperationStatus status,
        IReadOnlyList<CleanupItemOutcome> itemOutcomes,
        TimeSpan duration,
        DateTimeOffset executedAtUtc,
        string summaryMessage)
    {
        Status = status;
        ItemOutcomes = itemOutcomes ?? throw new ArgumentNullException(nameof(itemOutcomes));
        Duration = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        ExecutedAtUtc = executedAtUtc.ToUniversalTime();
        SummaryMessage = string.IsNullOrWhiteSpace(summaryMessage)
            ? "No summary provided."
            : summaryMessage.Trim();
    }

    public CleanupOperationStatus Status { get; }

    public IReadOnlyList<CleanupItemOutcome> ItemOutcomes { get; }

    public TimeSpan Duration { get; }

    public DateTimeOffset ExecutedAtUtc { get; }

    public string SummaryMessage { get; }

    public long TotalBytesRecovered => ItemOutcomes.Sum(o => o.BytesRecovered);

    public int SucceededCount => ItemOutcomes.Count(o => o.Status == CleanupOperationStatus.Success);

    public int SkippedCount => ItemOutcomes.Count(o => o.Status == CleanupOperationStatus.Skipped);

    public int FailedCount => ItemOutcomes.Count(o => o.Status == CleanupOperationStatus.Failed);
}

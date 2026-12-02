using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Controlled, handle-based file deletion provider operating strictly on a revalidated
/// <see cref="CleanupPlanItem"/> inside an approved root. Never falls back to unsafe path deletion.
/// </summary>
public interface IFileDeletionProvider
{
    CleanupFileResult DeleteValidatedFile(
        CleanupPlanItem item,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc);
}

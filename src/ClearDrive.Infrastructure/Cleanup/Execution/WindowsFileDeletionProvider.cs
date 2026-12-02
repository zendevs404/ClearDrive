using System.Diagnostics;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.WindowsApi;
using Microsoft.Win32.SafeHandles;

namespace ClearDrive.Infrastructure.Cleanup.Execution;

/// <summary>
/// Controlled Windows handle-based deletion provider using <c>CreateFileW</c>
/// (<c>DELETE | FILE_READ_ATTRIBUTES</c> + <c>FILE_FLAG_OPEN_REPARSE_POINT</c>),
/// on-handle <c>FILE_ID_INFO</c> / <c>FILE_ATTRIBUTE_TAG_INFO</c> / <c>FILE_BASIC_INFO</c> /
/// <c>FILE_STANDARD_INFO</c> re-verification, and <c>SetFileInformationByHandle(FileDispositionInfo)</c>.
/// Never falls back to ordinary path-based <c>File.Delete</c>.
/// </summary>
public sealed class WindowsFileDeletionProvider : IFileDeletionProvider
{
    private readonly FileHandleManager _handleManager;
    private readonly IPathSafetyValidator _pathValidator;

    public WindowsFileDeletionProvider(
        FileHandleManager handleManager,
        IPathSafetyValidator pathValidator)
    {
        _handleManager = handleManager ?? throw new ArgumentNullException(nameof(handleManager));
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
    }

    public CleanupFileResult DeleteValidatedFile(
        CleanupPlanItem item,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(policy);

        DateTimeOffset nowUtc = referenceUtc.ToUniversalTime();

        if (!OperatingSystem.IsWindows())
        {
            return BuildResult(
                item,
                CleanupItemStatus.InvalidIdentity,
                "Windows handle-based deletion requires Windows.",
                null,
                "Unsupported OS platform.",
                nowUtc);
        }

        if (!policy.IsCategoryExecutionEnabled(item.Category))
        {
            return BuildResult(
                item,
                CleanupItemStatus.UnsupportedCategory,
                $"{item.Category} is disabled for deletion in Phase 4.",
                null,
                null,
                nowUtc);
        }

        // Confirm path containment inside the approved root immediately prior to handle acquisition.
        var rootCheck = _pathValidator.ValidateTargetRoot(item.ApprovedRootPath);
        if (!rootCheck.IsValid)
        {
            return BuildResult(item, CleanupItemStatus.InvalidPath, rootCheck.Reason ?? "Approved root invalid.", null, null, nowUtc);
        }

        var childCheck = _pathValidator.ValidateChildEntry(rootCheck.CanonicalPath, item.FilePath, isDirectory: false);
        if (!childCheck.IsSafe)
        {
            CleanupItemStatus status = childCheck.SkipReason switch
            {
                CleanupSkipReason.ProtectedLocation => CleanupItemStatus.ProtectedLocation,
                CleanupSkipReason.ReparsePointOrSymlink => CleanupItemStatus.ReparsePointDetected,
                _ => CleanupItemStatus.InvalidPath
            };
            return BuildResult(item, status, childCheck.Reason ?? "Path failed safety validation.", null, null, nowUtc);
        }

        // Open handle with DELETE | FILE_READ_ATTRIBUTES and FILE_FLAG_OPEN_REPARSE_POINT.
        using SafeFileHandle handle = _handleManager.OpenForDeletion(childCheck.CanonicalPath, out int openError);
        if (handle.IsInvalid)
        {
            (CleanupItemStatus status, string msg) = FileHandleManager.MapWin32Error(openError);
            return BuildResult(item, status, msg, openError, msg, nowUtc);
        }

        // Perform final atomic on-handle verification before setting delete disposition.
        FileIdentityProbeResult probe = FileHandleManager.QueryHandleMetadata(handle);

        if (probe.ProbeStatus != CleanupItemStatus.Eligible)
        {
            return BuildResult(
                item,
                probe.ProbeStatus,
                probe.ErrorMessage ?? "On-handle metadata validation failed.",
                probe.NativeErrorCode,
                probe.ErrorMessage,
                nowUtc);
        }

        if (!policy.AllowDirectoryDeletion && (probe.IsDirectory || (probe.Attributes & FileAttributes.Directory) != 0))
        {
            return BuildResult(item, CleanupItemStatus.DirectoryNotAllowed, "Directory deletion is prohibited.", null, null, nowUtc);
        }

        if (!policy.AllowReparsePointDeletion && ((probe.Attributes & FileAttributes.ReparsePoint) != 0 || probe.ReparseTag != 0))
        {
            return BuildResult(item, CleanupItemStatus.ReparsePointDetected, "Reparse point detected on open handle.", null, null, nowUtc);
        }

        if (!policy.AllowReadOnlyFileDeletion && (probe.Attributes & FileAttributes.ReadOnly) != 0)
        {
            return BuildResult(item, CleanupItemStatus.ReadOnlyOrSystemFile, "Read-only file skipped by safety policy.", null, null, nowUtc);
        }

        if (!policy.AllowSystemFileDeletion && (probe.Attributes & FileAttributes.System) != 0)
        {
            return BuildResult(item, CleanupItemStatus.ReadOnlyOrSystemFile, "System file skipped by safety policy.", null, null, nowUtc);
        }

        if (policy.RequireFileIdentityValidation)
        {
            if (item.OriginalFileIdentity is null || !item.OriginalFileIdentity.IsValid || probe.Identity is null || !probe.Identity.IsValid)
            {
                return BuildResult(item, CleanupItemStatus.InvalidIdentity, "File identity could not be verified on deletion handle.", null, null, nowUtc);
            }

            if (!item.OriginalFileIdentity.Matches(probe.Identity))
            {
                return BuildResult(item, CleanupItemStatus.ChangedSinceScan, "File identity changed before deletion (file replaced).", null, null, nowUtc);
            }
        }

        if (probe.SizeBytes != item.OriginalSizeBytes ||
            Math.Abs((probe.LastWriteTimeUtc.ToUniversalTime() - item.OriginalLastWriteTimeUtc.ToUniversalTime()).TotalMilliseconds) > 10d)
        {
            return BuildResult(item, CleanupItemStatus.ChangedSinceScan, "File metadata changed immediately before deletion.", null, null, nowUtc);
        }

        DateTimeOffset cutoffUtc = nowUtc - TimeSpan.FromDays(policy.EffectiveMinimumFileAgeDays);
        if (probe.LastWriteTimeUtc.ToUniversalTime() > cutoffUtc || probe.LastWriteTimeUtc.ToUniversalTime() > nowUtc)
        {
            return BuildResult(item, CleanupItemStatus.TooRecent, "File no longer meets the mandatory 7-day age threshold.", null, null, nowUtc);
        }

        // Mark this exact validated kernel file object for deletion on handle close.
        if (!handle.TrySetDeleteDisposition(out int dispositionError))
        {
            (CleanupItemStatus status, string msg) = FileHandleManager.MapWin32Error(dispositionError);
            Debug.WriteLine($"[ClearDrive] SetFileInformationByHandle failed for candidate '{item.CandidateId}': Win32={dispositionError}");
            return BuildResult(item, status, msg, dispositionError, msg, nowUtc);
        }

        // Explicitly close the handle so Windows processes the deletion disposition immediately.
        handle.Dispose();

        // Distinguish confirmed removal from pending removal (e.g., another process holds a shared handle).
        bool stillExists = false;
        try
        {
            stillExists = File.Exists(childCheck.CanonicalPath);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Post-deletion existence check failed for '{item.CandidateId}': {ex.Message}");
        }

        return stillExists
            ? BuildResult(
                item,
                CleanupItemStatus.PendingRemoval,
                "Marked for deletion; file will be removed when other open handles close.",
                null,
                null,
                DateTimeOffset.UtcNow)
            : BuildResult(
                item,
                CleanupItemStatus.Deleted,
                "Permanently removed via validated Windows file handle.",
                null,
                null,
                DateTimeOffset.UtcNow);
    }

    private static CleanupFileResult BuildResult(
        CleanupPlanItem item,
        CleanupItemStatus status,
        string reason,
        int? errorCode,
        string? errorMessage,
        DateTimeOffset completedAtUtc) =>
        new(
            CandidateId: item.CandidateId,
            FileName: item.FileName,
            FilePath: item.FilePath,
            DriveId: item.DriveId,
            Category: item.Category,
            OriginalSizeBytes: item.OriginalSizeBytes,
            Status: status,
            Reason: reason,
            ErrorCode: errorCode,
            ErrorMessage: errorMessage,
            CompletedAtUtc: completedAtUtc.ToUniversalTime());
}

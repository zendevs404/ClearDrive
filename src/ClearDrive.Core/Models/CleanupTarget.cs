using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Represents an explicitly allowlisted, validated directory target registered for scanning.
/// </summary>
public sealed class CleanupTarget
{
    public CleanupTarget(
        string targetId,
        string displayName,
        CleanupCategory category,
        string rootPath,
        string driveId,
        bool isEnabled,
        bool isAvailable,
        int minimumFileAgeDays,
        int maximumDirectoryDepth,
        IReadOnlyList<string>? filePatterns,
        string description,
        CleanupTargetStatus targetStatus,
        string? statusReason = null)
    {
        if (string.IsNullOrWhiteSpace(targetId))
        {
            throw new ArgumentException("TargetId cannot be empty.", nameof(targetId));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("DisplayName cannot be empty.", nameof(displayName));
        }

        if (minimumFileAgeDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumFileAgeDays), minimumFileAgeDays, "MinimumFileAgeDays cannot be negative.");
        }

        if (maximumDirectoryDepth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumDirectoryDepth), maximumDirectoryDepth, "MaximumDirectoryDepth cannot be negative.");
        }

        TargetId = targetId.Trim();
        DisplayName = displayName.Trim();
        Category = category;
        RootPath = rootPath?.Trim() ?? string.Empty;
        DriveId = string.IsNullOrWhiteSpace(driveId) ? string.Empty : DriveSnapshot.NormalizeRootPath(driveId);
        IsEnabled = isEnabled;
        IsAvailable = isAvailable;
        MinimumFileAgeDays = minimumFileAgeDays;
        MaximumDirectoryDepth = maximumDirectoryDepth;
        FilePatterns = filePatterns is { Count: > 0 } ? filePatterns : ["*"];
        Description = description?.Trim() ?? string.Empty;
        TargetStatus = targetStatus;
        StatusReason = statusReason?.Trim();
    }

    public string TargetId { get; }

    public string DisplayName { get; }

    public CleanupCategory Category { get; }

    public string RootPath { get; }

    public string DriveId { get; }

    public bool IsEnabled { get; }

    public bool IsAvailable { get; }

    public int MinimumFileAgeDays { get; }

    public int MaximumDirectoryDepth { get; }

    public IReadOnlyList<string> FilePatterns { get; }

    public string Description { get; }

    public CleanupTargetStatus TargetStatus { get; }

    public string? StatusReason { get; }
}

using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Result of querying a file's current OS identity and handle-backed attributes
/// without following the final reparse-point component.
/// </summary>
public sealed record FileIdentityProbeResult(
    CleanupItemStatus ProbeStatus,
    FileIdentity? Identity,
    long SizeBytes,
    DateTimeOffset LastWriteTimeUtc,
    FileAttributes Attributes,
    uint ReparseTag,
    bool IsDirectory,
    int? NativeErrorCode = null,
    string? ErrorMessage = null)
{
    public bool IsSuccess => ProbeStatus == CleanupItemStatus.Eligible && Identity is { IsValid: true };
}

/// <summary>
/// Queries volume-scoped file identity and handle-backed attributes using Windows handle APIs
/// (<c>CreateFileW</c> with <c>FILE_FLAG_OPEN_REPARSE_POINT</c> + <c>GetFileInformationByHandleEx</c>).
/// </summary>
public interface IFileIdentityProvider
{
    FileIdentityProbeResult TryGetIdentity(string filePath);
}

using System.Diagnostics;
using System.Security;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Scanning;

/// <summary>
/// Immutable read-only metadata captured for a single inspected file without opening or reading file contents.
/// </summary>
public sealed record FileMetadataSnapshot(
    string FileName,
    string FullPath,
    string DirectoryPath,
    string Extension,
    long SizeBytes,
    DateTimeOffset LastWriteTimeUtc,
    FileAttributes Attributes,
    FileIdentity? FileIdentity = null);

public enum FileMetadataReadOutcome
{
    Success = 0,
    NotFound = 1,
    AccessDenied = 2,
    ReparsePoint = 3,
    PathTooLong = 4,
    IoError = 5
}

/// <summary>
/// Strictly read-only metadata reader backed by <see cref="FileInfo"/> and optional
/// handle-backed <see cref="IFileIdentityProvider"/> for Phase 4 TOCTOU validation.
/// Never opens file streams, reads bytes, calculates hashes, or alters timestamps/attributes.
/// </summary>
public sealed class FileMetadataReader
{
    private readonly IFileIdentityProvider? _fileIdentityProvider;

    public FileMetadataReader(IFileIdentityProvider? fileIdentityProvider = null)
    {
        _fileIdentityProvider = fileIdentityProvider;
    }

    public (FileMetadataReadOutcome Outcome, FileMetadataSnapshot? Metadata, string? ErrorMessage)
        TryReadMetadata(string filePath)
    {
        try
        {
            var info = new FileInfo(filePath);
            if (!info.Exists)
            {
                return (FileMetadataReadOutcome.NotFound, null, "File no longer exists.");
            }

            FileAttributes attributes = info.Attributes;
            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                return (FileMetadataReadOutcome.ReparsePoint, null, "File is a symbolic link or reparse point.");
            }

            if ((attributes & FileAttributes.Directory) != 0)
            {
                return (FileMetadataReadOutcome.IoError, null, "Entry is a directory rather than a regular file.");
            }

            long length = info.Length;
            if (length < 0)
            {
                return (FileMetadataReadOutcome.IoError, null, "File reported a negative size.");
            }

            DateTime lastWriteUtcRaw = info.LastWriteTimeUtc;
            var lastWriteUtc = new DateTimeOffset(DateTime.SpecifyKind(lastWriteUtcRaw, DateTimeKind.Utc));

            FileIdentity? fileIdentity = null;
            if (_fileIdentityProvider is not null)
            {
                FileIdentityProbeResult probe = _fileIdentityProvider.TryGetIdentity(info.FullName);
                if (probe.ProbeStatus == Core.Enums.CleanupItemStatus.ReparsePointDetected)
                {
                    return (FileMetadataReadOutcome.ReparsePoint, null, "File is a symbolic link or reparse point.");
                }

                if (probe.IsSuccess)
                {
                    fileIdentity = probe.Identity;
                }
            }

            var snapshot = new FileMetadataSnapshot(
                FileName: info.Name,
                FullPath: info.FullName,
                DirectoryPath: info.DirectoryName ?? string.Empty,
                Extension: info.Extension,
                SizeBytes: length,
                LastWriteTimeUtc: lastWriteUtc,
                Attributes: attributes,
                FileIdentity: fileIdentity);

            return (FileMetadataReadOutcome.Success, snapshot, null);
        }
        catch (FileNotFoundException)
        {
            return (FileMetadataReadOutcome.NotFound, null, "File disappeared during scanning.");
        }
        catch (DirectoryNotFoundException)
        {
            return (FileMetadataReadOutcome.NotFound, null, "Parent directory disappeared during scanning.");
        }
        catch (PathTooLongException)
        {
            return (FileMetadataReadOutcome.PathTooLong, null, "File path exceeds supported length.");
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException)
        {
            Debug.WriteLine($"[ClearDrive] Access denied reading metadata for '{filePath}': {ex.Message}");
            return (FileMetadataReadOutcome.AccessDenied, null, "Access denied while reading file metadata.");
        }
        catch (IOException ex)
        {
            Debug.WriteLine($"[ClearDrive] I/O error reading metadata for '{filePath}': {ex.Message}");
            return (FileMetadataReadOutcome.IoError, null, "Unable to read file metadata due to an I/O error.");
        }
    }
}

using System.Runtime.InteropServices;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.WindowsApi;
using Microsoft.Win32.SafeHandles;

namespace ClearDrive.Infrastructure.Cleanup.Execution;

/// <summary>
/// Manages safe Win32 <see cref="SafeFileHandle"/> opening and handle-backed identity queries
/// using <c>FILE_FLAG_OPEN_REPARSE_POINT</c> so final reparse points are never traversed.
/// </summary>
public sealed class FileHandleManager : IFileIdentityProvider
{
    public FileIdentityProbeResult TryGetIdentity(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new FileIdentityProbeResult(
                CleanupItemStatus.InvalidPath,
                null,
                0L,
                DateTimeOffset.MinValue,
                FileAttributes.Normal,
                0U,
                false,
                ErrorMessage: "File path is empty.");
        }

        if (!OperatingSystem.IsWindows())
        {
            return new FileIdentityProbeResult(
                CleanupItemStatus.InvalidIdentity,
                null,
                0L,
                DateTimeOffset.MinValue,
                FileAttributes.Normal,
                0U,
                false,
                ErrorMessage: "Windows handle-based file identity validation is only available on Windows.");
        }

        using SafeFileHandle handle = OpenHandle(
            filePath,
            desiredAccess: NativeFileMethods.FILE_READ_ATTRIBUTES,
            out int openError);

        if (handle.IsInvalid)
        {
            return MapOpenFailure(openError);
        }

        return QueryHandleMetadata(handle);
    }

    /// <summary>
    /// Opens a Windows handle requesting only <c>DELETE | FILE_READ_ATTRIBUTES</c> with
    /// <c>FILE_FLAG_OPEN_REPARSE_POINT</c> so identity verification and disposition deletion
    /// operate atomically on the exact same kernel file object.
    /// </summary>
    internal SafeFileHandle OpenForDeletion(string filePath, out int errorCode)
    {
        return OpenHandle(
            filePath,
            desiredAccess: NativeFileMethods.DELETE | NativeFileMethods.FILE_READ_ATTRIBUTES,
            out errorCode);
    }

    internal static FileIdentityProbeResult QueryHandleMetadata(SafeFileHandle handle)
    {
        if (!handle.TryGetAttributeTagInfo(out FILE_ATTRIBUTE_TAG_INFO attrTag, out int attrError))
        {
            return MapQueryFailure("Failed reading file attribute tag info.", attrError);
        }

        FileAttributes attributes = (FileAttributes)attrTag.FileAttributes;
        bool isReparse = (attributes & FileAttributes.ReparsePoint) != 0 || attrTag.ReparseTag != 0;
        if (isReparse)
        {
            return new FileIdentityProbeResult(
                CleanupItemStatus.ReparsePointDetected,
                null,
                0L,
                DateTimeOffset.MinValue,
                attributes,
                attrTag.ReparseTag,
                IsDirectory: (attributes & FileAttributes.Directory) != 0,
                ErrorMessage: "Entry is a symbolic link, junction, or reparse point.");
        }

        if (!handle.TryGetStandardInfo(out FILE_STANDARD_INFO stdInfo, out int stdError))
        {
            return MapQueryFailure("Failed reading file standard info.", stdError);
        }

        if (stdInfo.Directory || (attributes & FileAttributes.Directory) != 0)
        {
            return new FileIdentityProbeResult(
                CleanupItemStatus.DirectoryNotAllowed,
                null,
                0L,
                DateTimeOffset.MinValue,
                attributes,
                attrTag.ReparseTag,
                IsDirectory: true,
                ErrorMessage: "Directory deletion is prohibited.");
        }

        if (!handle.TryGetBasicInfo(out FILE_BASIC_INFO basicInfo, out int basicError))
        {
            return MapQueryFailure("Failed reading file basic timestamps.", basicError);
        }

        if (!handle.TryGetFileIdInfo(out FILE_ID_INFO fileIdInfo, out int idError))
        {
            return new FileIdentityProbeResult(
                CleanupItemStatus.InvalidIdentity,
                null,
                stdInfo.EndOfFile,
                ConvertFileTimeUtc(basicInfo.LastWriteTime),
                attributes,
                attrTag.ReparseTag,
                IsDirectory: false,
                NativeErrorCode: idError,
                ErrorMessage: "Filesystem did not supply a verifiable file identity.");
        }

        var identity = new FileIdentity(fileIdInfo.VolumeSerialNumber, fileIdInfo.ToFileIdHex());
        if (!identity.IsValid)
        {
            return new FileIdentityProbeResult(
                CleanupItemStatus.InvalidIdentity,
                identity,
                stdInfo.EndOfFile,
                ConvertFileTimeUtc(basicInfo.LastWriteTime),
                attributes,
                attrTag.ReparseTag,
                IsDirectory: false,
                ErrorMessage: "Retrieved file identity was empty or invalid.");
        }

        return new FileIdentityProbeResult(
            CleanupItemStatus.Eligible,
            identity,
            Math.Max(0L, stdInfo.EndOfFile),
            ConvertFileTimeUtc(basicInfo.LastWriteTime),
            attributes,
            attrTag.ReparseTag,
            IsDirectory: false);
    }

    internal static FileIdentityProbeResult MapOpenFailure(int errorCode)
    {
        (CleanupItemStatus status, string msg) = MapWin32Error(errorCode);
        return new FileIdentityProbeResult(
            status,
            null,
            0L,
            DateTimeOffset.MinValue,
            FileAttributes.Normal,
            0U,
            false,
            NativeErrorCode: errorCode,
            ErrorMessage: msg);
    }

    internal static (CleanupItemStatus Status, string Message) MapWin32Error(int errorCode) =>
        errorCode switch
        {
            NativeFileMethods.ERROR_FILE_NOT_FOUND or NativeFileMethods.ERROR_PATH_NOT_FOUND =>
                (CleanupItemStatus.NoLongerExists, "File no longer exists."),
            NativeFileMethods.ERROR_ACCESS_DENIED =>
                (CleanupItemStatus.AccessDenied, "Access denied under current user privileges."),
            NativeFileMethods.ERROR_SHARING_VIOLATION or NativeFileMethods.ERROR_LOCK_VIOLATION =>
                (CleanupItemStatus.FileInUse, "File is currently open or locked by another process."),
            NativeFileMethods.ERROR_NOT_READY or NativeFileMethods.ERROR_DEVICE_NOT_CONNECTED =>
                (CleanupItemStatus.Skipped, "Storage volume is unavailable or disconnected."),
            NativeFileMethods.ERROR_NOT_SUPPORTED or NativeFileMethods.ERROR_INVALID_PARAMETER =>
                (CleanupItemStatus.InvalidIdentity, "Volume filesystem does not support required handle identity verification."),
            _ => (CleanupItemStatus.Failed, $"Windows filesystem operation failed (Win32 error {errorCode}).")
        };

    private static SafeFileHandle OpenHandle(string filePath, uint desiredAccess, out int errorCode)
    {
        const uint shareMode =
            NativeFileMethods.FILE_SHARE_READ |
            NativeFileMethods.FILE_SHARE_WRITE |
            NativeFileMethods.FILE_SHARE_DELETE;

        SafeFileHandle handle = NativeFileMethods.CreateFileW(
            filePath,
            desiredAccess,
            shareMode,
            IntPtr.Zero,
            NativeFileMethods.OPEN_EXISTING,
            NativeFileMethods.FILE_FLAG_OPEN_REPARSE_POINT,
            IntPtr.Zero);

        errorCode = handle.IsInvalid ? Marshal.GetLastWin32Error() : 0;
        return handle;
    }

    private static FileIdentityProbeResult MapQueryFailure(string fallbackMessage, int errorCode)
    {
        (CleanupItemStatus status, string mapped) = MapWin32Error(errorCode);
        return new FileIdentityProbeResult(
            status,
            null,
            0L,
            DateTimeOffset.MinValue,
            FileAttributes.Normal,
            0U,
            false,
            NativeErrorCode: errorCode,
            ErrorMessage: string.IsNullOrWhiteSpace(mapped) ? fallbackMessage : mapped);
    }

    private static DateTimeOffset ConvertFileTimeUtc(long fileTime)
    {
        if (fileTime <= 0)
        {
            return DateTimeOffset.MinValue;
        }

        try
        {
            return DateTimeOffset.FromFileTime(fileTime).ToUniversalTime();
        }
        catch (ArgumentOutOfRangeException)
        {
            return DateTimeOffset.MinValue;
        }
    }
}

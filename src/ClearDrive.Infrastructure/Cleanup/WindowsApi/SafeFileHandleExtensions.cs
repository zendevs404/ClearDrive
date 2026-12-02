using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ClearDrive.Infrastructure.Cleanup.WindowsApi;

/// <summary>
/// Safe managed wrappers around handle-backed Win32 metadata queries and deletion disposition.
/// Uses strictly blittable stack structures with zero manual unmanaged heap allocations.
/// </summary>
internal static class SafeFileHandleExtensions
{
    internal static bool TryGetFileIdInfo(this SafeFileHandle handle, out FILE_ID_INFO info, out int errorCode)
    {
        bool ok = NativeFileMethods.GetFileInformationByHandleEx(
            handle,
            FILE_INFO_BY_HANDLE_CLASS.FileIdInfo,
            out info,
            (uint)Marshal.SizeOf<FILE_ID_INFO>());

        errorCode = ok ? 0 : Marshal.GetLastWin32Error();
        return ok;
    }

    internal static bool TryGetAttributeTagInfo(this SafeFileHandle handle, out FILE_ATTRIBUTE_TAG_INFO info, out int errorCode)
    {
        bool ok = NativeFileMethods.GetFileInformationByHandleEx(
            handle,
            FILE_INFO_BY_HANDLE_CLASS.FileAttributeTagInfo,
            out info,
            (uint)Marshal.SizeOf<FILE_ATTRIBUTE_TAG_INFO>());

        errorCode = ok ? 0 : Marshal.GetLastWin32Error();
        return ok;
    }

    internal static bool TryGetBasicInfo(this SafeFileHandle handle, out FILE_BASIC_INFO info, out int errorCode)
    {
        bool ok = NativeFileMethods.GetFileInformationByHandleEx(
            handle,
            FILE_INFO_BY_HANDLE_CLASS.FileBasicInfo,
            out info,
            (uint)Marshal.SizeOf<FILE_BASIC_INFO>());

        errorCode = ok ? 0 : Marshal.GetLastWin32Error();
        return ok;
    }

    internal static bool TryGetStandardInfo(this SafeFileHandle handle, out FILE_STANDARD_INFO info, out int errorCode)
    {
        bool ok = NativeFileMethods.GetFileInformationByHandleEx(
            handle,
            FILE_INFO_BY_HANDLE_CLASS.FileStandardInfo,
            out info,
            (uint)Marshal.SizeOf<FILE_STANDARD_INFO>());

        errorCode = ok ? 0 : Marshal.GetLastWin32Error();
        return ok;
    }

    internal static bool TrySetDeleteDisposition(this SafeFileHandle handle, out int errorCode)
    {
        var disposition = new FILE_DISPOSITION_INFO { DeleteFile = true };
        bool ok = NativeFileMethods.SetFileInformationByHandle(
            handle,
            FILE_INFO_BY_HANDLE_CLASS.FileDispositionInfo,
            in disposition,
            (uint)Marshal.SizeOf<FILE_DISPOSITION_INFO>());

        errorCode = ok ? 0 : Marshal.GetLastWin32Error();
        return ok;
    }
}

using System.Runtime.InteropServices;

namespace ClearDrive.Infrastructure.Cleanup.WindowsApi;

internal enum FILE_INFO_BY_HANDLE_CLASS
{
    FileBasicInfo = 0,
    FileStandardInfo = 1,
    FileDispositionInfo = 4,
    FileAttributeTagInfo = 9,
    FileIdInfo = 18
}

/// <summary>
/// Exact 24-byte blittable layout matching Win32 <c>FILE_ID_INFO</c>
/// (<c>ULONGLONG VolumeSerialNumber</c> + 16-byte <c>FILE_ID_128</c>).
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct FILE_ID_INFO
{
    public ulong VolumeSerialNumber;
    public ulong FileIdLow;
    public ulong FileIdHigh;

    public readonly string ToFileIdHex() => $"{FileIdHigh:X16}{FileIdLow:X16}";
}

[StructLayout(LayoutKind.Sequential)]
internal struct FILE_ATTRIBUTE_TAG_INFO
{
    public uint FileAttributes;
    public uint ReparseTag;
}

[StructLayout(LayoutKind.Sequential)]
internal struct FILE_BASIC_INFO
{
    public long CreationTime;
    public long LastAccessTime;
    public long LastWriteTime;
    public long ChangeTime;
    public uint FileAttributes;
}

[StructLayout(LayoutKind.Sequential)]
internal struct FILE_STANDARD_INFO
{
    public long AllocationSize;
    public long EndOfFile;
    public uint NumberOfLinks;

    [MarshalAs(UnmanagedType.U1)]
    public bool DeletePending;

    [MarshalAs(UnmanagedType.U1)]
    public bool Directory;
}

[StructLayout(LayoutKind.Sequential)]
internal struct FILE_DISPOSITION_INFO
{
    [MarshalAs(UnmanagedType.U1)]
    public bool DeleteFile;
}

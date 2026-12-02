namespace ClearDrive.Core.Models;

/// <summary>
/// Immutable volume-scoped filesystem object identity (Windows <c>FILE_ID_INFO</c>:
/// 64-bit volume serial number + 128-bit file identifier).
/// Detects file replacement at the same path between scan time and deletion time.
/// </summary>
public sealed record FileIdentity(ulong VolumeSerialNumber, string FileIdHex)
{
    public bool IsValid =>
        VolumeSerialNumber != 0UL
        && !string.IsNullOrWhiteSpace(FileIdHex)
        && FileIdHex.Length == 32
        && !FileIdHex.All(c => c == '0');

    public bool Matches(FileIdentity? other) =>
        other is not null
        && IsValid
        && other.IsValid
        && VolumeSerialNumber == other.VolumeSerialNumber
        && string.Equals(FileIdHex, other.FileIdHex, StringComparison.OrdinalIgnoreCase);

    public string ToShortDisplayString() =>
        IsValid ? $"{VolumeSerialNumber:X8}:{FileIdHex[..8]}…" : "Unavailable";
}

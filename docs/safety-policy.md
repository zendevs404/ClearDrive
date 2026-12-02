# ClearDrive Storage Scope & Safety Policy

Protecting the Windows operating system and personal user files is ClearDrive's non-negotiable primary requirement.

---

## 1. Phase 4 Eligible Cleanup Categories

| Category | Phase 4 Scan | Phase 4 Deletion | Policy Notes |
|---|---|---|---|
| **User Temporary Files** | Enabled | **Enabled** | Validated `Path.GetTempPath()`; >= 7 days; handle identity verified |
| **Windows Temporary Files** | Enabled | **Enabled (User Privileges)** | Exact `<Windows>\Temp`; skips access-denied files without elevating |
| User Crash Dumps | Enabled | Disabled (Phase 5) | Scan-only pending Phase 5 policy review |
| Thumbnail Cache | Enabled | Disabled (Phase 5) | Scan-only until Phase 5 |
| DirectX Shader Cache | Enabled | Disabled (Phase 5) | Scan-only until Phase 5 |
| Application Cache | Extensible | Disabled (Phase 5) | Scan-only until Phase 5 |
| Recycle Bin | Disabled | Disabled (Phase 5) | Reserved for Phase 5 |
| Error Reports | Disabled | Disabled (Phase 5) | Reserved for Phase 5 |

---

## 2. Mandatory Pre-Deletion Safeguards

1. **Protected Directory Denylist**: `System32`, `SysWOW64`, `WinSxS`, `Installer`, `servicing`, `SoftwareDistribution`, `Program Files`, `Program Files (x86)`, Defender, `Documents`, `Downloads`, `Desktop`, `Pictures`, `Videos`, `Music`, entire user profile roots, entire `AppData` roots, and bare volume roots are permanently forbidden.
2. **Minimum File Age Floor**: Phase 4 enforces a hard **7-day minimum UTC age floor** (`CleanupPolicy.EffectiveMinimumFileAgeDays >= 7`).
3. **Scan Freshness**: Plans reject scans older than **30 minutes** (`CleanupPlanStatus.StaleScan`) and require a fresh scan.
4. **Reparse-Point & Parent-Chain Protection**: `FILE_FLAG_OPEN_REPARSE_POINT` prevents following final links; `FileRevalidationService` also inspects intermediate parent directories inside the approved root for reparse points.
5. **File Attribute Exclusions**: Directories, reparse points, read-only files (`FileAttributes.ReadOnly`), and system files (`FileAttributes.System`) are always skipped by default. Attributes and permissions are never forcibly altered.
6. **Volume-Scoped File Identity Validation**: Requires matching Windows `FILE_ID_INFO` (`VolumeSerialNumber` + 128-bit `FileId`), exact size, and `LastWriteTimeUtc` on the deletion handle. If the filesystem cannot supply `FILE_ID_INFO`, the file is skipped rather than falling back to weaker deletion.
7. **Permanent Deletion Semantics**: Approved temporary files are permanently removed via `SetFileInformationByHandle(FileDispositionInfo)` — not sent to the Recycle Bin, and not cryptographically overwritten/wiped.
8. **Explicit User Confirmation**: No deletion executes without explicit user confirmation in `CleanupConfirmationDialog` (`DefaultButton="Close"`).
9. **Least Privilege & Privacy**: Runs strictly as `asInvoker` (never elevates to Administrator), never force-closes processes, and keeps all audit logs strictly local.

---

## 3. Documented Remaining TOCTOU Limitations

While handle-based `FILE_ID_INFO` + `FILE_ATTRIBUTE_TAG_INFO` + `FILE_DISPOSITION_INFO` on a single `SafeFileHandle` closes the classic path-swap race between final validation and delete disposition, an intermediate ancestor directory could theoretically be moved on NTFS after the parent-chain check and before `CreateFileW` completes. ClearDrive mitigates this by scanning only non-elevated approved roots, revalidating immediately before opening the handle, and verifying `VolumeSerialNumber` + 128-bit `FileId` on the opened kernel handle itself.

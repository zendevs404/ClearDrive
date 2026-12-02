# ClearDrive

**ClearDrive** is a native Windows 10 / Windows 11 desktop storage cleanup utility built with **C#**, **.NET 10 LTS**, **WinUI 3**, and **Windows App SDK 2.7.0**, styled with a **macOS-inspired Liquid Glass + Windows 11 Fluent Design** interface.

ClearDrive's highest priority is protecting the Windows operating system and personal user data while offering a fast, transparent, and visually refined disk cleanup experience across all eligible mounted logical volumes.

> **Current Stage — Phase 4 (Safe Cleanup Engine, File Revalidation & Controlled Deletion)**
> Controlled, handle-based permanent deletion is enabled **strictly** for **User Temporary Files** and **Windows Temporary Files** (>= 7 days old) after two-stage file identity revalidation and explicit interactive confirmation. Recycle Bin, cache cleanup execution, and Windows Task Scheduler remain disabled until Phases 5–6.

---

## Features & Implementation Status

### Implemented (Phases 1–4)
- **Safe Cleanup Engine (Phase 4)**:
  - **Strict Execution Scope**: Deletion enabled **only** for `UserTemporaryFiles` and `WindowsTemporaryFiles`. Crash Dumps, Thumbnail Cache, DirectX Shader Cache, Application Cache, Recycle Bin, and Error Reports remain scan-only or disabled until Phase 5.
  - **Cleanup Planning (`CleanupPlanner`)**: Validates fresh scans (<= 30 minutes), deduplicates selections, enforces the hard >= 7-day UTC age floor, and explains every rejected item before confirmation.
  - **Two-Stage File Identity Revalidation (`FileRevalidationService`)**: Verifies canonical path containment, parent-chain reparse points, attributes (skipping read-only/system/directories/reparse points), size/timestamp continuity, and Windows 128-bit `FILE_ID_INFO` identity both at plan time and immediately prior to deletion.
  - **Windows Handle-Based Deletion (`WindowsFileDeletionProvider`)**: Opens `SafeFileHandle` with `DELETE | FILE_READ_ATTRIBUTES` and `FILE_FLAG_OPEN_REPARSE_POINT`, re-verifies attributes, metadata, and `FILE_ID_INFO` on that exact open handle, and removes the file via `SetFileInformationByHandle(FileDispositionInfo)` — with **zero** unsafe fallback to `File.Delete`.
  - **Explicit Confirmation Workflow (`CleanupConfirmationDialog`)**: Native WinUI 3 `ContentDialog` (defaulting focus to `Cancel`) displaying eligible count, estimated logical size, affected volumes, categories, minimum age, and permanent deletion warning.
  - **Audited Results & Accurate Recovery Metrics**: Sequential execution with cooperative cancellation, plan idempotency, local-only structured audit logging, and distinct reporting of **Logical File Size Deleted**, **Pending Removal Size**, and **Observed Free-Space Change**.
- **Temporary File Scanner (Phase 3)**, **Logical Drive Discovery & Storage Analyzer (Phase 2)**, and **Liquid Glass UI & Clean Architecture (Phase 1)**.

### Permanent Deletion Warning
> **Files cleaned in Phase 4 are permanently removed from their directory and cannot be restored through ClearDrive.** They are not moved to the Recycle Bin, and ordinary filesystem deletion is **not** cryptographic secure erasure.

### Not Yet Implemented (Phases 5–8)
- Recycle Bin, Thumbnail Cache, Shader Cache, Application Cache, Crash Dumps, and Error Reports execution (**Phase 5**).
- Windows Task Scheduler integration executing `ClearDrive.Worker` (**Phase 6**).
- Persistent cleanup history and reporting (**Phase 7**).
- Optimization, security audit, MSIX packaging, and release (**Phase 8**).

---

## Build, Test, and Run Commands (Windows PowerShell)

```powershell
dotnet restore .\ClearDrive.slnx
dotnet build .\ClearDrive.slnx -p:Platform=x64
dotnet test .\tests\ClearDrive.Core.Tests\ClearDrive.Core.Tests.csproj
dotnet test .\tests\ClearDrive.Infrastructure.Tests\ClearDrive.Infrastructure.Tests.csproj
winapp run .\src\ClearDrive.App\ClearDrive.App.csproj
```

---

## Documentation

- [Architecture Overview](docs/architecture.md)
- [VS Code & Windows Development Setup](docs/development-setup.md)
- [Storage Scope & Safety Policy](docs/safety-policy.md)
- [8-Phase Development Roadmap](docs/roadmap.md)

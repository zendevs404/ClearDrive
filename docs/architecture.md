# ClearDrive Architecture

ClearDrive follows **Clean Architecture** and **MVVM** to ensure strict separation between Windows UI presentation, domain safety rules, platform-specific integrations, and background scheduled execution.

---

## Solution Structure & Dependency Direction

```text
ClearDrive.App           ──▶ ClearDrive.Infrastructure ──▶ ClearDrive.Core
ClearDrive.Worker        ──▶ ClearDrive.Infrastructure ──▶ ClearDrive.Core
ClearDrive.Core.Tests    ──▶ ClearDrive.Core
ClearDrive.Infrastructure.Tests ──▶ ClearDrive.Infrastructure ──▶ ClearDrive.Core
```

---

## Phase 4: Safe Cleanup Planning, Revalidation & Execution Pipeline

```text
Phase 3 ScanResult (with 128-bit FileIdentity + ApprovedRootPath)
      │
      ▼  User selects candidates & clicks "Review Cleanup"
CleanupPlanner : ICleanupPlanner
      ├── Validates scan status & freshness (<= 30 min)
      ├── Deduplicates candidate IDs
      └── Stage 1: FileRevalidationService.RevalidateCandidate(...)
            │
            ▼  Produces CleanupPlan (Eligible + Rejected items w/ reasons)
CleanupConfirmationDialog (Native WinUI 3 ContentDialog, DefaultButton=Close)
      │
      ▼  User clicks "Permanently Clean" -> plan.MarkConfirmedByUser()
CleanupExecutionSessionStore (WinUI DispatcherQueue)
      │
      ▼
CleanupExecutionCoordinator (measures before/after volume TotalFreeSpace)
      │
      ▼
CleanupExecutor : ICleanupExecutor (sequential, single-flight, plan idempotent, cancellable)
      ├── Stage 2: FileRevalidationService.RevalidatePlanItemBeforeDeletion(...)
      ├── WindowsFileDeletionProvider : IFileDeletionProvider
      │      ├── CreateFileW(DELETE | FILE_READ_ATTRIBUTES, FILE_FLAG_OPEN_REPARSE_POINT)
      │      ├── On-handle GetFileInformationByHandleEx(FileAttributeTagInfo, FileStandardInfo, FileBasicInfo, FileIdInfo)
      │      └── SetFileInformationByHandle(FileDispositionInfo { DeleteFile = true }) + Dispose()
      ├── CleanupAuditLogger (local-only structured session audit log)
      └── CleanupResult (LogicalDeletedBytes, PendingRemovalBytes, ObservedFreeSpaceChangeBytes)
```

### Key Architectural Safeguards
1. **No Path-Based Fallback**: `WindowsFileDeletionProvider` exclusively uses handle-based disposition deletion on the validated `SafeFileHandle` and never falls back to `File.Delete`.
2. **File Identity Continuity**: `FileHandleManager` captures `FILE_ID_INFO` (64-bit `VolumeSerialNumber` + 128-bit `FileId`) during Phase 3 scanning and re-checks it both during planning and on the open deletion handle so a replaced file at the same path is rejected as `ChangedSinceScan`.
3. **Explicit Confirmation & Idempotency**: `CleanupExecutor` rejects unconfirmed plans and tracks executed `PlanId`s to prevent double execution.
4. **Honest Storage Accounting**: Separates `TotalDeletedBytes` (confirmed deleted logical size), `TotalPendingRemovalBytes` (open-handle pending removals), and `ObservedFreeSpaceChangeBytes` (measured Phase 2 free-space delta before/after cleanup).

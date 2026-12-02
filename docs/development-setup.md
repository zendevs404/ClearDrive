# Development Environment Setup (Windows & Visual Studio Code)

ClearDrive targets **Windows 10 (build 19041+)** and **Windows 11** using **.NET 10 LTS**, **WinUI 3**, **Windows App SDK 2.7.0**, and **WinApp CLI**.

---

## 1. Required Software

Verify or install the following components on your Windows development machine:

- Windows 10 (Version 2004 / Build 19041 or later) or Windows 11 (recommended for native Mica backdrop).
- [Visual Studio Code](https://code.visualstudio.com/).
- **.NET 10 SDK (LTS)**.
- **WinApp CLI (`winapp`)** *(Public Preview)* — handles WinUI templates, runtime provisioning, package identity registration, launching, and MSIX packaging without requiring Visual Studio as the main IDE.
- **Git for Windows**.
- **VS Code Extensions**: C#, C# Dev Kit, and WinApp VS Code Extension *(Public Preview)*.
- **Windows Developer Mode** enabled.

> **Important:** VS Code alone does not supply the Windows App SDK or .NET build toolchains. Both the .NET 10 SDK and WinApp CLI must be installed locally on Windows.

---

## 2. Install .NET 10 SDK

Check whether .NET 10 is already installed in PowerShell:

```powershell
dotnet --version
dotnet --list-sdks
```

If .NET 10 is missing, search the official WinGet package and install it:

```powershell
winget search Microsoft.DotNet.SDK.10
winget install Microsoft.DotNet.SDK.10 --source winget
```

Re-open your terminal and verify:

```powershell
dotnet --version
dotnet --list-sdks
```

---

## 3. Install WinApp CLI

Install Microsoft's official WinApp CLI via WinGet:

```powershell
winget install Microsoft.winappcli --source winget
```

Verify installation and available WinUI templates:

```powershell
winapp --help
winapp --version
winapp new --list
```

*(Note: WinApp CLI is in public preview. If a specific subcommand flag changes across preview updates, consult `winapp --help` and `winapp <command> --help`.)*

---

## 4. Install VS Code Extensions

Install the recommended extensions from PowerShell (also listed in `.vscode/extensions.json`):

```powershell
code --install-extension ms-dotnettools.csharp
code --install-extension ms-dotnettools.csdevkit
code --install-extension Microsoft-WinAppCLI.winapp
```

---

## 5. Enable Windows Developer Mode

Open Windows Developer Settings directly from PowerShell:

```powershell
Start-Process "ms-settings:developers"
```

Toggle **Developer Mode** to **On**.

### Why Developer Mode Is Required
WinUI 3 single-project packaged apps use an `Package.appxmanifest` to establish **MSIX package identity**. During local development, `winapp run` registers a loose-layout / temporary development package directly from your build output without requiring a Microsoft Store certificate. Windows enforces Developer Mode to permit sideloading and registering unsigned development package identities on the local machine.

---

## 6. Verify the Complete Environment

Run the full verification checklist in PowerShell:

```powershell
dotnet --version
dotnet --list-sdks
winapp --help
winapp new --list
git --version
code --version
```

---

## 7. Building, Testing, and Debugging in VS Code

### Terminal Commands (PowerShell)

```powershell
# Restore all projects
dotnet restore .\ClearDrive.slnx

# Build the solution (specify x64 or ARM64 for WinUI 3)
dotnet build .\ClearDrive.slnx -p:Platform=x64

# Run Core & Infrastructure xUnit tests
dotnet test .\tests\ClearDrive.Core.Tests\ClearDrive.Core.Tests.csproj
dotnet test .\tests\ClearDrive.Infrastructure.Tests\ClearDrive.Infrastructure.Tests.csproj

# Run standalone Worker foundation
dotnet run --project .\src\ClearDrive.Worker\ClearDrive.Worker.csproj

# Run the WinUI 3 Desktop App with package identity
winapp run .\src\ClearDrive.App\ClearDrive.App.csproj
```

### VS Code Tasks & Debugging

- Open the `ClearDrive` root folder in Visual Studio Code.
- Use **Terminal → Run Task** (`Ctrl+Shift+P` → `Tasks: Run Task`) to invoke `restore`, `build`, `test`, `run-worker`, `run-app`, or `clean` from `.vscode/tasks.json`.
- Press **F5** with **"ClearDrive App (WinApp CLI + CoreCLR)"** selected in `.vscode/launch.json`. The WinApp extension launches the app with package identity via `winapp run` and attaches the `coreclr` debugger automatically.
- If you need to step through earliest process startup code before attach, run `Ctrl+Shift+P` → **`WinApp: Create Debug Identity`**, then launch the compiled `ClearDrive.App.exe` directly via `coreclr`.

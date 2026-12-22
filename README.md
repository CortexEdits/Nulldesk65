# KEYFLOW — Windows desktop prototype

A Windows 10/11 WPF application prototype for Russian/English layout assistance.

## Build a Windows executable
Requires Windows 10/11 and .NET 8 SDK.

1. Extract the archive.
2. Open PowerShell in the extracted project folder.
3. Run:
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass
   .\build-windows.ps1
   ```
4. The self-contained executable will be at `release\KeyFlow.exe`.

## Build through GitHub Actions
Open **Actions → Build KeyFlow for Windows → Run workflow**. Download the `KeyFlow-Windows-x64` artifact after the workflow finishes.

## Current functionality
- Dark WPF desktop interface and KeyFlow branding.
- System tray icon and minimize-to-tray behavior.
- Optional low-level keyboard hook, activated only by the in-app toggle.
- Conservative layout conversion on word boundary when the converted candidate matches a small built-in dictionary.
- No typed text is saved or transmitted by this prototype.

## Important
This is not yet feature-equivalent to Caramba/Punto. The built-in dictionary is small and the correction engine is experimental. It does not yet include full DoubleShift undo, editable dictionaries, per-app exclusions, robust handling of all keyboard layouts, ё rules, sounds, or a production-grade language model. Verify corrections before sending important text.

Some elevated applications may require running KeyFlow with matching privileges.

# Build from source (Windows)

Requires the locally installed game, BepInEx 5 and .NET Framework C# compiler. Game DLLs are referenced from your installation and are not distributed. Build outputs go only to `build/`; no deployment or game launch.

```powershell
$game = Read-Host 'Full path to Stranded Deep game directory'
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -GameRoot $game
```

This portable source build is not the historical acceptance harness and has not itself been run on Windows. The published binary is the separately verified production DLL. New builds need their own compatibility and runtime checks. `Tests/InputCaptureTests.cs` exercises independent capture, release and exception handling.

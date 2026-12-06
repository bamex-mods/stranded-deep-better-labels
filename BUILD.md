# Build from source (Windows)

Requires the locally installed game, BepInEx 5 and .NET Framework C# compiler. Game DLLs are referenced from your installation and are not distributed. Build outputs go only to `build/`; no deployment or game launch.

```powershell
$game = Read-Host 'Full path to Stranded Deep game directory'
& powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -GameRoot $game
```

The script runs the input-capture and language-policy unit tests before compilation. New builds need their own compatibility and runtime checks. The release download is the verified install package; building from source is optional.
